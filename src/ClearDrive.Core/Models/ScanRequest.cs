using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Validated request specifying the drives, approved categories, age threshold, and safety bounds
/// for a non-destructive Phase 3 scan session. Never accepts arbitrary filesystem paths.
/// </summary>
public sealed record ScanRequest
{
    public const int DefaultMinimumFileAgeDays = 7;
    public const int DefaultMaximumDirectoryDepth = 16;
    public const int DefaultMaximumCandidateCount = 50_000;

    public IReadOnlyList<string> SelectedDriveIds { get; init; } = Array.Empty<string>();

    public IReadOnlyList<CleanupCategory> SelectedCategories { get; init; } = Array.Empty<CleanupCategory>();

    public int MinimumFileAgeDays { get; init; } = DefaultMinimumFileAgeDays;

    public int MaximumDirectoryDepth { get; init; } = DefaultMaximumDirectoryDepth;

    public int MaximumCandidateCount { get; init; } = DefaultMaximumCandidateCount;

    public (bool IsValid, string? ValidationError) Validate()
    {
        if (SelectedDriveIds is null || SelectedDriveIds.Count == 0 || SelectedDriveIds.All(string.IsNullOrWhiteSpace))
        {
            return (false, "Select at least one eligible drive before starting a scan.");
        }

        if (SelectedCategories is null || SelectedCategories.Count == 0)
        {
            return (false, "Select at least one cleanup category before starting a scan.");
        }

        if (MinimumFileAgeDays < 0 || MinimumFileAgeDays > 3650)
        {
            return (false, "Minimum file age threshold must be between 0 and 3,650 days.");
        }

        if (MaximumDirectoryDepth < 0 || MaximumDirectoryDepth > 64)
        {
            return (false, "Maximum directory depth must be between 0 and 64.");
        }

        if (MaximumCandidateCount <= 0 || MaximumCandidateCount > 250_000)
        {
            return (false, "Maximum candidate count must be between 1 and 250,000.");
        }

        return (true, null);
    }
}
