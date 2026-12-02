using ClearDrive.Core.Enums;
using ClearDrive.Core.Options;

namespace ClearDrive.Core.Models;

/// <summary>
/// Centralized Phase 4 safety policy governing cleanup planning, revalidation, and controlled deletion.
/// Enables deletion ONLY for UserTemporaryFiles and WindowsTemporaryFiles with strict safety defaults.
/// </summary>
public sealed record CleanupPolicy
{
    public const int MinimumSafetyFloorAgeDays = 7;
    public const int DefaultMaximumScanAgeMinutes = 30;

    public DriveScopeOptions DriveScope { get; init; } = DriveScopeOptions.Default;

    /// <summary>
    /// Phase 4 strict execution category allowlist. All other scanned categories remain scan-only.
    /// </summary>
    public IReadOnlySet<CleanupCategory> EnabledCategories { get; init; } = new HashSet<CleanupCategory>
    {
        CleanupCategory.UserTemporaryFiles,
        CleanupCategory.WindowsTemporaryFiles
    };

    /// <summary>
    /// Minimum age in days required before a file may be cleaned. Phase 4 enforces a 7-day floor.
    /// </summary>
    public int MinimumFileAgeDays { get; init; } = MinimumSafetyFloorAgeDays;

    public TimeSpan MaximumScanAge { get; init; } = TimeSpan.FromMinutes(DefaultMaximumScanAgeMinutes);

    public bool AllowDirectoryDeletion { get; init; } = false;

    public bool AllowReparsePointDeletion { get; init; } = false;

    public bool AllowReadOnlyFileDeletion { get; init; } = false;

    public bool AllowSystemFileDeletion { get; init; } = false;

    public bool AllowUnknownTargetDeletion { get; init; } = false;

    public bool RequireExplicitConfirmation { get; init; } = true;

    public bool RequireFileIdentityValidation { get; init; } = true;

    public bool AllowAdministratorElevation { get; init; } = false;

    // Phase 1 compatible aliases
    public TimeSpan MinimumFileAge => TimeSpan.FromDays(EffectiveMinimumFileAgeDays);

    public bool RequireConfirmationBeforeDeletion => RequireExplicitConfirmation;

    public bool SkipReparsePoints => !AllowReparsePointDeletion;

    /// <summary>
    /// Phase 4 enforces a hard 7-day safety floor so execution policy cannot silently drop below 7 days.
    /// </summary>
    public int EffectiveMinimumFileAgeDays => Math.Max(MinimumSafetyFloorAgeDays, MinimumFileAgeDays);

    public bool IsCategoryExecutionEnabled(CleanupCategory category) =>
        EnabledCategories.Contains(category)
        && category is CleanupCategory.UserTemporaryFiles or CleanupCategory.WindowsTemporaryFiles;

    public static CleanupPolicy SafeDefault => new();
}
