using System.Diagnostics;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Targets;

namespace ClearDrive.Infrastructure.Cleanup.Scanning;

/// <summary>
/// Read-only Phase 3 temporary file and approved cache scanning engine.
/// Resolves validated targets, enumerates files safely without following reparse points,
/// applies UTC age filtering, throttles indeterminate progress reports, enforces memory bounds,
/// and preserves partial results on cancellation or recoverable errors.
/// </summary>
public sealed class TemporaryFileScanner : ICleanupScanner
{
    private static readonly TimeSpan ProgressThrottleInterval = TimeSpan.FromMilliseconds(120);

    private readonly CleanupTargetRegistry _targetRegistry;
    private readonly FileSystemEnumerator _enumerator;
    private readonly Func<DateTimeOffset> _utcNowProvider;

    public TemporaryFileScanner(
        CleanupTargetRegistry targetRegistry,
        FileSystemEnumerator enumerator,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        _targetRegistry = targetRegistry ?? throw new ArgumentNullException(nameof(targetRegistry));
        _enumerator = enumerator ?? throw new ArgumentNullException(nameof(enumerator));
        _utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    public Task<ScanResult> ScanAsync(
        ScanRequest request,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (bool isValid, string? validationError) = request.Validate();
        if (!isValid)
        {
            throw new ArgumentException(validationError, nameof(request));
        }

        return Task.Run(() => ExecuteScan(request, progress, cancellationToken), cancellationToken);
    }

    private ScanResult ExecuteScan(
        ScanRequest request,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        string sessionId = Guid.NewGuid().ToString("N");
        DateTimeOffset startedAtUtc = _utcNowProvider().ToUniversalTime();

        IReadOnlyList<CleanupTarget> evaluatedTargets = _targetRegistry.ResolveForRequest(request);
        var candidates = new List<CleanupCandidate>();
        var warnings = new List<string>();

        int totalFilesInspected = 0;
        int totalSkippedFiles = 0;
        int totalSkippedDirectories = 0;
        int totalReparsePointsSkipped = 0;
        int totalInaccessible = 0;
        int totalMetadataErrors = 0;
        long totalCandidateBytes = 0L;
        bool wasCancelled = false;
        bool reachedCandidateLimit = false;
        bool anyTargetDisconnected = false;

        var driveStats = new Dictionary<string, DriveAccumulator>(StringComparer.OrdinalIgnoreCase);
        foreach (string driveId in request.SelectedDriveIds.Where(d => !string.IsNullOrWhiteSpace(d)))
        {
            string normalized = DriveSnapshot.NormalizeRootPath(driveId);
            driveStats.TryAdd(normalized, new DriveAccumulator(normalized));
        }

        var categoryStats = new Dictionary<CleanupCategory, CategoryAccumulator>();
        foreach (CleanupCategory category in request.SelectedCategories)
        {
            categoryStats.TryAdd(category, new CategoryAccumulator(category, category.ToString()));
        }

        var throttleWatch = Stopwatch.StartNew();
        TimeSpan lastReported = TimeSpan.MinValue;

        void EmitProgress(string drive, CleanupCategory category, string categoryName, string directory, TargetScanMetrics currentTargetMetrics, bool force = false)
        {
            if (progress is null)
            {
                return;
            }

            TimeSpan elapsed = throttleWatch.Elapsed;
            if (!force && lastReported != TimeSpan.MinValue && (elapsed - lastReported) < ProgressThrottleInterval)
            {
                return;
            }

            lastReported = elapsed;
            progress.Report(new ScanProgress(
                CurrentDrive: drive,
                CurrentCategory: category,
                CurrentCategoryName: categoryName,
                CurrentDirectory: directory,
                FilesInspected: totalFilesInspected + currentTargetMetrics.FilesInspected,
                CandidatesFound: candidates.Count,
                CandidateBytes: totalCandidateBytes + currentTargetMetrics.CandidateBytes,
                FilesSkipped: totalSkippedFiles + currentTargetMetrics.SkippedFiles,
                DirectoriesSkipped: totalSkippedDirectories + currentTargetMetrics.SkippedDirectories,
                ProgressPercentage: null));
        }

        foreach (CleanupTarget target in evaluatedTargets)
        {
            if (!categoryStats.TryGetValue(target.Category, out CategoryAccumulator? catAcc))
            {
                catAcc = new CategoryAccumulator(target.Category, target.DisplayName);
                categoryStats[target.Category] = catAcc;
            }
            else if (string.Equals(catAcc.DisplayName, target.Category.ToString(), StringComparison.Ordinal))
            {
                catAcc.DisplayName = target.DisplayName;
            }

            if (!target.IsAvailable)
            {
                if (catAcc.TargetsScanned == 0)
                {
                    catAcc.EffectiveStatus = target.TargetStatus;
                    catAcc.StatusNote = target.StatusReason;
                }

                if (target.TargetStatus is CleanupTargetStatus.RejectedProtectedPath
                    or CleanupTargetStatus.RejectedReparsePoint
                    or CleanupTargetStatus.AccessDenied)
                {
                    warnings.Add($"{target.DisplayName}: {target.StatusReason}");
                }

                continue;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                wasCancelled = true;
                break;
            }

            int remainingBudget = request.MaximumCandidateCount - candidates.Count;
            if (remainingBudget <= 0)
            {
                reachedCandidateLimit = true;
                break;
            }

            TargetScanMetrics targetMetrics = new();
            try
            {
                EmitProgress(target.DriveId, target.Category, target.DisplayName, target.RootPath, targetMetrics, force: true);

                targetMetrics = _enumerator.EnumerateTarget(
                    target: target,
                    minimumFileAgeDays: request.MinimumFileAgeDays,
                    maximumDirectoryDepth: request.MaximumDirectoryDepth,
                    remainingCandidateBudget: remainingBudget,
                    referenceUtc: startedAtUtc,
                    candidateSink: candidates,
                    onDirectoryOrBatchVisited: (dir, m) => EmitProgress(target.DriveId, target.Category, target.DisplayName, dir, m),
                    cancellationToken: cancellationToken);
            }
            catch (OperationCanceledException)
            {
                wasCancelled = true;
                warnings.Add("Scan was cancelled before completing all targets; results are partial.");
            }
            catch (Exception ex)
            {
                totalMetadataErrors++;
                warnings.Add($"{target.DisplayName}: Skipped after an unexpected error ({ex.GetType().Name}).");
                Debug.WriteLine($"[ClearDrive] Target '{target.TargetId}' failed: {ex}");
            }

            totalFilesInspected += targetMetrics.FilesInspected;
            totalSkippedFiles += targetMetrics.SkippedFiles;
            totalSkippedDirectories += targetMetrics.SkippedDirectories;
            totalReparsePointsSkipped += targetMetrics.ReparsePointsSkipped;
            totalInaccessible += targetMetrics.InaccessibleCount;
            totalMetadataErrors += targetMetrics.MetadataErrors;
            totalCandidateBytes = checked(totalCandidateBytes + targetMetrics.CandidateBytes);

            if (targetMetrics.ReachedCandidateLimit)
            {
                reachedCandidateLimit = true;
            }

            if (targetMetrics.TargetDisconnected)
            {
                anyTargetDisconnected = true;
            }

            warnings.AddRange(targetMetrics.Warnings);

            if (!driveStats.TryGetValue(target.DriveId, out DriveAccumulator? driveAcc))
            {
                driveAcc = new DriveAccumulator(target.DriveId);
                driveStats[target.DriveId] = driveAcc;
            }

            driveAcc.TargetsScanned++;
            driveAcc.CandidateFiles += targetMetrics.CandidatesFound;
            driveAcc.CandidateBytes = checked(driveAcc.CandidateBytes + targetMetrics.CandidateBytes);
            driveAcc.SkippedEntries += targetMetrics.SkippedFiles + targetMetrics.SkippedDirectories;

            catAcc.TargetsScanned++;
            catAcc.CandidateFiles += targetMetrics.CandidatesFound;
            catAcc.CandidateBytes = checked(catAcc.CandidateBytes + targetMetrics.CandidateBytes);
            catAcc.SkippedEntries += targetMetrics.SkippedFiles + targetMetrics.SkippedDirectories;
            catAcc.EffectiveStatus = CleanupTargetStatus.Available;
            catAcc.StatusNote = null;

            EmitProgress(target.DriveId, target.Category, target.DisplayName, target.RootPath, new TargetScanMetrics(), force: true);

            if (wasCancelled || reachedCandidateLimit)
            {
                break;
            }
        }

        if (reachedCandidateLimit)
        {
            warnings.Add($"Candidate limit ({request.MaximumCandidateCount:N0} files) was reached. Scanning stopped early to bound memory; results are partial.");
        }

        if (totalInaccessible > 0)
        {
            warnings.Add($"{totalInaccessible:N0} inaccessible {(totalInaccessible == 1 ? "location was" : "locations were")} skipped without elevating privileges.");
        }

        if (totalReparsePointsSkipped > 0)
        {
            warnings.Add($"{totalReparsePointsSkipped:N0} symbolic link or reparse-point {(totalReparsePointsSkipped == 1 ? "entry was" : "entries were")} safely skipped.");
        }

        foreach (DriveAccumulator driveAcc in driveStats.Values)
        {
            if (driveAcc.TargetsScanned == 0)
            {
                warnings.Add($"{driveAcc.DriveId}: No supported cleanup locations found on this drive.");
            }
        }

        bool wasPartial = wasCancelled || reachedCandidateLimit || anyTargetDisconnected;
        ScanStatus finalStatus = DetermineStatus(wasCancelled, wasPartial, warnings.Count, totalInaccessible, totalMetadataErrors);
        DateTimeOffset completedAtUtc = _utcNowProvider().ToUniversalTime();

        IReadOnlyList<ScanDriveSummary> driveSummaries = driveStats.Values
            .OrderBy(d => d.DriveId, StringComparer.OrdinalIgnoreCase)
            .Select(d => new ScanDriveSummary(
                d.DriveId,
                d.TargetsScanned,
                d.CandidateFiles,
                d.CandidateBytes,
                d.SkippedEntries,
                HasSupportedTargets: d.TargetsScanned > 0))
            .ToArray();

        IReadOnlyList<ScanCategorySummary> categorySummaries = categoryStats.Values
            .Select(c => new ScanCategorySummary(
                c.Category,
                c.DisplayName,
                c.TargetsScanned,
                c.CandidateFiles,
                c.CandidateBytes,
                c.SkippedEntries,
                c.EffectiveStatus,
                c.StatusNote))
            .ToArray();

        return new ScanResult(
            scanSessionId: sessionId,
            startedAtUtc: startedAtUtc,
            completedAtUtc: completedAtUtc,
            status: finalStatus,
            totalFilesInspected: totalFilesInspected,
            totalSkippedFiles: totalSkippedFiles,
            totalSkippedDirectories: totalSkippedDirectories,
            totalReparsePointsSkipped: totalReparsePointsSkipped,
            totalInaccessibleCount: totalInaccessible,
            totalMetadataErrors: totalMetadataErrors,
            warnings: warnings,
            evaluatedTargets: evaluatedTargets,
            candidates: candidates,
            driveSummaries: driveSummaries,
            categorySummaries: categorySummaries,
            wasCancelled: wasCancelled,
            wasPartial: wasPartial,
            reachedCandidateLimit: reachedCandidateLimit,
            minimumFileAgeDays: request.MinimumFileAgeDays);
    }

    private static ScanStatus DetermineStatus(
        bool wasCancelled,
        bool wasPartial,
        int warningCount,
        int inaccessibleCount,
        int metadataErrors)
    {
        if (wasCancelled)
        {
            return ScanStatus.Cancelled;
        }

        if (wasPartial)
        {
            return ScanStatus.Partial;
        }

        if (warningCount > 0 || inaccessibleCount > 0 || metadataErrors > 0)
        {
            return ScanStatus.CompletedWithWarnings;
        }

        return ScanStatus.Completed;
    }

    private sealed class DriveAccumulator(string driveId)
    {
        public string DriveId { get; } = driveId;
        public int TargetsScanned { get; set; }
        public int CandidateFiles { get; set; }
        public long CandidateBytes { get; set; }
        public int SkippedEntries { get; set; }
    }

    private sealed class CategoryAccumulator(CleanupCategory category, string displayName)
    {
        public CleanupCategory Category { get; } = category;
        public string DisplayName { get; set; } = displayName;
        public int TargetsScanned { get; set; }
        public int CandidateFiles { get; set; }
        public long CandidateBytes { get; set; }
        public int SkippedEntries { get; set; }
        public CleanupTargetStatus EffectiveStatus { get; set; } = CleanupTargetStatus.Unavailable;
        public string? StatusNote { get; set; }
    }
}
