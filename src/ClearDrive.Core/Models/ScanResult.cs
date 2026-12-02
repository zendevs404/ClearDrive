using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Complete immutable outcome of a non-destructive Phase 3 temporary file scan session.
/// </summary>
public sealed class ScanResult
{
    public ScanResult(
        string scanSessionId,
        DateTimeOffset startedAtUtc,
        DateTimeOffset completedAtUtc,
        ScanStatus status,
        int totalFilesInspected,
        int totalSkippedFiles,
        int totalSkippedDirectories,
        int totalReparsePointsSkipped,
        int totalInaccessibleCount,
        int totalMetadataErrors,
        IReadOnlyList<string> warnings,
        IReadOnlyList<CleanupTarget> evaluatedTargets,
        IReadOnlyList<CleanupCandidate> candidates,
        IReadOnlyList<ScanDriveSummary> driveSummaries,
        IReadOnlyList<ScanCategorySummary> categorySummaries,
        bool wasCancelled,
        bool wasPartial,
        bool reachedCandidateLimit,
        int minimumFileAgeDays)
    {
        ScanSessionId = string.IsNullOrWhiteSpace(scanSessionId) ? Guid.NewGuid().ToString("N") : scanSessionId;
        StartedAtUtc = startedAtUtc.ToUniversalTime();
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        Duration = CompletedAtUtc >= StartedAtUtc ? CompletedAtUtc - StartedAtUtc : TimeSpan.Zero;
        Status = status;
        TotalFilesInspected = Math.Max(0, totalFilesInspected);
        TotalSkippedFiles = Math.Max(0, totalSkippedFiles);
        TotalSkippedDirectories = Math.Max(0, totalSkippedDirectories);
        TotalReparsePointsSkipped = Math.Max(0, totalReparsePointsSkipped);
        TotalInaccessibleCount = Math.Max(0, totalInaccessibleCount);
        TotalMetadataErrors = Math.Max(0, totalMetadataErrors);
        Warnings = warnings ?? Array.Empty<string>();
        EvaluatedTargets = evaluatedTargets ?? Array.Empty<CleanupTarget>();
        Candidates = candidates ?? Array.Empty<CleanupCandidate>();
        DriveSummaries = driveSummaries ?? Array.Empty<ScanDriveSummary>();
        CategorySummaries = categorySummaries ?? Array.Empty<ScanCategorySummary>();
        WasCancelled = wasCancelled;
        WasPartial = wasPartial;
        ReachedCandidateLimit = reachedCandidateLimit;
        MinimumFileAgeDays = minimumFileAgeDays;

        long totalBytes = 0L;
        foreach (CleanupCandidate candidate in Candidates)
        {
            totalBytes = checked(totalBytes + candidate.SizeBytes);
        }

        TotalCandidatesFound = Candidates.Count;
        TotalCandidateBytes = totalBytes;
    }

    public string ScanSessionId { get; }

    public DateTimeOffset StartedAtUtc { get; }

    public DateTimeOffset CompletedAtUtc { get; }

    public TimeSpan Duration { get; }

    public ScanStatus Status { get; }

    public int TotalFilesInspected { get; }

    public int TotalCandidatesFound { get; }

    public long TotalCandidateBytes { get; }

    public int TotalSkippedFiles { get; }

    public int TotalSkippedDirectories { get; }

    public int TotalReparsePointsSkipped { get; }

    public int TotalInaccessibleCount { get; }

    public int TotalMetadataErrors { get; }

    public IReadOnlyList<string> Warnings { get; }

    public IReadOnlyList<CleanupTarget> EvaluatedTargets { get; }

    public IReadOnlyList<CleanupCandidate> Candidates { get; }

    public IReadOnlyList<ScanDriveSummary> DriveSummaries { get; }

    public IReadOnlyList<ScanCategorySummary> CategorySummaries { get; }

    public bool WasCancelled { get; }

    public bool WasPartial { get; }

    public bool ReachedCandidateLimit { get; }

    public int MinimumFileAgeDays { get; }

    public ScanSummary ToSummary() =>
        new(
            Status: Status,
            TotalFilesInspected: TotalFilesInspected,
            TotalCandidateFiles: TotalCandidatesFound,
            EstimatedCandidateBytes: TotalCandidateBytes,
            ScannedDriveCount: DriveSummaries.Count,
            ScannedCategoryCount: CategorySummaries.Count(c => c.TargetsScanned > 0),
            SkippedFileCount: TotalSkippedFiles,
            SkippedDirectoryCount: TotalSkippedDirectories,
            WarningCount: Warnings.Count,
            ScanDuration: Duration,
            CompletedAtUtc: CompletedAtUtc,
            WasCancelled: WasCancelled,
            WasPartial: WasPartial);
}
