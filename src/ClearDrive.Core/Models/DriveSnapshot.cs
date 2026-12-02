using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Represents an immutable point-in-time snapshot of a discovered logical storage volume.
/// Uses <see cref="TotalFreeSpaceBytes"/> for volume used/free capacity calculations and
/// preserves <see cref="AvailableFreeSpaceBytes"/> as an informational per-user quota metric.
/// </summary>
public sealed class DriveSnapshot
{
    /// <summary>
    /// Phase 1 compatible constructor where total free space equals available free space.
    /// </summary>
    public DriveSnapshot(
        string driveId,
        string displayName,
        string rootPath,
        DriveKind driveKind,
        string fileSystem,
        long totalSizeBytes,
        long availableFreeSpaceBytes,
        bool isReady)
        : this(
            driveId,
            displayName,
            rootPath,
            driveKind,
            fileSystem,
            totalSizeBytes,
            totalFreeSpaceBytes: availableFreeSpaceBytes,
            availableFreeSpaceBytes: availableFreeSpaceBytes,
            isReady: isReady)
    {
    }

    /// <summary>
    /// Full Phase 2 constructor preserving both overall volume free space and user-available free space.
    /// </summary>
    public DriveSnapshot(
        string driveId,
        string displayName,
        string rootPath,
        DriveKind driveKind,
        string fileSystem,
        long totalSizeBytes,
        long totalFreeSpaceBytes,
        long availableFreeSpaceBytes,
        bool isReady)
    {
        if (string.IsNullOrWhiteSpace(driveId))
        {
            throw new ArgumentException("Drive identifier cannot be null or whitespace.", nameof(driveId));
        }

        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentException("Root path cannot be null or whitespace.", nameof(rootPath));
        }

        if (totalSizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalSizeBytes), totalSizeBytes, "Total size cannot be negative.");
        }

        if (totalFreeSpaceBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalFreeSpaceBytes),
                totalFreeSpaceBytes,
                "Total free space cannot be negative.");
        }

        if (availableFreeSpaceBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableFreeSpaceBytes),
                availableFreeSpaceBytes,
                "Available free space cannot be negative.");
        }

        if (totalFreeSpaceBytes > totalSizeBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalFreeSpaceBytes),
                totalFreeSpaceBytes,
                "Total free space cannot exceed total drive capacity.");
        }

        if (availableFreeSpaceBytes > totalSizeBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(availableFreeSpaceBytes),
                availableFreeSpaceBytes,
                "Available free space cannot exceed total drive capacity.");
        }

        RootPath = NormalizeRootPath(rootPath);
        DriveId = NormalizeRootPath(driveId);
        DriveLetter = ExtractDriveLetter(RootPath);
        DriveKind = driveKind;
        FileSystem = string.IsNullOrWhiteSpace(fileSystem) ? "Unknown" : fileSystem.Trim();
        TotalSizeBytes = totalSizeBytes;
        TotalFreeSpaceBytes = totalFreeSpaceBytes;
        AvailableFreeSpaceBytes = availableFreeSpaceBytes;
        IsReady = isReady;
        DisplayName = string.IsNullOrWhiteSpace(displayName)
            ? BuildFallbackDisplayName(DriveKind, DriveLetter)
            : displayName.Trim();
    }

    /// <summary>
    /// Session-level normalized logical root identifier (e.g., <c>C:\</c>).
    /// Not a permanent physical hardware identifier.
    /// </summary>
    public string DriveId { get; }

    public string DisplayName { get; }

    public string RootPath { get; }

    /// <summary>
    /// Concise logical drive letter badge (e.g., <c>C:</c>).
    /// </summary>
    public string DriveLetter { get; }

    public DriveKind DriveKind { get; }

    public string FileSystem { get; }

    public long TotalSizeBytes { get; }

    /// <summary>
    /// Total free space on the volume (<c>DriveInfo.TotalFreeSpace</c>).
    /// Used as the authoritative free capacity for volume usage math.
    /// </summary>
    public long TotalFreeSpaceBytes { get; }

    /// <summary>
    /// Free space available to the current user (<c>DriveInfo.AvailableFreeSpace</c>).
    /// </summary>
    public long AvailableFreeSpaceBytes { get; }

    public bool IsReady { get; }

    /// <summary>
    /// Derived volume used capacity guarded against negative values.
    /// </summary>
    public long UsedSpaceBytes => Math.Max(0L, TotalSizeBytes - TotalFreeSpaceBytes);

    /// <summary>
    /// Finite volume used percentage clamped to [0, 100]. Returns 0 when total capacity is 0.
    /// </summary>
    public double UsedPercentage =>
        TotalSizeBytes <= 0
            ? 0d
            : Math.Clamp((double)UsedSpaceBytes / TotalSizeBytes * 100d, 0d, 100d);

    /// <summary>
    /// Finite volume free percentage clamped to [0, 100]. Returns 0 when total capacity is 0.
    /// </summary>
    public double FreePercentage =>
        TotalSizeBytes <= 0
            ? 0d
            : Math.Clamp((double)TotalFreeSpaceBytes / TotalSizeBytes * 100d, 0d, 100d);

    /// <summary>
    /// Phase 1 compatible alias for <see cref="UsedPercentage"/>.
    /// </summary>
    public double UtilizationPercentage => UsedPercentage;

    public StorageHealthState HealthState =>
        StorageHealthThresholds.Evaluate(TotalSizeBytes, TotalFreeSpaceBytes);

    public bool IsLowStorage => HealthState != StorageHealthState.Normal;

    /// <summary>
    /// Formats a user-facing volume title combining volume label (or safe fallback) with drive letter.
    /// Examples: <c>Windows (C:)</c>, <c>Local Disk (D:)</c>, <c>Removable Disk (E:)</c>.
    /// </summary>
    public static string FormatDisplayName(string? volumeLabel, DriveKind driveKind, string rootPath)
    {
        string letter = ExtractDriveLetter(NormalizeRootPath(rootPath));
        string trimmedLabel = volumeLabel?.Trim() ?? string.Empty;

        if (!string.IsNullOrEmpty(trimmedLabel))
        {
            return string.IsNullOrEmpty(letter) ? trimmedLabel : $"{trimmedLabel} ({letter})";
        }

        return BuildFallbackDisplayName(driveKind, letter);
    }

    /// <summary>
    /// Normalizes a logical Windows drive root (e.g., <c>c:</c> or <c>c:/</c> -> <c>C:\</c>).
    /// </summary>
    public static string NormalizeRootPath(string rawPath)
    {
        string trimmed = rawPath.Trim().Replace('/', '\\');

        if (trimmed.Length == 2 && char.IsLetter(trimmed[0]) && trimmed[1] == ':')
        {
            return $"{char.ToUpperInvariant(trimmed[0])}:\\";
        }

        if (trimmed.Length >= 3 && char.IsLetter(trimmed[0]) && trimmed[1] == ':' && trimmed[2] == '\\')
        {
            string normalizedDrive = $"{char.ToUpperInvariant(trimmed[0])}:\\";
            return trimmed.Length == 3 ? normalizedDrive : normalizedDrive + trimmed[3..].TrimStart('\\');
        }

        return trimmed;
    }

    private static string ExtractDriveLetter(string normalizedRoot)
    {
        if (normalizedRoot.Length >= 2 && char.IsLetter(normalizedRoot[0]) && normalizedRoot[1] == ':')
        {
            return $"{char.ToUpperInvariant(normalizedRoot[0])}:";
        }

        return normalizedRoot.TrimEnd('\\');
    }

    private static string BuildFallbackDisplayName(DriveKind driveKind, string letter)
    {
        string prefix = driveKind switch
        {
            DriveKind.Removable => "Removable Disk",
            DriveKind.Fixed => "Local Disk",
            _ => "Storage Volume"
        };

        return string.IsNullOrEmpty(letter) ? prefix : $"{prefix} ({letter})";
    }
}
