using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Configuration model for future Windows Task Scheduler automatic cleanup.
/// </summary>
public sealed record ScheduleConfiguration
{
    public bool IsEnabled { get; init; } = false;

    public ScheduleFrequency Frequency { get; init; } = ScheduleFrequency.Weekly;

    public TimeOnly PreferredExecutionTime { get; init; } = new(3, 0);

    public IReadOnlyList<string> SelectedDriveIds { get; init; } = Array.Empty<string>();

    public IReadOnlySet<CleanupCategory> SelectedCategories { get; init; } = new HashSet<CleanupCategory>
    {
        CleanupCategory.UserTemporaryFiles,
        CleanupCategory.ThumbnailCache,
        CleanupCategory.ShaderCache
    };

    public bool RequireUserConfirmationBeforeRun { get; init; } = true;

    public static ScheduleConfiguration DisabledDefault => new();
}
