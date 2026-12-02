using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Options;

/// <summary>
/// Configures which logical storage volumes are eligible for ClearDrive discovery and analysis.
/// By default, all mounted ready local fixed and removable volumes are included while
/// network, optical, RAM, and unknown volumes are excluded.
/// </summary>
public sealed record DriveScopeOptions
{
    public bool AllMountedLocalVolumes { get; init; } = true;

    public bool IncludeFixedDrives { get; init; } = true;

    public bool IncludeRemovableDrives { get; init; } = true;

    public bool ExcludeNetworkDrives { get; init; } = true;

    public bool ExcludeOpticalDrives { get; init; } = true;

    /// <summary>
    /// Creates the default ClearDrive scope targeting all eligible mounted local volumes.
    /// </summary>
    public static DriveScopeOptions Default => new();

    /// <summary>
    /// Evaluates whether a volume of the specified <see cref="DriveKind"/> is eligible
    /// under the current scope options.
    /// </summary>
    public bool IsDriveKindEligible(DriveKind driveKind)
    {
        return driveKind switch
        {
            DriveKind.Fixed => IncludeFixedDrives,
            DriveKind.Removable => IncludeRemovableDrives,
            DriveKind.Network => !ExcludeNetworkDrives,
            DriveKind.Optical => !ExcludeOpticalDrives,
            DriveKind.Ram => false,
            DriveKind.Unknown => false,
            _ => false
        };
    }

    /// <summary>
    /// Returns a concise human-readable description of the active drive scope.
    /// </summary>
    public string ToSummaryText()
    {
        if (IncludeFixedDrives && IncludeRemovableDrives && ExcludeNetworkDrives && ExcludeOpticalDrives)
        {
            return "All eligible local & removable volumes";
        }

        if (IncludeFixedDrives && !IncludeRemovableDrives)
        {
            return "Fixed local volumes only";
        }

        if (!IncludeFixedDrives && IncludeRemovableDrives)
        {
            return "Removable volumes only";
        }

        if (!IncludeFixedDrives && !IncludeRemovableDrives)
        {
            return "No local volume types enabled";
        }

        return "Custom volume scope";
    }
}
