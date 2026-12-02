using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Complete audited result of a Phase 4 cleanup execution session.
/// Explicitly separates logical deleted bytes, pending removal bytes, and observed free-space change.
/// </summary>
public sealed class CleanupResult
{
    public CleanupResult(
        string cleanupSessionId,
        string planId,
        DateTimeOffset startedAtUtc,
        DateTimeOffset completedAtUtc,
        CleanupOperationStatus status,
        int totalRequestedFiles,
        int totalEligibleFiles,
        long totalEstimatedBytes,
        IReadOnlyList<CleanupFileResult> items,
        IReadOnlyList<string> warnings,
        bool wasCancelled,
        long? observedFreeSpaceChangeBytes = null)
    {
        CleanupSessionId = string.IsNullOrWhiteSpace(cleanupSessionId) ? Guid.NewGuid().ToString("N") : cleanupSessionId;
        PlanId = planId ?? string.Empty;
        StartedAtUtc = startedAtUtc.ToUniversalTime();
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        Duration = CompletedAtUtc >= StartedAtUtc ? CompletedAtUtc - StartedAtUtc : TimeSpan.Zero;
        Status = status;
        TotalRequestedFiles = Math.Max(0, totalRequestedFiles);
        TotalEligibleFiles = Math.Max(0, totalEligibleFiles);
        TotalEstimatedBytes = Math.Max(0L, totalEstimatedBytes);
        Items = items ?? Array.Empty<CleanupFileResult>();
        Warnings = warnings ?? Array.Empty<string>();
        WasCancelled = wasCancelled;
        ObservedFreeSpaceChangeBytes = observedFreeSpaceChangeBytes;

        int deleted = 0;
        int pending = 0;
        int changed = 0;
        int skipped = 0;
        int failed = 0;
        int notProcessed = 0;
        long deletedBytes = 0L;
        long pendingBytes = 0L;

        foreach (CleanupFileResult item in Items)
        {
            switch (item.Status)
            {
                case CleanupItemStatus.Deleted:
                    deleted++;
                    deletedBytes = checked(deletedBytes + item.OriginalSizeBytes);
                    break;
                case CleanupItemStatus.PendingRemoval:
                    pending++;
                    pendingBytes = checked(pendingBytes + item.OriginalSizeBytes);
                    break;
                case CleanupItemStatus.ChangedSinceScan:
                    changed++;
                    skipped++;
                    break;
                case CleanupItemStatus.NotProcessed:
                    notProcessed++;
                    break;
                case CleanupItemStatus.Failed:
                    failed++;
                    break;
                default:
                    skipped++;
                    break;
            }
        }

        SuccessfullyDeletedCount = deleted;
        PendingRemovalCount = pending;
        ChangedFileCount = changed;
        SkippedCount = skipped;
        FailedCount = failed;
        NotProcessedCount = notProcessed;
        TotalDeletedBytes = deletedBytes;
        TotalPendingRemovalBytes = pendingBytes;
    }

    public string CleanupSessionId { get; }

    public string PlanId { get; }

    public DateTimeOffset StartedAtUtc { get; }

    public DateTimeOffset CompletedAtUtc { get; }

    public TimeSpan Duration { get; }

    public CleanupOperationStatus Status { get; }

    public int TotalRequestedFiles { get; }

    public int TotalEligibleFiles { get; }

    public int SuccessfullyDeletedCount { get; }

    public int PendingRemovalCount { get; }

    public int SkippedCount { get; }

    public int FailedCount { get; }

    public int ChangedFileCount { get; }

    public int NotProcessedCount { get; }

    public int ProcessedCount => Items.Count(i => i.Status != CleanupItemStatus.NotProcessed);

    /// <summary>
    /// Sum of original logical file sizes for files confirmed deleted.
    /// Not guaranteed to equal physical disk free-space change.
    /// </summary>
    public long TotalDeletedBytes { get; }

    /// <summary>
    /// Sum of original logical file sizes for files marked for deletion on handle close
    /// but still present at check time. Never counted as confirmed deleted bytes.
    /// </summary>
    public long TotalPendingRemovalBytes { get; }

    public long TotalEstimatedBytes { get; }

    /// <summary>
    /// Measured difference in volume TotalFreeSpace before and after cleanup (estimate only,
    /// since other OS processes may allocate or release space concurrently).
    /// </summary>
    public long? ObservedFreeSpaceChangeBytes { get; }

    public IReadOnlyList<CleanupFileResult> Items { get; }

    public IReadOnlyList<string> Warnings { get; }

    public bool WasCancelled { get; }

    public CleanupResult WithObservedFreeSpaceChange(long observedFreeSpaceChangeBytes) =>
        new(
            CleanupSessionId,
            PlanId,
            StartedAtUtc,
            CompletedAtUtc,
            Status,
            TotalRequestedFiles,
            TotalEligibleFiles,
            TotalEstimatedBytes,
            Items,
            Warnings,
            WasCancelled,
            observedFreeSpaceChangeBytes);
}
