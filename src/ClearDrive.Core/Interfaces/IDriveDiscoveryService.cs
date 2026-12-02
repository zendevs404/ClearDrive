using ClearDrive.Core.Models;
using ClearDrive.Core.Options;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Discovers eligible mounted Windows logical storage volumes and captures read-only capacity snapshots.
/// </summary>
public interface IDriveDiscoveryService
{
    /// <summary>
    /// Discovers eligible logical drives matching <paramref name="options"/>.
    /// </summary>
    Task<IReadOnlyList<DriveSnapshot>> GetDrivesAsync(
        DriveScopeOptions options,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Performs a full logical drive discovery pass returning both valid eligible drives
    /// and diagnostic details for any skipped or inaccessible volumes.
    /// </summary>
    Task<DriveDiscoveryResult> DiscoverAsync(
        DriveScopeOptions options,
        CancellationToken cancellationToken = default);
}
