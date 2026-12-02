using System.Collections.ObjectModel;
using ClearDrive.App.Models;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearDrive.App.ViewModels;

public sealed partial class DrivesViewModel : ObservableObject, IDisposable
{
    private readonly IDriveScopeStateService _driveScopeStateService;
    private readonly IDriveInventoryStore _driveInventoryStore;
    private bool _isInitializingScope;
    private bool _disposed;

    public DrivesViewModel(
        IDriveScopeStateService driveScopeStateService,
        IDriveInventoryStore driveInventoryStore)
    {
        _driveScopeStateService = driveScopeStateService;
        _driveInventoryStore = driveInventoryStore;

        FilteredDrives = new ObservableCollection<DriveItemViewModel>();
        FilterOptions = new ObservableCollection<string>
        {
            "All Drives",
            "Fixed Drives",
            "Removable Drives"
        };
        SortOptions = new ObservableCollection<string>
        {
            "Drive Letter",
            "Name",
            "Total Capacity",
            "Used Capacity",
            "Available Space"
        };

        _isInitializingScope = true;
        DriveScopeOptions current = _driveScopeStateService.CurrentOptions;
        IncludeFixedDrives = current.IncludeFixedDrives;
        IncludeRemovableDrives = current.IncludeRemovableDrives;
        ExcludeNetworkDrives = current.ExcludeNetworkDrives;
        ExcludeOpticalDrives = current.ExcludeOpticalDrives;
        ScopeSummary = current.ToSummaryText();
        _isInitializingScope = false;

        SelectedFilterIndex = 0;
        SelectedSortIndex = 0;
        DetectedCountBadge = "0 Volumes";
        LastRefreshedText = "Discovering...";
        CombinedCapacityText = "—";
        CombinedUsedText = "—";
        CombinedFreeText = "—";
        TotalVolumesCountText = "0";
        SelectionSummaryText = "0 selected";
        ErrorMessage = string.Empty;
        HasError = false;
        SkippedVolumesNotice = string.Empty;
        HasSkippedVolumesNotice = false;
        EmptyStateTitle = "No eligible storage volumes found.";
        EmptyStateDescription =
            "ClearDrive evaluates mounted, ready fixed and removable logical volumes matching your scope settings. Connect a drive or adjust scope filters, then refresh.";

        _driveInventoryStore.InventoryChanged += OnInventoryChanged;
        SyncFromStore();
    }

    public ObservableCollection<DriveItemViewModel> FilteredDrives { get; }

    public ObservableCollection<string> FilterOptions { get; }

    public ObservableCollection<string> SortOptions { get; }

    public bool HasFilteredDrives => FilteredDrives.Count > 0;

    public bool ShowEmptyState => !IsRefreshing && !HasFilteredDrives && !HasError;

    [ObservableProperty]
    public partial bool IncludeFixedDrives { get; set; }

    [ObservableProperty]
    public partial bool IncludeRemovableDrives { get; set; }

    [ObservableProperty]
    public partial bool ExcludeNetworkDrives { get; set; }

    [ObservableProperty]
    public partial bool ExcludeOpticalDrives { get; set; }

    [ObservableProperty]
    public partial string ScopeSummary { get; set; }

    [ObservableProperty]
    public partial int SelectedFilterIndex { get; set; }

    [ObservableProperty]
    public partial int SelectedSortIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRefreshDrives))]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    [NotifyCanExecuteChangedFor(nameof(RefreshDrivesCommand))]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string DetectedCountBadge { get; set; }

    [ObservableProperty]
    public partial string LastRefreshedText { get; set; }

    [ObservableProperty]
    public partial string TotalVolumesCountText { get; set; }

    [ObservableProperty]
    public partial string CombinedCapacityText { get; set; }

    [ObservableProperty]
    public partial string CombinedUsedText { get; set; }

    [ObservableProperty]
    public partial string CombinedFreeText { get; set; }

    [ObservableProperty]
    public partial string SelectionSummaryText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; }

    [ObservableProperty]
    public partial bool HasSkippedVolumesNotice { get; set; }

    [ObservableProperty]
    public partial string SkippedVolumesNotice { get; set; }

    [ObservableProperty]
    public partial string EmptyStateTitle { get; set; }

    [ObservableProperty]
    public partial string EmptyStateDescription { get; set; }

    public bool CanRefreshDrives => !IsRefreshing;

    partial void OnIncludeFixedDrivesChanged(bool value) => SyncScopeOptions();

    partial void OnIncludeRemovableDrivesChanged(bool value) => SyncScopeOptions();

    partial void OnExcludeNetworkDrivesChanged(bool value) => SyncScopeOptions();

    partial void OnExcludeOpticalDrivesChanged(bool value) => SyncScopeOptions();

    partial void OnSelectedFilterIndexChanged(int value) => ApplyFilterAndSort();

    partial void OnSelectedSortIndexChanged(int value) => ApplyFilterAndSort();

    [RelayCommand(CanExecute = nameof(CanRefreshDrives))]
    private Task RefreshDrivesAsync(CancellationToken cancellationToken)
    {
        return _driveInventoryStore.RefreshAsync(cancellationToken);
    }

    [RelayCommand]
    private void SelectAllDrives()
    {
        _driveInventoryStore.SelectAll();
    }

    [RelayCommand]
    private void DeselectAllDrives()
    {
        _driveInventoryStore.DeselectAll();
    }

    private void SyncScopeOptions()
    {
        if (_isInitializingScope)
        {
            return;
        }

        var updated = new DriveScopeOptions
        {
            AllMountedLocalVolumes = IncludeFixedDrives && IncludeRemovableDrives,
            IncludeFixedDrives = IncludeFixedDrives,
            IncludeRemovableDrives = IncludeRemovableDrives,
            ExcludeNetworkDrives = ExcludeNetworkDrives,
            ExcludeOpticalDrives = ExcludeOpticalDrives
        };

        _driveScopeStateService.UpdateOptions(updated);
        ScopeSummary = updated.ToSummaryText();
    }

    private void OnInventoryChanged(object? sender, EventArgs e)
    {
        SyncFromStore();
    }

    private void SyncFromStore()
    {
        IsRefreshing = _driveInventoryStore.IsRefreshing;

        StorageOverviewViewModel overviewVm = new(_driveInventoryStore.Overview);
        DetectedCountBadge = overviewVm.VolumeCountBadgeText;
        LastRefreshedText = IsRefreshing
            ? "Refreshing volumes..."
            : StorageOverviewViewModel.FormatLastRefreshed(_driveInventoryStore.LastRefreshedUtc);

        TotalVolumesCountText = _driveInventoryStore.Overview.TotalDrives.ToString();
        CombinedCapacityText = overviewVm.TotalCapacityText;
        CombinedUsedText = overviewVm.TotalUsedText;
        CombinedFreeText = overviewVm.TotalFreeText;

        HasError = !string.IsNullOrWhiteSpace(_driveInventoryStore.LastErrorMessage);
        ErrorMessage = _driveInventoryStore.LastErrorMessage ?? string.Empty;

        int errorSkipCount = _driveInventoryStore.SkippedDrives.Count(s => s.IsError);
        HasSkippedVolumesNotice = errorSkipCount > 0;
        SkippedVolumesNotice = errorSkipCount == 1
            ? "1 inaccessible volume was skipped safely without interrupting discovery."
            : $"{errorSkipCount} inaccessible volumes were skipped safely without interrupting discovery.";

        StorageOverviewSnapshot selectedOverview = _driveInventoryStore.CalculateSelectedOverview();
        SelectionSummaryText = selectedOverview.TotalDrives == 0
            ? $"0 of {_driveInventoryStore.Drives.Count} selected"
            : $"{selectedOverview.TotalDrives} of {_driveInventoryStore.Drives.Count} selected • {ByteSizeFormatter.Format(selectedOverview.TotalCapacityBytes)} total";

        ApplyFilterAndSort();
    }

    private void ApplyFilterAndSort()
    {
        IEnumerable<DriveSnapshot> query = _driveInventoryStore.Drives;

        // Non-destructive view filter: underlying inventory remains intact.
        query = SelectedFilterIndex switch
        {
            1 => query.Where(d => d.DriveKind == DriveKind.Fixed),
            2 => query.Where(d => d.DriveKind == DriveKind.Removable),
            _ => query
        };

        // Non-destructive view sort: never alters underlying DriveSnapshot records.
        query = SelectedSortIndex switch
        {
            1 => query.OrderBy(d => d.DisplayName, StringComparer.OrdinalIgnoreCase),
            2 => query.OrderByDescending(d => d.TotalSizeBytes).ThenBy(d => d.RootPath, StringComparer.OrdinalIgnoreCase),
            3 => query.OrderByDescending(d => d.UsedSpaceBytes).ThenBy(d => d.RootPath, StringComparer.OrdinalIgnoreCase),
            4 => query.OrderByDescending(d => d.AvailableFreeSpaceBytes).ThenBy(d => d.RootPath, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderBy(d => d.RootPath, StringComparer.OrdinalIgnoreCase)
        };

        FilteredDrives.Clear();
        foreach (DriveSnapshot snapshot in query)
        {
            bool isSelected = _driveInventoryStore.IsDriveSelected(snapshot.DriveId);
            FilteredDrives.Add(new DriveItemViewModel(
                snapshot,
                isSelected,
                (id, selected) => _driveInventoryStore.SetDriveSelected(id, selected)));
        }

        if (_driveInventoryStore.Drives.Count > 0 && FilteredDrives.Count == 0)
        {
            EmptyStateTitle = "No drives match the current filter.";
            EmptyStateDescription = "Switch the filter back to 'All Drives' to view all discovered storage volumes.";
        }
        else
        {
            EmptyStateTitle = "No eligible storage volumes found.";
            EmptyStateDescription =
                "ClearDrive evaluates mounted, ready fixed and removable logical volumes matching your scope settings. Connect a drive or adjust scope filters, then refresh.";
        }

        OnPropertyChanged(nameof(HasFilteredDrives));
        OnPropertyChanged(nameof(ShowEmptyState));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _driveInventoryStore.InventoryChanged -= OnInventoryChanged;
    }
}
