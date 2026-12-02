namespace ClearDrive.Core.Models;

/// <summary>
/// Full result of a logical drive discovery pass, including valid eligible snapshots
/// and structured diagnostics for any skipped or inaccessible drives.
/// </summary>
public sealed class DriveDiscoveryResult
{
    public DriveDiscoveryResult(
        IReadOnlyList<DriveSnapshot> drives,
        IReadOnlyList<SkippedDriveInfo> skippedDrives,
        DateTimeOffset completedAtUtc)
    {
        Drives = drives ?? throw new ArgumentNullException(nameof(drives));
        SkippedDrives = skippedDrives ?? throw new ArgumentNullException(nameof(skippedDrives));
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
    }

    public IReadOnlyList<DriveSnapshot> Drives { get; }

    public IReadOnlyList<SkippedDriveInfo> SkippedDrives { get; }

    public DateTimeOffset CompletedAtUtc { get; }

    public int ErrorSkipCount => SkippedDrives.Count(s => s.IsError);

    public static DriveDiscoveryResult Empty(DateTimeOffset? timestampUtc = null) =>
        new(
            Array.Empty<DriveSnapshot>(),
            Array.Empty<SkippedDriveInfo>(),
            timestampUtc ?? DateTimeOffset.UtcNow);
}
