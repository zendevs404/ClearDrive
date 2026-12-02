using System.Globalization;
using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.App.Models;

/// <summary>
/// Formatted presentation projection of <see cref="StorageOverviewSnapshot"/>.
/// Always presents aggregate values transparently as combined storage across detected volumes.
/// </summary>
public sealed class StorageOverviewViewModel
{
    public StorageOverviewViewModel(StorageOverviewSnapshot snapshot)
    {
        Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
    }

    public StorageOverviewSnapshot Snapshot { get; }

    public bool HasDrives => Snapshot.TotalDrives > 0;

    public string TotalCapacityText => HasDrives ? ByteSizeFormatter.Format(Snapshot.TotalCapacityBytes) : "—";

    public string TotalUsedText => HasDrives ? ByteSizeFormatter.Format(Snapshot.TotalUsedBytes) : "—";

    public string TotalFreeText => HasDrives ? ByteSizeFormatter.Format(Snapshot.TotalFreeSpaceBytes) : "—";

    public string AvailableToUserText => HasDrives ? ByteSizeFormatter.Format(Snapshot.TotalAvailableFreeSpaceBytes) : "—";

    public double UsedPercentage => Snapshot.UsedPercentage;

    public double FreePercentage => Snapshot.FreePercentage;

    public string UsedPercentageText =>
        HasDrives
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}% Used", Snapshot.UsedPercentage)
            : "—";

    public string FreePercentageText =>
        HasDrives
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}% Free", Snapshot.FreePercentage)
            : "—";

    public string VolumeCountBadgeText =>
        Snapshot.TotalDrives switch
        {
            0 => "0 Volumes",
            1 => "1 Volume Detected",
            _ => $"{Snapshot.TotalDrives} Volumes Detected"
        };

    public string CombinedScopeCaption =>
        HasDrives
            ? $"Combined storage across {Snapshot.TotalDrives} detected {(Snapshot.TotalDrives == 1 ? "volume" : "volumes")} ({Snapshot.FixedDriveCount} fixed, {Snapshot.RemovableDriveCount} removable)"
            : "Combined storage across detected volumes";

    public StorageHealthState HealthState => Snapshot.OverallHealthState;

    public StatusBadgeTone HealthTone =>
        !HasDrives
            ? StatusBadgeTone.Neutral
            : Snapshot.OverallHealthState switch
            {
                StorageHealthState.Critical => StatusBadgeTone.Error,
                StorageHealthState.Low => StatusBadgeTone.Warning,
                _ => StatusBadgeTone.Accent
            };

    public string HealthStatusLabel =>
        !HasDrives
            ? "No Volumes"
            : Snapshot.OverallHealthState switch
            {
                StorageHealthState.Critical => $"{VolumeCountBadgeText} • Critical Space",
                StorageHealthState.Low => $"{VolumeCountBadgeText} • Low Space",
                _ => VolumeCountBadgeText
            };

    public static string FormatLastRefreshed(DateTimeOffset? lastRefreshedUtc)
    {
        if (lastRefreshedUtc is null)
        {
            return "Not refreshed yet";
        }

        return $"Updated {lastRefreshedUtc.Value.ToLocalTime():HH:mm:ss}";
    }
}
