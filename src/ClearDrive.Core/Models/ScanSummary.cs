using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Per-drive aggregate breakdown of a completed or partial scan session.
/// </summary>
public sealed record ScanDriveSummary(
    string DriveId,
    int TargetsScanned,
    int CandidateFiles,
    long EstimatedCandidateBytes,
    int SkippedEntries,
    bool HasSupportedTargets);

/// <summary>
/// Per-category aggregate breakdown of a completed or partial scan session.
/// </summary>
public sealed record ScanCategorySummary(
    CleanupCategory Category,
    string DisplayName,
    int TargetsScanned,
    int CandidateFiles,
    long EstimatedCandidateBytes,
    int SkippedEntries,
    CleanupTargetStatus EffectiveStatus,
    string? StatusNote = null);

/// <summary>
/// Compact reusable summary of a scan session suitable for Dashboard and status banners.
/// </summary>
public sealed record ScanSummary(
    ScanStatus Status,
    int TotalFilesInspected,
    int TotalCandidateFiles,
    long EstimatedCandidateBytes,
    int ScannedDriveCount,
    int ScannedCategoryCount,
    int SkippedFileCount,
    int SkippedDirectoryCount,
    int WarningCount,
    TimeSpan ScanDuration,
    DateTimeOffset CompletedAtUtc,
    bool WasCancelled,
    bool WasPartial);
