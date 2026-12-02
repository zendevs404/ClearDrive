using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Centralized, purely informational free-space warning thresholds.
/// </summary>
public static class StorageHealthThresholds
{
    /// <summary>
    /// Volumes at or below 10% total free space show a low-storage informational warning.
    /// </summary>
    public const double LowFreeSpacePercentage = 10.0;

    /// <summary>
    /// Volumes at or below 5% total free space show a critical-storage informational warning.
    /// </summary>
    public const double CriticalFreeSpacePercentage = 5.0;

    public static StorageHealthState Evaluate(long totalSizeBytes, long totalFreeSpaceBytes)
    {
        if (totalSizeBytes <= 0)
        {
            return StorageHealthState.Normal;
        }

        double freePercentage = Math.Clamp((double)Math.Max(0L, totalFreeSpaceBytes) / totalSizeBytes * 100d, 0d, 100d);

        if (freePercentage <= CriticalFreeSpacePercentage)
        {
            return StorageHealthState.Critical;
        }

        if (freePercentage <= LowFreeSpacePercentage)
        {
            return StorageHealthState.Low;
        }

        return StorageHealthState.Normal;
    }
}
