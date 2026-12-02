using ClearDrive.Core.Enums;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Raw metadata snapshot collected from a single logical drive during OS enumeration.
/// Allows policy evaluation, normalization, and error isolation to be unit-tested
/// independently from the host machine's physical drives.
/// </summary>
public sealed record SystemDriveProbe(
    string Name,
    string RootPath,
    DriveKind DriveKind,
    bool IsReady,
    string? VolumeLabel = null,
    string? FileSystem = null,
    long TotalSizeBytes = 0L,
    long TotalFreeSpaceBytes = 0L,
    long AvailableFreeSpaceBytes = 0L,
    string? ProbeErrorMessage = null);

/// <summary>
/// Thin abstraction over <see cref="System.IO.DriveInfo.GetDrives"/> to enable
/// deterministic testing of discovery, filtering, and per-drive error isolation.
/// </summary>
public interface ISystemDriveProvider
{
    IReadOnlyList<SystemDriveProbe> EnumerateDrives(CancellationToken cancellationToken = default);
}
