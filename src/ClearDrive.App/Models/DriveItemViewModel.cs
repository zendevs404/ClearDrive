using System.Globalization;
using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.Models;

/// <summary>
/// Presentation wrapper over <see cref="DriveSnapshot"/> holding transient UI selection
/// state and formatted tabular capacity readouts without mutating domain models.
/// </summary>
public sealed partial class DriveItemViewModel : ObservableObject
{
    private readonly Action<string, bool>? _selectionChangedCallback;
    private bool _suppressCallback;

    public DriveItemViewModel(
        DriveSnapshot snapshot,
        bool isSelected,
        Action<string, bool>? selectionChangedCallback = null)
    {
        Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
        _selectionChangedCallback = selectionChangedCallback;

        _suppressCallback = true;
        IsSelected = isSelected;
        _suppressCallback = false;
    }

    public DriveSnapshot Snapshot { get; }

    public string DriveId => Snapshot.DriveId;

    public string DisplayName => Snapshot.DisplayName;

    public string DriveLetter => Snapshot.DriveLetter;

    public string RootPath => Snapshot.RootPath;

    public DriveKind DriveKind => Snapshot.DriveKind;

    public string FileSystem => Snapshot.FileSystem;

    public bool IsReady => Snapshot.IsReady;

    public long TotalSizeBytes => Snapshot.TotalSizeBytes;

    public long UsedSpaceBytes => Snapshot.UsedSpaceBytes;

    public long TotalFreeSpaceBytes => Snapshot.TotalFreeSpaceBytes;

    public long AvailableFreeSpaceBytes => Snapshot.AvailableFreeSpaceBytes;

    public double UsedPercentage => Snapshot.UsedPercentage;

    public double FreePercentage => Snapshot.FreePercentage;

    public StorageHealthState HealthState => Snapshot.HealthState;

    /// <summary>
    /// Honest drive type label derived solely from DriveInfo.DriveType (never invents SSD/HDD).
    /// </summary>
    public string DriveTypeLabel =>
        Snapshot.DriveKind switch
        {
            DriveKind.Fixed => "Fixed Drive",
            DriveKind.Removable => "Removable Drive",
            DriveKind.Network => "Network Drive",
            DriveKind.Optical => "Optical Drive",
            DriveKind.Ram => "RAM Disk",
            _ => "Storage Volume"
        };

    public string DriveIconGlyph =>
        Snapshot.DriveKind == DriveKind.Removable
            ? "\uE88E"
            : "\uEDA2";

    public string TotalCapacityText => ByteSizeFormatter.Format(Snapshot.TotalSizeBytes);

    public string UsedCapacityText => ByteSizeFormatter.Format(Snapshot.UsedSpaceBytes);

    public string TotalFreeSpaceText => ByteSizeFormatter.Format(Snapshot.TotalFreeSpaceBytes);

    public string AvailableFreeSpaceText => ByteSizeFormatter.Format(Snapshot.AvailableFreeSpaceBytes);

    public string UsedPercentageText =>
        string.Format(CultureInfo.InvariantCulture, "{0:0.#}% Used", Snapshot.UsedPercentage);

    public string FreePercentageText =>
        string.Format(CultureInfo.InvariantCulture, "{0:0.#}% Free", Snapshot.FreePercentage);

    public bool HasLowStorageWarning => Snapshot.IsLowStorage;

    public string LowStorageWarningText =>
        Snapshot.HealthState switch
        {
            StorageHealthState.Critical => "Critical Space",
            StorageHealthState.Low => "Low Space",
            _ => "Healthy"
        };

    public StatusBadgeTone HealthTone =>
        Snapshot.HealthState switch
        {
            StorageHealthState.Critical => StatusBadgeTone.Error,
            StorageHealthState.Low => StatusBadgeTone.Warning,
            _ => StatusBadgeTone.Success
        };

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public void UpdateSelectionFromStore(bool isSelected)
    {
        if (IsSelected == isSelected)
        {
            return;
        }

        _suppressCallback = true;
        IsSelected = isSelected;
        _suppressCallback = false;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        if (!_suppressCallback)
        {
            _selectionChangedCallback?.Invoke(DriveId, value);
        }
    }
}
