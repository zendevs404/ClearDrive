using ClearDrive.Core.Models;
using ClearDrive.Core.Options;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Filters <see cref="DriveSnapshot"/> collections according to ClearDrive's volume eligibility policy.
/// Used alongside future Windows volume enumeration in Phase 2.
/// </summary>
public sealed class DriveScopeEvaluator
{
    public bool IsEligible(DriveSnapshot snapshot, DriveScopeOptions options)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(options);

        if (!snapshot.IsReady)
        {
            return false;
        }

        return options.IsDriveKindEligible(snapshot.DriveKind);
    }

    public IReadOnlyList<DriveSnapshot> FilterEligibleDrives(
        IEnumerable<DriveSnapshot> drives,
        DriveScopeOptions options)
    {
        ArgumentNullException.ThrowIfNull(drives);
        ArgumentNullException.ThrowIfNull(options);

        return drives
            .Where(drive => IsEligible(drive, options))
            .OrderBy(drive => drive.RootPath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
