using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Core.Services;

/// <summary>
/// Pure, deterministic storage metrics calculator that aggregates capacity across
/// deduplicated logical volumes without ever dividing by zero or producing NaN/Infinity.
/// </summary>
public sealed class StorageAnalyticsCalculator
{
    public StorageOverviewSnapshot CalculateOverview(
        IEnumerable<DriveSnapshot> drives,
        DateTimeOffset? lastRefreshedUtc = null)
    {
        ArgumentNullException.ThrowIfNull(drives);

        // Deduplicate by case-insensitive normalized root identifier so volumes are never double-counted.
        var uniqueDrives = new Dictionary<string, DriveSnapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (DriveSnapshot drive in drives)
        {
            if (drive is null)
            {
                continue;
            }

            string normalizedKey = DriveSnapshot.NormalizeRootPath(drive.DriveId);
            uniqueDrives.TryAdd(normalizedKey, drive);
        }

        if (uniqueDrives.Count == 0)
        {
            return StorageOverviewSnapshot.Empty(lastRefreshedUtc?.ToUniversalTime());
        }

        int fixedCount = 0;
        int removableCount = 0;
        long totalCapacity = 0L;
        long totalFreeSpace = 0L;
        long totalUsed = 0L;
        long totalAvailableFreeSpace = 0L;
        int lowStorageCount = 0;
        int criticalStorageCount = 0;

        foreach (DriveSnapshot drive in uniqueDrives.Values)
        {
            if (drive.DriveKind == DriveKind.Fixed)
            {
                fixedCount++;
            }
            else if (drive.DriveKind == DriveKind.Removable)
            {
                removableCount++;
            }

            totalCapacity = checked(totalCapacity + drive.TotalSizeBytes);
            totalFreeSpace = checked(totalFreeSpace + drive.TotalFreeSpaceBytes);
            totalUsed = checked(totalUsed + drive.UsedSpaceBytes);
            totalAvailableFreeSpace = checked(totalAvailableFreeSpace + drive.AvailableFreeSpaceBytes);

            if (drive.HealthState == StorageHealthState.Critical)
            {
                criticalStorageCount++;
            }
            else if (drive.HealthState == StorageHealthState.Low)
            {
                lowStorageCount++;
            }
        }

        double usedPercentage = CalculatePercentage(totalUsed, totalCapacity);
        double freePercentage = CalculatePercentage(totalFreeSpace, totalCapacity);

        StorageHealthState overallHealth = criticalStorageCount > 0
            ? StorageHealthState.Critical
            : lowStorageCount > 0
                ? StorageHealthState.Low
                : StorageHealthThresholds.Evaluate(totalCapacity, totalFreeSpace);

        return new StorageOverviewSnapshot(
            TotalDrives: uniqueDrives.Count,
            FixedDriveCount: fixedCount,
            RemovableDriveCount: removableCount,
            TotalCapacityBytes: totalCapacity,
            TotalUsedBytes: totalUsed,
            TotalFreeSpaceBytes: totalFreeSpace,
            TotalAvailableFreeSpaceBytes: totalAvailableFreeSpace,
            UsedPercentage: usedPercentage,
            FreePercentage: freePercentage,
            LowStorageDriveCount: lowStorageCount,
            CriticalStorageDriveCount: criticalStorageCount,
            OverallHealthState: overallHealth,
            LastRefreshedUtc: lastRefreshedUtc?.ToUniversalTime());
    }

    public static double CalculatePercentage(long partBytes, long totalBytes)
    {
        if (totalBytes <= 0 || partBytes <= 0)
        {
            return 0d;
        }

        double ratio = (double)partBytes / totalBytes * 100d;
        return double.IsFinite(ratio) ? Math.Clamp(ratio, 0d, 100d) : 0d;
    }
}
