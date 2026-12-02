using System.Diagnostics;
using System.Security;
using ClearDrive.Core.Enums;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Production Windows/.NET logical volume provider backed by <see cref="DriveInfo.GetDrives"/>.
/// Strictly reads volume-level capacity metadata only — never scans directories or files.
/// </summary>
public sealed class SystemDriveInfoProvider : ISystemDriveProvider
{
    public IReadOnlyList<SystemDriveProbe> EnumerateDrives(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        DriveInfo[] drives = DriveInfo.GetDrives();
        var probes = new List<SystemDriveProbe>(drives.Length);

        foreach (DriveInfo drive in drives)
        {
            cancellationToken.ThrowIfCancellationRequested();
            probes.Add(ProbeSingleDrive(drive));
        }

        return probes;
    }

    private static SystemDriveProbe ProbeSingleDrive(DriveInfo drive)
    {
        string rawName = string.Empty;
        string rootPath = string.Empty;
        DriveKind driveKind = DriveKind.Unknown;

        try
        {
            rawName = drive.Name ?? string.Empty;
            rootPath = SafeGetRootPath(drive, rawName);
            driveKind = MapDriveType(drive.DriveType);

            // Never access VolumeLabel, DriveFormat, or size properties before checking IsReady.
            if (!drive.IsReady)
            {
                return new SystemDriveProbe(
                    Name: rawName,
                    RootPath: rootPath,
                    DriveKind: driveKind,
                    IsReady: false);
            }

            string? volumeLabel = TryReadOptionalMetadata(() => drive.VolumeLabel, rawName, "VolumeLabel");
            string? fileSystem = TryReadOptionalMetadata(() => drive.DriveFormat, rawName, "DriveFormat");
            long totalSize = drive.TotalSize;
            long totalFreeSpace = drive.TotalFreeSpace;
            long availableFreeSpace = drive.AvailableFreeSpace;

            return new SystemDriveProbe(
                Name: rawName,
                RootPath: rootPath,
                DriveKind: driveKind,
                IsReady: true,
                VolumeLabel: volumeLabel,
                FileSystem: fileSystem,
                TotalSizeBytes: totalSize,
                TotalFreeSpaceBytes: totalFreeSpace,
                AvailableFreeSpaceBytes: availableFreeSpace);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or DriveNotFoundException)
        {
            Debug.WriteLine($"[ClearDrive] Skipped inaccessible drive '{rawName}': {ex.GetType().Name} - {ex.Message}");
            return new SystemDriveProbe(
                Name: rawName,
                RootPath: string.IsNullOrWhiteSpace(rootPath) ? rawName : rootPath,
                DriveKind: driveKind,
                IsReady: false,
                ProbeErrorMessage: FormatFriendlyProbeError(ex));
        }
    }

    private static string SafeGetRootPath(DriveInfo drive, string fallbackName)
    {
        try
        {
            return drive.RootDirectory?.FullName ?? fallbackName;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            Debug.WriteLine($"[ClearDrive] Could not resolve RootDirectory for '{fallbackName}': {ex.Message}");
            return fallbackName;
        }
    }

    private static string? TryReadOptionalMetadata(Func<string> reader, string driveName, string propertyName)
    {
        try
        {
            return reader();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or DriveNotFoundException)
        {
            Debug.WriteLine($"[ClearDrive] Optional metadata '{propertyName}' unavailable for '{driveName}': {ex.Message}");
            return null;
        }
    }

    private static DriveKind MapDriveType(DriveType driveType) =>
        driveType switch
        {
            DriveType.Fixed => DriveKind.Fixed,
            DriveType.Removable => DriveKind.Removable,
            DriveType.Network => DriveKind.Network,
            DriveType.CDRom => DriveKind.Optical,
            DriveType.Ram => DriveKind.Ram,
            _ => DriveKind.Unknown
        };

    private static string FormatFriendlyProbeError(Exception ex) =>
        ex switch
        {
            UnauthorizedAccessException or SecurityException => "Access denied while querying volume metadata.",
            DriveNotFoundException => "Volume was disconnected before metadata could be read.",
            IOException => "Volume could not be read or media is unavailable.",
            _ => "Volume metadata could not be retrieved."
        };
}
