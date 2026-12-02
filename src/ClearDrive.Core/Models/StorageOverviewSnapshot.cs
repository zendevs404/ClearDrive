using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Aggregate storage summary computed across a deduplicated set of eligible logical volumes.
/// Represents combined storage across detected volumes, never a single physical disk.
/// </summary>
public sealed record StorageOverviewSnapshot(
    int TotalDrives,
    int FixedDriveCount,
    int RemovableDriveCount,
    long TotalCapacityBytes,
    long TotalUsedBytes,
    long TotalFreeSpaceBytes,
    long TotalAvailableFreeSpaceBytes,
    double UsedPercentage,
    double FreePercentage,
    int LowStorageDriveCount,
    int CriticalStorageDriveCount,
    StorageHealthState OverallHealthState,
    DateTimeOffset? LastRefreshedUtc)
{
    public static StorageOverviewSnapshot Empty(DateTimeOffset? lastRefreshedUtc = null) =>
        new(
            TotalDrives: 0,
            FixedDriveCount: 0,
            RemovableDriveCount: 0,
            TotalCapacityBytes: 0L,
            TotalUsedBytes: 0L,
            TotalFreeSpaceBytes: 0L,
            TotalAvailableFreeSpaceBytes: 0L,
            UsedPercentage: 0d,
            FreePercentage: 0d,
            LowStorageDriveCount: 0,
            CriticalStorageDriveCount: 0,
            OverallHealthState: StorageHealthState.Normal,
            LastRefreshedUtc: lastRefreshedUtc);
}
