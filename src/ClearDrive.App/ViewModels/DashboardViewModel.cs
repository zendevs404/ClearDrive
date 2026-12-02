using System.Collections.ObjectModel;
using ClearDrive.App.Controls;
using ClearDrive.App.Models;
using ClearDrive.App.Navigation;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearDrive.App.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject, IDisposable
{
    private readonly INavigationService _navigationService;
    private readonly IDriveScopeStateService _driveScopeStateService;
    private readonly IDriveInventoryStore _driveInventoryStore;
    private readonly IScanSessionStore _scanSessionStore;
    private readonly ICleanupExecutionSessionStore _cleanupExecutionStore;
    private bool _disposed;

    public DashboardViewModel(
        ICleanupCategoryCatalog categoryCatalog,
        INavigationService navigationService,
        IDriveScopeStateService driveScopeStateService,
        IDriveInventoryStore driveInventoryStore,
        IScanSessionStore scanSessionStore,
        ICleanupExecutionSessionStore cleanupExecutionStore)
    {
        _navigationService = navigationService;
        _driveScopeStateService = driveScopeStateService;
        _driveInventoryStore = driveInventoryStore;
        _scanSessionStore = scanSessionStore;
        _cleanupExecutionStore = cleanupExecutionStore;

        DetectedDrives = new ObservableCollection<DriveItemViewModel>();
        FeaturedCategories = new ObservableCollection<CleanupCategoryItemViewModel>(
            categoryCatalog.GetDashboardCategories()
                .Select(descriptor => new CleanupCategoryItemViewModel(descriptor)));

        CurrentDriveScope = _driveScopeStateService.CurrentOptions.ToSummaryText();
        LastScanStatus = "Discovering storage volumes...";
        OverviewScopeDescription = "Combined storage across detected volumes";
        OverviewStatusLabel = "Discovering...";
        OverviewStatusTone = StatusBadgeTone.Accent;
        HasScanData = false;
        IsRefreshing = false;
        TotalStorageText = "—";
        UsedStorageText = "—";
        FreeStorageText = "—";
        AvailableStorageText = "—";
        UtilizationPercentage = 0d;
        OverviewHealthState = StorageHealthState.Normal;
        EmptyStateMessage = "No eligible storage volumes found.";
        ErrorMessage = string.Empty;
        HasError = false;
        SkippedVolumesNotice = string.Empty;
        HasSkippedVolumesNotice = false;
        SelectedDrivesSummary = "0 volumes selected";

        // Phase 3 Dashboard scan summary defaults
        HasCompletedCleanupScan = false;
        CleanupScanStatusLabel = "No Scan Yet";
        CleanupScanStatusTone = StatusBadgeTone.Neutral;
        CleanupScanTimestampText = "No scan performed yet.";
        CleanupScanCandidateCountText = "0";
        CleanupScanEstimatedBytesText = "—";
        CleanupScanScopeText = "Select drives & categories on Cleanup to start a read-only scan.";

        ActionNotice = "Phase 4 Safe Cleanup Engine active — confirmed deletion enabled strictly for User Temp & Windows Temp (>= 7 days) with file identity revalidation.";

        // Phase 4 Dashboard latest cleanup defaults (distinct from scan candidates)
        LastCleanupStatusLabel = "No Cleanup Yet";
        LastCleanupStatusTone = StatusBadgeTone.Neutral;
        LastCleanupTimestampText = "No cleanup executed yet.";
        LastCleanupDeletedFilesText = "0 files";
        LastCleanupLogicalDeletedText = "—";
        LastCleanupPendingText = "0 B";
        LastCleanupObservedDeltaText = "—";

        _driveScopeStateService.ScopeChanged += OnScopeChanged;
        _driveInventoryStore.InventoryChanged += OnInventoryChanged;
        _scanSessionStore.SessionChanged += OnScanSessionChanged;
        _cleanupExecutionStore.StateChanged += OnCleanupExecutionChanged;

        SyncFromStore();
        SyncCleanupScanFromStore();
        SyncCleanupExecutionFromStore();
    }

    public ObservableCollection<DriveItemViewModel> DetectedDrives { get; }

    public ObservableCollection<CleanupCategoryItemViewModel> FeaturedCategories { get; }

    public bool ShowEmptyState => !IsRefreshing && !HasScanData && !HasError && _driveInventoryStore.HasCompletedInitialDiscovery;

    [ObservableProperty]
    public partial string CurrentDriveScope { get; set; }

    [ObservableProperty]
    public partial string LastScanStatus { get; set; }

    [ObservableProperty]
    public partial string OverviewScopeDescription { get; set; }

    [ObservableProperty]
    public partial string OverviewStatusLabel { get; set; }

    [ObservableProperty]
    public partial StatusBadgeTone OverviewStatusTone { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    public partial bool HasScanData { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyState))]
    [NotifyPropertyChangedFor(nameof(CanRefreshDrives))]
    [NotifyCanExecuteChangedFor(nameof(RefreshDrivesCommand))]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial string TotalStorageText { get; set; }

    [ObservableProperty]
    public partial string UsedStorageText { get; set; }

    [ObservableProperty]
    public partial string FreeStorageText { get; set; }

    [ObservableProperty]
    public partial string AvailableStorageText { get; set; }

    [ObservableProperty]
    public partial double UtilizationPercentage { get; set; }

    [ObservableProperty]
    public partial StorageHealthState OverviewHealthState { get; set; }

    [ObservableProperty]
    public partial string EmptyStateMessage { get; set; }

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
    public partial string SelectedDrivesSummary { get; set; }

    [ObservableProperty]
    public partial bool HasCompletedCleanupScan { get; set; }

    [ObservableProperty]
    public partial string CleanupScanStatusLabel { get; set; }

    [ObservableProperty]
    public partial StatusBadgeTone CleanupScanStatusTone { get; set; }

    [ObservableProperty]
    public partial string CleanupScanTimestampText { get; set; }

    [ObservableProperty]
    public partial string CleanupScanCandidateCountText { get; set; }

    [ObservableProperty]
    public partial string CleanupScanEstimatedBytesText { get; set; }

    [ObservableProperty]
    public partial string CleanupScanScopeText { get; set; }

    [ObservableProperty]
    public partial string LastCleanupStatusLabel { get; set; }

    [ObservableProperty]
    public partial StatusBadgeTone LastCleanupStatusTone { get; set; }

    [ObservableProperty]
    public partial string LastCleanupTimestampText { get; set; }

    [ObservableProperty]
    public partial string LastCleanupDeletedFilesText { get; set; }

    [ObservableProperty]
    public partial string LastCleanupLogicalDeletedText { get; set; }

    [ObservableProperty]
    public partial string LastCleanupPendingText { get; set; }

    [ObservableProperty]
    public partial string LastCleanupObservedDeltaText { get; set; }

    [ObservableProperty]
    public partial string ActionNotice { get; set; }

    public bool CanRefreshDrives => !IsRefreshing;

    [RelayCommand(CanExecute = nameof(CanRefreshDrives))]
    private Task RefreshDrivesAsync(CancellationToken cancellationToken)
    {
        return _driveInventoryStore.RefreshAsync(cancellationToken);
    }

    [RelayCommand]
    private void OpenDrivesPage()
    {
        _navigationService.NavigateTo(NavigationDestination.Drives);
    }

    [RelayCommand]
    private void OpenCleanupPage()
    {
        _navigationService.NavigateTo(NavigationDestination.Cleanup);
    }

    private void OnScopeChanged(object? sender, Core.Options.DriveScopeOptions options)
    {
        CurrentDriveScope = options.ToSummaryText();
    }

    private void OnInventoryChanged(object? sender, EventArgs e)
    {
        SyncFromStore();
    }

    private void OnScanSessionChanged(object? sender, EventArgs e)
    {
        SyncCleanupScanFromStore();
    }

    private void OnCleanupExecutionChanged(object? sender, EventArgs e)
    {
        SyncCleanupExecutionFromStore();
    }

    private void SyncCleanupExecutionFromStore()
    {
        if (_cleanupExecutionStore.IsExecuting)
        {
            LastCleanupStatusLabel = "Cleaning...";
            LastCleanupStatusTone = StatusBadgeTone.Accent;
            LastCleanupTimestampText = "Controlled temporary file cleanup in progress...";
            return;
        }

        CleanupResult? result = _cleanupExecutionStore.LastResult;
        if (result is null)
        {
            LastCleanupStatusLabel = "No Cleanup Yet";
            LastCleanupStatusTone = StatusBadgeTone.Neutral;
            LastCleanupTimestampText = "No cleanup executed yet.";
            LastCleanupDeletedFilesText = "0 files";
            LastCleanupLogicalDeletedText = "—";
            LastCleanupPendingText = "0 B";
            LastCleanupObservedDeltaText = "—";
            return;
        }

        var vm = new CleanupResultViewModel(result);
        LastCleanupStatusLabel = vm.StatusLabel;
        LastCleanupStatusTone = vm.StatusTone;
        LastCleanupTimestampText = vm.CompletedTimestampText;
        LastCleanupDeletedFilesText = $"{vm.DeletedCountText} deleted";
        LastCleanupLogicalDeletedText = vm.LogicalDeletedBytesText;
        LastCleanupPendingText = vm.PendingRemovalBytesText;
        LastCleanupObservedDeltaText = vm.ObservedFreeSpaceChangeText;
    }

    private void SyncFromStore()
    {
        IsRefreshing = _driveInventoryStore.IsRefreshing;

        StorageOverviewViewModel overviewVm = new(_driveInventoryStore.Overview);
        HasScanData = overviewVm.HasDrives;
        OverviewScopeDescription = overviewVm.CombinedScopeCaption;
        TotalStorageText = overviewVm.TotalCapacityText;
        UsedStorageText = overviewVm.TotalUsedText;
        FreeStorageText = overviewVm.TotalFreeText;
        AvailableStorageText = overviewVm.AvailableToUserText;
        UtilizationPercentage = overviewVm.UsedPercentage;
        OverviewHealthState = overviewVm.HealthState;

        if (IsRefreshing)
        {
            OverviewStatusLabel = "Refreshing...";
            OverviewStatusTone = StatusBadgeTone.Accent;
            LastScanStatus = "Scanning logical storage volumes...";
        }
        else if (!string.IsNullOrWhiteSpace(_driveInventoryStore.LastErrorMessage))
        {
            OverviewStatusLabel = "Refresh Error";
            OverviewStatusTone = StatusBadgeTone.Error;
            LastScanStatus = "Last refresh encountered an error";
        }
        else
        {
            OverviewStatusLabel = overviewVm.HealthStatusLabel;
            OverviewStatusTone = overviewVm.HealthTone;
            LastScanStatus = StorageOverviewViewModel.FormatLastRefreshed(_driveInventoryStore.LastRefreshedUtc);
        }

        HasError = !string.IsNullOrWhiteSpace(_driveInventoryStore.LastErrorMessage);
        ErrorMessage = _driveInventoryStore.LastErrorMessage ?? string.Empty;

        int errorSkipCount = _driveInventoryStore.SkippedDrives.Count(s => s.IsError);
        HasSkippedVolumesNotice = errorSkipCount > 0;
        SkippedVolumesNotice = errorSkipCount == 1
            ? "1 inaccessible or unready volume was safely skipped during discovery."
            : $"{errorSkipCount} inaccessible or unready volumes were safely skipped during discovery.";

        SyncDriveItems();

        StorageOverviewSnapshot selectedOverview = _driveInventoryStore.CalculateSelectedOverview();
        SelectedDrivesSummary = selectedOverview.TotalDrives == 0
            ? "No drives selected"
            : $"{selectedOverview.TotalDrives} of {_driveInventoryStore.Drives.Count} selected • {ByteSizeFormatter.Format(selectedOverview.TotalCapacityBytes)}";

        OnPropertyChanged(nameof(ShowEmptyState));
    }

    private void SyncCleanupScanFromStore()
    {
        ScanResult? result = _scanSessionStore.LastResult;
        if (_scanSessionStore.IsScanning)
        {
            CleanupScanStatusLabel = "Scanning...";
            CleanupScanStatusTone = StatusBadgeTone.Accent;
            CleanupScanTimestampText = "Read-only temporary file scan in progress...";
            return;
        }

        if (result is null)
        {
            HasCompletedCleanupScan = false;
            CleanupScanStatusLabel = "No Scan Yet";
            CleanupScanStatusTone = StatusBadgeTone.Neutral;
            CleanupScanTimestampText = "No scan performed yet.";
            CleanupScanCandidateCountText = "0";
            CleanupScanEstimatedBytesText = "—";
            CleanupScanScopeText = "Run a manual scan from Cleanup to inspect potential temporary-file candidates.";
            return;
        }

        var vm = new ScanResultViewModel(result);
        HasCompletedCleanupScan = true;
        CleanupScanStatusLabel = vm.StatusLabel;
        CleanupScanStatusTone = vm.StatusTone;
        CleanupScanTimestampText = vm.CompletedTimestampText;
        CleanupScanCandidateCountText = $"{vm.CandidatesFoundText} candidates";
        CleanupScanEstimatedBytesText = vm.EstimatedCandidateSizeText;
        CleanupScanScopeText = $"{vm.ScannedDrivesText} • {vm.ScannedCategoriesText} • {result.MinimumFileAgeDays}-day threshold";

        Dictionary<CleanupCategory, ScanCategorySummary> byCategory =
            result.CategorySummaries.ToDictionary(c => c.Category);

        foreach (CleanupCategoryItemViewModel card in FeaturedCategories)
        {
            if (byCategory.TryGetValue(card.Category, out ScanCategorySummary? summary) && summary.TargetsScanned > 0)
            {
                card.EstimatedSizeText = $"{summary.CandidateFiles:N0} files • {ByteSizeFormatter.Format(summary.EstimatedCandidateBytes)}";
                card.StatusText = summary.CandidateFiles > 0 ? "Requires Review" : "Clean";
                card.StatusTone = summary.CandidateFiles > 0 ? StatusBadgeTone.Accent : StatusBadgeTone.Success;
            }
        }
    }

    private void SyncDriveItems()
    {
        IReadOnlyList<DriveSnapshot> latest = _driveInventoryStore.Drives;
        DetectedDrives.Clear();

        foreach (DriveSnapshot drive in latest)
        {
            bool isSelected = _driveInventoryStore.IsDriveSelected(drive.DriveId);
            DetectedDrives.Add(new DriveItemViewModel(
                drive,
                isSelected,
                (id, selected) => _driveInventoryStore.SetDriveSelected(id, selected)));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _driveScopeStateService.ScopeChanged -= OnScopeChanged;
        _driveInventoryStore.InventoryChanged -= OnInventoryChanged;
        _scanSessionStore.SessionChanged -= OnScanSessionChanged;
        _cleanupExecutionStore.StateChanged -= OnCleanupExecutionChanged;
    }
}
