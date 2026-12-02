using System.Collections.Concurrent;
using System.Diagnostics;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Execution;

/// <summary>
/// Sequential, idempotent, user-confirmed Phase 4 cleanup executor.
/// Refuses unconfirmed or previously executed plans, revalidates every file immediately
/// before deletion, isolates per-file errors, supports cooperative cancellation between files,
/// and records local structured audit entries.
/// </summary>
public sealed class CleanupExecutor : ICleanupExecutor
{
    private readonly IFileRevalidationService _revalidationService;
    private readonly IFileDeletionProvider _deletionProvider;
    private readonly CleanupAuditLogger _auditLogger;
    private readonly Func<DateTimeOffset> _utcNowProvider;
    private readonly SemaphoreSlim _executionLock = new(1, 1);
    private readonly ConcurrentDictionary<string, byte> _executedPlanIds = new(StringComparer.Ordinal);

    public CleanupExecutor(
        IFileRevalidationService revalidationService,
        IFileDeletionProvider deletionProvider,
        CleanupAuditLogger auditLogger,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        _revalidationService = revalidationService ?? throw new ArgumentNullException(nameof(revalidationService));
        _deletionProvider = deletionProvider ?? throw new ArgumentNullException(nameof(deletionProvider));
        _auditLogger = auditLogger ?? throw new ArgumentNullException(nameof(auditLogger));
        _utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    public async Task<CleanupResult> ExecuteAsync(
        CleanupPlan plan,
        IProgress<CleanupProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);

        if (!plan.CanExecute)
        {
            throw new InvalidOperationException("Cleanup plan is not eligible for execution.");
        }

        if (plan.Policy.RequireExplicitConfirmation && !plan.IsConfirmedByUser)
        {
            throw new InvalidOperationException(
                "Cleanup execution requires explicit interactive user confirmation before any file may be deleted.");
        }

        if (!_executedPlanIds.TryAdd(plan.PlanId, 0))
        {
            throw new InvalidOperationException(
                $"Cleanup plan '{plan.PlanId}' has already been executed. Generate a new scan and plan before cleaning again.");
        }

        if (!await _executionLock.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            _executedPlanIds.TryRemove(plan.PlanId, out _);
            throw new InvalidOperationException("Another cleanup execution is already in progress.");
        }

        try
        {
            return await Task.Run(
                () => ExecuteSequential(plan, progress, cancellationToken),
                CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _executionLock.Release();
        }
    }

    private CleanupResult ExecuteSequential(
        CleanupPlan plan,
        IProgress<CleanupProgress>? progress,
        CancellationToken cancellationToken)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        DateTimeOffset startedAtUtc = _utcNowProvider().ToUniversalTime();
        var warnings = new List<string>(plan.Warnings);

        CleanupPlanItem[] eligibleItems = plan.PlanItems.Where(i => i.IsEligible).ToArray();
        var fileResults = new List<CleanupFileResult>(eligibleItems.Length);

        int processedCount = 0;
        int deletedCount = 0;
        int pendingCount = 0;
        int skippedCount = 0;
        int failedCount = 0;
        long deletedBytes = 0L;
        bool wasCancelled = false;

        for (int i = 0; i < eligibleItems.Length; i++)
        {
            CleanupPlanItem item = eligibleItems[i];

            if (cancellationToken.IsCancellationRequested)
            {
                wasCancelled = true;
                for (int remaining = i; remaining < eligibleItems.Length; remaining++)
                {
                    CleanupPlanItem unprocessed = eligibleItems[remaining];
                    var notProcessedResult = new CleanupFileResult(
                        CandidateId: unprocessed.CandidateId,
                        FileName: unprocessed.FileName,
                        FilePath: unprocessed.FilePath,
                        DriveId: unprocessed.DriveId,
                        Category: unprocessed.Category,
                        OriginalSizeBytes: unprocessed.OriginalSizeBytes,
                        Status: CleanupItemStatus.NotProcessed,
                        Reason: "Skipped because cleanup was cancelled by the user.",
                        ErrorCode: null,
                        ErrorMessage: null,
                        CompletedAtUtc: _utcNowProvider().ToUniversalTime());

                    fileResults.Add(notProcessedResult);
                    _auditLogger.RecordFileOutcome(sessionId, plan.PlanId, notProcessedResult);
                }

                warnings.Add("Cleanup was cancelled before processing all selected files. Already deleted files cannot be restored through ClearDrive.");
                break;
            }

            CleanupFileResult outcome;
            DateTimeOffset itemTimeUtc = _utcNowProvider().ToUniversalTime();

            try
            {
                // Stage 2 mandatory per-file revalidation immediately prior to deletion.
                FileRevalidationOutcome revalidation = _revalidationService.RevalidatePlanItemBeforeDeletion(
                    item,
                    plan.Policy,
                    itemTimeUtc);

                if (!revalidation.IsValid)
                {
                    outcome = new CleanupFileResult(
                        CandidateId: item.CandidateId,
                        FileName: item.FileName,
                        FilePath: item.FilePath,
                        DriveId: item.DriveId,
                        Category: item.Category,
                        OriginalSizeBytes: item.OriginalSizeBytes,
                        Status: revalidation.Status,
                        Reason: revalidation.Reason ?? "File failed pre-deletion revalidation.",
                        ErrorCode: revalidation.NativeErrorCode,
                        ErrorMessage: revalidation.Reason,
                        CompletedAtUtc: _utcNowProvider().ToUniversalTime());
                }
                else
                {
                    outcome = _deletionProvider.DeleteValidatedFile(item, plan.Policy, itemTimeUtc);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ClearDrive] Unexpected error processing candidate '{item.CandidateId}': {ex.GetType().Name} - {ex.Message}");
                outcome = new CleanupFileResult(
                    CandidateId: item.CandidateId,
                    FileName: item.FileName,
                    FilePath: item.FilePath,
                    DriveId: item.DriveId,
                    Category: item.Category,
                    OriginalSizeBytes: item.OriginalSizeBytes,
                    Status: CleanupItemStatus.Failed,
                    Reason: "File could not be deleted safely due to an unexpected filesystem error.",
                    ErrorCode: ex.HResult,
                    ErrorMessage: ex.GetType().Name,
                    CompletedAtUtc: _utcNowProvider().ToUniversalTime());
            }

            fileResults.Add(outcome);
            _auditLogger.RecordFileOutcome(sessionId, plan.PlanId, outcome);

            processedCount++;
            switch (outcome.Status)
            {
                case CleanupItemStatus.Deleted:
                    deletedCount++;
                    deletedBytes = checked(deletedBytes + outcome.OriginalSizeBytes);
                    break;
                case CleanupItemStatus.PendingRemoval:
                    pendingCount++;
                    break;
                case CleanupItemStatus.Failed:
                    failedCount++;
                    break;
                default:
                    skippedCount++;
                    break;
            }

            double pct = eligibleItems.Length == 0
                ? 100d
                : Math.Clamp((double)processedCount / eligibleItems.Length * 100d, 0d, 100d);

            progress?.Report(new CleanupProgress(
                CurrentFileName: item.FileName,
                CurrentCategory: item.Category,
                CurrentDriveId: item.DriveId,
                ProcessedCount: processedCount,
                TotalCount: eligibleItems.Length,
                DeletedCount: deletedCount,
                PendingRemovalCount: pendingCount,
                SkippedCount: skippedCount,
                FailedCount: failedCount,
                EstimatedBytes: plan.EstimatedCleanupBytes,
                DeletedBytes: deletedBytes,
                ProgressPercentage: pct));
        }

        if (pendingCount > 0)
        {
            warnings.Add($"{pendingCount:N0} {(pendingCount == 1 ? "file is" : "files are")} pending removal until other open handles close; pending bytes are reported separately from confirmed deleted bytes.");
        }

        CleanupOperationStatus finalStatus = DetermineFinalStatus(
            wasCancelled,
            deletedCount,
            pendingCount,
            skippedCount,
            failedCount);

        return new CleanupResult(
            cleanupSessionId: sessionId,
            planId: plan.PlanId,
            startedAtUtc: startedAtUtc,
            completedAtUtc: _utcNowProvider().ToUniversalTime(),
            status: finalStatus,
            totalRequestedFiles: plan.RequestedCandidateCount,
            totalEligibleFiles: eligibleItems.Length,
            totalEstimatedBytes: plan.EstimatedCleanupBytes,
            items: fileResults,
            warnings: warnings,
            wasCancelled: wasCancelled);
    }

    private static CleanupOperationStatus DetermineFinalStatus(
        bool wasCancelled,
        int deleted,
        int pending,
        int skipped,
        int failed)
    {
        if (wasCancelled)
        {
            return (deleted > 0 || pending > 0)
                ? CleanupOperationStatus.PartiallyCompleted
                : CleanupOperationStatus.Cancelled;
        }

        if (failed > 0 && deleted == 0 && pending == 0)
        {
            return CleanupOperationStatus.Failed;
        }

        if (deleted == 0 && pending == 0 && skipped > 0)
        {
            return CleanupOperationStatus.Skipped;
        }

        if (failed > 0 || skipped > 0 || pending > 0)
        {
            return CleanupOperationStatus.PartiallyCompleted;
        }

        return CleanupOperationStatus.Success;
    }
}
