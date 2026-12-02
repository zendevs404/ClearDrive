using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using ClearDrive.App.Controls;
using ClearDrive.App.Models;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClearDrive.App.ViewModels;

public sealed partial class CleanupViewModel : ObservableObject, IDisposable
{
    private static readonly int[] AgePresetDays = [1, 3, 7, 14, 30];

    private readonly IDriveScopeStateService _driveScopeStateService;
    private readonly IDriveInventoryStore _driveInventoryStore;
    private readonly IScanSessionStore _scanSessionStore;
    private readonly ICleanupExecutionSessionStore _cleanupExecutionStore;
    private readonly ICleanupCategoryCatalog _categoryCatalog;
    private readonly List<CleanupCandidateItemViewModel> _allCandidateItems = [];
    private bool _isRebuildingFilters;
    private bool _disposed;

    public CleanupViewModel(
        ICleanupCategoryCatalog categoryCatalog,
        IDriveScopeStateService driveScopeStateService,
        IDriveInventoryStore driveInventoryStore,
        IScanSessionStore scanSessionStore,
        ICleanupExecutionSessionStore cleanupExecutionStore)
    {
        _categoryCatalog = categoryCatalog;
        _driveScopeStateService = driveScopeStateService;
        _driveInventoryStore = driveInventoryStore;
        _scanSessionStore = scanSessionStore;
        _cleanupExecutionStore = cleanupExecutionStore;

        CleanupCategory[] phase3Categories =
        [
            CleanupCategory.UserTemporaryFiles,
            CleanupCategory.WindowsTemporaryFiles,
            CleanupCategory.CrashDumps,
            CleanupCategory.ThumbnailCache,
            CleanupCategory.ShaderCache,
            CleanupCategory.ApplicationCache
        ];

        Categories = new ObservableCollection<CleanupCategoryItemViewModel>(
            phase3Categories
                .Select(c => new CleanupCategoryItemViewModel(_categoryCatalog.GetCategory(c))));

        foreach (CleanupCategoryItemViewModel item in Categories)
        {
            item.PropertyChanged += OnCategoryItemPropertyChanged;
        }

        ScanDrives = new ObservableCollection<DriveItemViewModel>();
        DisplayedCandidates = new ObservableCollection<CleanupCandidateItemViewModel>();
        CandidateGroups = new ObservableCollection<CandidateGroupViewModel>();
        PlanItems = new ObservableCollection<CleanupPlanItemViewModel>();
        CleanupFileResults = new ObservableCollection<CleanupFileResultItemViewModel>();

        AgeThresholdOptions = new ObservableCollection<string>
        {
            "1 day",
            "3 days",
            "7 days (Default)",
            "14 days",
            "30 days"
        };

        DriveFilterOptions = new ObservableCollection<string> { "All Drives" };
        CategoryFilterOptions = new ObservableCollection<string> { "All Categories" };
        ExtensionFilterOptions = new ObservableCollection<string> { "All Extensions" };
        SizeFilterOptions = new ObservableCollection<string>
        {
            "Any Size",
            ">= 1 MB",
            ">= 10 MB",
            ">= 100 MB"
        };
        AgeFilterOptions = new ObservableCollection<string>
        {
            "Any Age",
            ">= 7 days",
            ">= 30 days",
            ">= 90 days"
        };
        SortOptions = new ObservableCollection<string>
        {
            "Largest first",
            "Smallest first",
            "Oldest first",
            "Newest first",
            "Name (A–Z)",
            "Name (Z–A)"
        };

        SelectedAgeThresholdIndex = 2; // 7 days default
        SelectedDriveFilterIndex = 0;
        SelectedCategoryFilterIndex = 0;
        SelectedExtensionFilterIndex = 0;
        SelectedSizeFilterIndex = 0;
        SelectedAgeFilterIndex = 0;
        SelectedSortIndex = 0;

        DriveScopeSummary = _driveScopeStateService.CurrentOptions.ToSummaryText();
        SelectedDrivesSummary = "0 drives selected";
        SelectedCategoryCount = Categories.Count(c => c.IsSelected);
        SelectedCategoriesSummary = FormatSelectedCategoriesSummary(SelectedCategoryCount, Categories.Count);
        ActiveAgeThresholdBadge = "7-day threshold";
        PhaseSafetyNotice =
            "Phase 4 safe cleanup is enabled strictly for User Temporary Files and Windows Temporary Files (age >= 7 days) with two-stage file identity revalidation and explicit confirmation. Other categories remain scan-only until Phase 5.";

        // Scan progress defaults
        ProgressCurrentDrive = "—";
        ProgressCurrentCategory = "Preparing targets...";
        ProgressCurrentDirectory = "Validating approved roots...";
        ProgressFilesInspectedText = "0";
        ProgressCandidatesFoundText = "0";
        ProgressCandidateBytesText = "0 B";
        ProgressSkippedText = "0";

        // Scan result defaults
        ResultStatusLabel = "No scan performed yet";
        ResultStatusTone = StatusBadgeTone.Neutral;
        ResultTimestampText = "Click Scan Now to inspect approved temporary locations.";
        ResultFilesInspectedText = "0";
        ResultCandidatesFoundText = "0";
        ResultEstimatedSizeText = "0 B";
        ResultScopeBreakdownText = "—";
        ResultDurationText = "—";
        ResultSkippedSummaryText = string.Empty;
        ResultWarningsText = string.Empty;
        SelectedCandidatesSummaryText = "Selected Candidates: 0  •  Selected Estimated Size: 0 B";
        DisplayedCandidatesCountText = "0 displayed";
        ErrorMessage = string.Empty;

        // Phase 4 Plan preview defaults
        PlanStatusLabel = "No Plan";
        PlanStatusTone = StatusBadgeTone.Neutral;
        PlanHeadlineText = "Click 'Review Cleanup' to revalidate selected candidates.";
        PlanEligibleCountText = "0";
        PlanRejectedCountText = "0";
        PlanEstimatedBytesText = "0 B";
        PlanWarningsText = string.Empty;

        // Phase 4 Execution progress defaults
        CleanupProgressCurrentFile = "Preparing validated deletion...";
        CleanupProgressPercentage = 0d;
        CleanupProgressProcessedText = "0 / 0";
        CleanupProgressDeletedText = "0";
        CleanupProgressPendingText = "0";
        CleanupProgressSkippedText = "0";
        CleanupProgressFailedText = "0";
        CleanupProgressDeletedBytesText = "0 B";

        // Phase 4 Execution result defaults
        CleanupResultStatusLabel = "No cleanup run yet";
        CleanupResultStatusTone = StatusBadgeTone.Neutral;
        CleanupResultTimestampText = string.Empty;
        CleanupResultDurationText = string.Empty;
        CleanupResultProcessedText = "0";
        CleanupResultDeletedText = "0";
        CleanupResultPendingText = "0";
        CleanupResultSkippedText = "0";
        CleanupResultFailedText = "0";
        CleanupResultLogicalDeletedBytesText = "0 B";
        CleanupResultPendingBytesText = "0 B";
        CleanupResultObservedDeltaText = "Not measured";
        CleanupResultWarningsText = string.Empty;

        _driveScopeStateService.ScopeChanged += OnScopeChanged;
        _driveInventoryStore.InventoryChanged += OnInventoryChanged;
        _scanSessionStore.SessionChanged += OnScanSessionChanged;
        _scanSessionStore.ProgressUpdated += OnScanProgressUpdated;
        _cleanupExecutionStore.StateChanged += OnCleanupExecutionStateChanged;
        _cleanupExecutionStore.ProgressUpdated += OnCleanupExecutionProgressUpdated;

        SyncDrivesFromStore();
        SyncSessionFromStore();
        SyncCleanupExecutionFromStore();
    }

    public ICleanupCategoryCatalog CategoryCatalog => _categoryCatalog;

    public ObservableCollection<CleanupCategoryItemViewModel> Categories { get; }

    public ObservableCollection<DriveItemViewModel> ScanDrives { get; }

    public ObservableCollection<CleanupCandidateItemViewModel> DisplayedCandidates { get; }

    public ObservableCollection<CandidateGroupViewModel> CandidateGroups { get; }

    public ObservableCollection<CleanupPlanItemViewModel> PlanItems { get; }

    public ObservableCollection<CleanupFileResultItemViewModel> CleanupFileResults { get; }

    public ObservableCollection<string> AgeThresholdOptions { get; }

    public ObservableCollection<string> DriveFilterOptions { get; }

    public ObservableCollection<string> CategoryFilterOptions { get; }

    public ObservableCollection<string> ExtensionFilterOptions { get; }

    public ObservableCollection<string> SizeFilterOptions { get; }

    public ObservableCollection<string> AgeFilterOptions { get; }

    public ObservableCollection<string> SortOptions { get; }

    public int MinimumFileAgeDays =>
        SelectedAgeThresholdIndex >= 0 && SelectedAgeThresholdIndex < AgePresetDays.Length
            ? AgePresetDays[SelectedAgeThresholdIndex]
            : ScanRequest.DefaultMinimumFileAgeDays;

    public bool CanScanNow =>
        !IsScanning
        && !IsPlanning
        && !IsExecutingCleanup
        && SelectedDriveCount > 0
        && SelectedCategoryCount > 0;

    public bool CanReviewCleanup =>
        !IsScanning
        && !IsPlanning
        && !IsExecutingCleanup
        && HasScanResult
        && SelectedCandidateCount > 0;

    public bool CanCleanNow =>
        !IsScanning
        && !IsPlanning
        && !IsExecutingCleanup
        && HasExecutablePlan;

    public bool ShowNoScanYetPanel => !IsScanning && !HasScanResult;

    public bool ShowZeroCandidatesPanel => HasScanResult && !IsScanning && DisplayedCandidates.Count == 0;

    public bool HasDisplayedCandidates => DisplayedCandidates.Count > 0;

    [ObservableProperty]
    public partial string DriveScopeSummary { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanScanNow))]
    [NotifyCanExecuteChangedFor(nameof(ScanNowCommand))]
    public partial int SelectedDriveCount { get; set; }

    [ObservableProperty]
    public partial string SelectedDrivesSummary { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanScanNow))]
    [NotifyCanExecuteChangedFor(nameof(ScanNowCommand))]
    public partial int SelectedCategoryCount { get; set; }

    [ObservableProperty]
    public partial string SelectedCategoriesSummary { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanReviewCleanup))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCleanupCommand))]
    public partial int SelectedCandidateCount { get; set; }

    [ObservableProperty]
    public partial int SelectedAgeThresholdIndex { get; set; }

    [ObservableProperty]
    public partial string ActiveAgeThresholdBadge { get; set; }

    [ObservableProperty]
    public partial string PhaseSafetyNotice { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanScanNow))]
    [NotifyPropertyChangedFor(nameof(CanReviewCleanup))]
    [NotifyPropertyChangedFor(nameof(CanCleanNow))]
    [NotifyPropertyChangedFor(nameof(ShowNoScanYetPanel))]
    [NotifyPropertyChangedFor(nameof(ShowZeroCandidatesPanel))]
    [NotifyCanExecuteChangedFor(nameof(ScanNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCleanupCommand))]
    public partial bool IsScanning { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanScanNow))]
    [NotifyPropertyChangedFor(nameof(CanReviewCleanup))]
    [NotifyPropertyChangedFor(nameof(CanCleanNow))]
    [NotifyCanExecuteChangedFor(nameof(ScanNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCleanupCommand))]
    public partial bool IsPlanning { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanScanNow))]
    [NotifyPropertyChangedFor(nameof(CanReviewCleanup))]
    [NotifyPropertyChangedFor(nameof(CanCleanNow))]
    [NotifyCanExecuteChangedFor(nameof(ScanNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCleanupCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCleanupCommand))]
    public partial bool IsExecutingCleanup { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanReviewCleanup))]
    [NotifyPropertyChangedFor(nameof(ShowNoScanYetPanel))]
    [NotifyPropertyChangedFor(nameof(ShowZeroCandidatesPanel))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCleanupCommand))]
    public partial bool HasScanResult { get; set; }

    [ObservableProperty]
    public partial bool HasActivePlan { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCleanNow))]
    public partial bool HasExecutablePlan { get; set; }

    [ObservableProperty]
    public partial bool IsStaleScanPlan { get; set; }

    [ObservableProperty]
    public partial bool HasCleanupResult { get; set; }

    [ObservableProperty]
    public partial bool HasError { get; set; }

    [ObservableProperty]
    public partial string ErrorMessage { get; set; }

    // Scan progress properties
    [ObservableProperty]
    public partial string ProgressCurrentDrive { get; set; }
    [ObservableProperty]
    public partial string ProgressCurrentCategory { get; set; }
    [ObservableProperty]
    public partial string ProgressCurrentDirectory { get; set; }
    [ObservableProperty]
    public partial string ProgressFilesInspectedText { get; set; }
    [ObservableProperty]
    public partial string ProgressCandidatesFoundText { get; set; }
    [ObservableProperty]
    public partial string ProgressCandidateBytesText { get; set; }
    [ObservableProperty]
    public partial string ProgressSkippedText { get; set; }

    // Scan result properties
    [ObservableProperty]
    public partial string ResultStatusLabel { get; set; }
    [ObservableProperty]
    public partial StatusBadgeTone ResultStatusTone { get; set; }
    [ObservableProperty]
    public partial string ResultTimestampText { get; set; }
    [ObservableProperty]
    public partial string ResultFilesInspectedText { get; set; }
    [ObservableProperty]
    public partial string ResultCandidatesFoundText { get; set; }
    [ObservableProperty]
    public partial string ResultEstimatedSizeText { get; set; }
    [ObservableProperty]
    public partial string ResultScopeBreakdownText { get; set; }
    [ObservableProperty]
    public partial string ResultDurationText { get; set; }
    [ObservableProperty]
    public partial string ResultSkippedSummaryText { get; set; }
    [ObservableProperty]
    public partial bool HasResultWarnings { get; set; }
    [ObservableProperty]
    public partial string ResultWarningsText { get; set; }
    [ObservableProperty]
    public partial string SelectedCandidatesSummaryText { get; set; }
    [ObservableProperty]
    public partial string DisplayedCandidatesCountText { get; set; }

    // Filter/sort indices
    [ObservableProperty]
    public partial int SelectedDriveFilterIndex { get; set; }
    [ObservableProperty]
    public partial int SelectedCategoryFilterIndex { get; set; }
    [ObservableProperty]
    public partial int SelectedExtensionFilterIndex { get; set; }
    [ObservableProperty]
    public partial int SelectedSizeFilterIndex { get; set; }
    [ObservableProperty]
    public partial int SelectedAgeFilterIndex { get; set; }
    [ObservableProperty]
    public partial int SelectedSortIndex { get; set; }

    // Phase 4 Plan preview properties
    [ObservableProperty]
    public partial string PlanStatusLabel { get; set; }
    [ObservableProperty]
    public partial StatusBadgeTone PlanStatusTone { get; set; }
    [ObservableProperty]
    public partial string PlanHeadlineText { get; set; }
    [ObservableProperty]
    public partial string PlanEligibleCountText { get; set; }
    [ObservableProperty]
    public partial string PlanRejectedCountText { get; set; }
    [ObservableProperty]
    public partial string PlanEstimatedBytesText { get; set; }
    [ObservableProperty]
    public partial bool HasPlanWarnings { get; set; }
    [ObservableProperty]
    public partial string PlanWarningsText { get; set; }

    // Phase 4 Cleanup progress properties
    [ObservableProperty]
    public partial string CleanupProgressCurrentFile { get; set; }
    [ObservableProperty]
    public partial double CleanupProgressPercentage { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressProcessedText { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressDeletedText { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressPendingText { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressSkippedText { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressFailedText { get; set; }
    [ObservableProperty]
    public partial string CleanupProgressDeletedBytesText { get; set; }

    // Phase 4 Cleanup result properties
    [ObservableProperty]
    public partial string CleanupResultStatusLabel { get; set; }
    [ObservableProperty]
    public partial StatusBadgeTone CleanupResultStatusTone { get; set; }
    [ObservableProperty]
    public partial string CleanupResultTimestampText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultDurationText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultProcessedText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultDeletedText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultPendingText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultSkippedText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultFailedText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultLogicalDeletedBytesText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultPendingBytesText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultObservedDeltaText { get; set; }
    [ObservableProperty]
    public partial string CleanupResultWarningsText { get; set; }

    public CleanupPlan? GetExecutablePlan()
    {
        CleanupPlan? plan = _cleanupExecutionStore.CurrentPlan;
        return plan is { CanExecute: true } ? plan : null;
    }

    partial void OnSelectedAgeThresholdIndexChanged(int value)
    {
        ActiveAgeThresholdBadge = MinimumFileAgeDays == 1
            ? "1-day threshold"
            : $"{MinimumFileAgeDays}-day threshold";
        _cleanupExecutionStore.ClearCurrentPlan();
    }

    partial void OnSelectedDriveFilterIndexChanged(int value) => ApplyCandidateFiltersAndSort();
    partial void OnSelectedCategoryFilterIndexChanged(int value) => ApplyCandidateFiltersAndSort();
    partial void OnSelectedExtensionFilterIndexChanged(int value) => ApplyCandidateFiltersAndSort();
    partial void OnSelectedSizeFilterIndexChanged(int value) => ApplyCandidateFiltersAndSort();
    partial void OnSelectedAgeFilterIndexChanged(int value) => ApplyCandidateFiltersAndSort();
    partial void OnSelectedSortIndexChanged(int value) => ApplyCandidateFiltersAndSort();

    [RelayCommand(CanExecute = nameof(CanScanNow))]
    private Task ScanNowAsync(CancellationToken cancellationToken)
    {
        _cleanupExecutionStore.ClearCurrentPlan();

        string[] selectedDrives = _driveInventoryStore.Drives
            .Where(d => _driveInventoryStore.IsDriveSelected(d.DriveId))
            .Select(d => d.DriveId)
            .ToArray();

        CleanupCategory[] selectedCategories = Categories
            .Where(c => c.IsSelected)
            .Select(c => c.Category)
            .ToArray();

        var request = new ScanRequest
        {
            SelectedDriveIds = selectedDrives,
            SelectedCategories = selectedCategories,
            MinimumFileAgeDays = MinimumFileAgeDays,
            MaximumDirectoryDepth = ScanRequest.DefaultMaximumDirectoryDepth,
            MaximumCandidateCount = ScanRequest.DefaultMaximumCandidateCount
        };

        return _scanSessionStore.StartScanAsync(request, cancellationToken);
    }

    private bool CanCancelScan() => IsScanning;

    [RelayCommand(CanExecute = nameof(CanCancelScan))]
    private void CancelScan() => _scanSessionStore.CancelActiveScan();

    [RelayCommand(CanExecute = nameof(CanReviewCleanup))]
    private Task ReviewCleanupAsync(CancellationToken cancellationToken)
    {
        ScanResult? scanResult = _scanSessionStore.LastResult;
        if (scanResult is null)
        {
            return Task.CompletedTask;
        }

        // Enforce Phase 4 safety policy: minimum age floor >= 7 days, UserTemp & WindowsTemp only.
        CleanupPolicy policy = CleanupPolicy.SafeDefault with
        {
            DriveScope = _driveScopeStateService.CurrentOptions,
            MinimumFileAgeDays = Math.Max(CleanupPolicy.MinimumSafetyFloorAgeDays, MinimumFileAgeDays)
        };

        IReadOnlySet<string> selectedIds = _scanSessionStore.SelectedCandidateIds;
        return _cleanupExecutionStore.GeneratePlanAsync(scanResult, selectedIds, policy, cancellationToken);
    }

    [RelayCommand]
    private Task ExecuteConfirmedPlanAsync(CleanupPlan? confirmedPlan, CancellationToken cancellationToken)
    {
        if (confirmedPlan is null || !confirmedPlan.IsConfirmedByUser || !confirmedPlan.CanExecute)
        {
            return Task.CompletedTask;
        }

        return _cleanupExecutionStore.ExecuteConfirmedPlanAsync(confirmedPlan, cancellationToken);
    }

    private bool CanCancelCleanup() => IsExecutingCleanup;

    [RelayCommand(CanExecute = nameof(CanCancelCleanup))]
    private void CancelCleanup() => _cleanupExecutionStore.CancelActiveCleanup();

    [RelayCommand]
    private void SelectAllDrives() => _driveInventoryStore.SelectAll();

    [RelayCommand]
    private void DeselectAllDrives() => _driveInventoryStore.DeselectAll();

    [RelayCommand]
    private void SelectAllCategories()
    {
        foreach (CleanupCategoryItemViewModel item in Categories)
        {
            item.IsSelected = true;
        }
    }

    [RelayCommand]
    private void ClearCategorySelection()
    {
        foreach (CleanupCategoryItemViewModel item in Categories)
        {
            item.IsSelected = false;
        }
    }

    [RelayCommand]
    private void SelectAllDisplayedCandidates()
    {
        _cleanupExecutionStore.ClearCurrentPlan();
        _scanSessionStore.SelectCandidates(DisplayedCandidates.Select(c => c.CandidateId));
    }

    [RelayCommand]
    private void DeselectAllCandidates()
    {
        _cleanupExecutionStore.ClearCurrentPlan();
        _scanSessionStore.DeselectAllCandidates();
    }

    [RelayCommand]
    private void ExpandAllGroups()
    {
        foreach (CandidateGroupViewModel group in CandidateGroups)
        {
            group.IsExpanded = true;
        }
    }

    [RelayCommand]
    private void CollapseAllGroups()
    {
        foreach (CandidateGroupViewModel group in CandidateGroups)
        {
            group.IsExpanded = false;
        }
    }

    private void OnScopeChanged(object? sender, Core.Options.DriveScopeOptions options)
    {
        DriveScopeSummary = options.ToSummaryText();
    }

    private void OnInventoryChanged(object? sender, EventArgs e)
    {
        SyncDrivesFromStore();
    }

    private void OnScanSessionChanged(object? sender, EventArgs e)
    {
        SyncSessionFromStore();
    }

    private void OnScanProgressUpdated(object? sender, ScanProgress progress)
    {
        ProgressCurrentDrive = string.IsNullOrWhiteSpace(progress.CurrentDrive) ? "—" : progress.CurrentDrive;
        ProgressCurrentCategory = progress.CurrentCategoryName;
        ProgressCurrentDirectory = CleanupCandidateItemViewModel.ShortenPath(progress.CurrentDirectory, 72);
        ProgressFilesInspectedText = string.Format(CultureInfo.InvariantCulture, "{0:N0}", progress.FilesInspected);
        ProgressCandidatesFoundText = string.Format(CultureInfo.InvariantCulture, "{0:N0}", progress.CandidatesFound);
        ProgressCandidateBytesText = ByteSizeFormatter.Format(progress.CandidateBytes);
        ProgressSkippedText = string.Format(CultureInfo.InvariantCulture, "{0:N0}", progress.FilesSkipped + progress.DirectoriesSkipped);
    }

    private void OnCleanupExecutionStateChanged(object? sender, EventArgs e)
    {
        SyncCleanupExecutionFromStore();
    }

    private void OnCleanupExecutionProgressUpdated(object? sender, CleanupProgress progress)
    {
        CleanupProgressCurrentFile = $"{progress.CurrentDriveId} • {progress.CurrentFileName}";
        CleanupProgressPercentage = progress.ProgressPercentage;
        CleanupProgressProcessedText = $"{progress.ProcessedCount:N0} / {progress.TotalCount:N0}";
        CleanupProgressDeletedText = $"{progress.DeletedCount:N0}";
        CleanupProgressPendingText = $"{progress.PendingRemovalCount:N0}";
        CleanupProgressSkippedText = $"{progress.SkippedCount:N0}";
        CleanupProgressFailedText = $"{progress.FailedCount:N0}";
        CleanupProgressDeletedBytesText = ByteSizeFormatter.Format(progress.DeletedBytes);
    }

    private void OnCategoryItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CleanupCategoryItemViewModel.IsSelected))
        {
            SelectedCategoryCount = Categories.Count(c => c.IsSelected);
            SelectedCategoriesSummary = FormatSelectedCategoriesSummary(SelectedCategoryCount, Categories.Count);
        }
    }

    private void SyncDrivesFromStore()
    {
        ScanDrives.Clear();
        int selectedCount = 0;
        var selectedLetters = new List<string>();

        foreach (DriveSnapshot drive in _driveInventoryStore.Drives)
        {
            bool selected = _driveInventoryStore.IsDriveSelected(drive.DriveId);
            if (selected)
            {
                selectedCount++;
                selectedLetters.Add(drive.DriveLetter);
            }

            ScanDrives.Add(new DriveItemViewModel(
                drive,
                selected,
                (id, isSel) => _driveInventoryStore.SetDriveSelected(id, isSel)));
        }

        SelectedDriveCount = selectedCount;
        SelectedDrivesSummary = selectedCount == 0
            ? (_driveInventoryStore.Drives.Count == 0 ? "No volumes detected" : "No drives selected")
            : $"{selectedCount} selected ({string.Join(", ", selectedLetters)})";
    }

    private void SyncSessionFromStore()
    {
        bool wasScanning = IsScanning;
        IsScanning = _scanSessionStore.IsScanning;
        UpdateCombinedErrorBanner();

        if (IsScanning && !wasScanning)
        {
            if (_scanSessionStore.CurrentProgress is ScanProgress activeProgress)
            {
                OnScanProgressUpdated(this, activeProgress);
            }
            else
            {
                ProgressCurrentDrive = "Preparing...";
                ProgressCurrentCategory = "Initializing approved targets...";
                ProgressCurrentDirectory = "Validating safe boundaries...";
                ProgressFilesInspectedText = "0";
                ProgressCandidatesFoundText = "0";
                ProgressCandidateBytesText = "0 B";
                ProgressSkippedText = "0";
            }
        }

        ScanResult? result = _scanSessionStore.LastResult;
        HasScanResult = result is not null;

        if (result is null)
        {
            _allCandidateItems.Clear();
            DisplayedCandidates.Clear();
            CandidateGroups.Clear();
            UpdateSelectionSummaryText();
            OnPropertyChanged(nameof(HasDisplayedCandidates));
            OnPropertyChanged(nameof(ShowZeroCandidatesPanel));
            return;
        }

        var resultVm = new ScanResultViewModel(result);
        ResultStatusLabel = resultVm.StatusLabel;
        ResultStatusTone = resultVm.StatusTone;
        ResultTimestampText = resultVm.CompletedTimestampText;
        ResultFilesInspectedText = resultVm.FilesInspectedText;
        ResultCandidatesFoundText = resultVm.CandidatesFoundText;
        ResultEstimatedSizeText = resultVm.EstimatedCandidateSizeText;
        ResultScopeBreakdownText = $"{resultVm.ScannedDrivesText}  •  {resultVm.ScannedCategoriesText}";
        ResultDurationText = resultVm.DurationText;
        ResultSkippedSummaryText = resultVm.SkippedSummaryText;
        HasResultWarnings = resultVm.HasWarnings;
        ResultWarningsText = resultVm.WarningsSummaryText;

        UpdateCategoryCardsFromResult(result);
        RebuildCandidateItemsFromResult(result);
        UpdateSelectionSummaryText();
    }

    private void SyncCleanupExecutionFromStore()
    {
        IsPlanning = _cleanupExecutionStore.IsPlanning;
        IsExecutingCleanup = _cleanupExecutionStore.IsExecuting;
        UpdateCombinedErrorBanner();

        CleanupPlan? plan = _cleanupExecutionStore.CurrentPlan;
        HasActivePlan = plan is not null;
        HasExecutablePlan = plan is { CanExecute: true };
        IsStaleScanPlan = plan?.Status == CleanupPlanStatus.StaleScan;

        PlanItems.Clear();
        if (plan is not null)
        {
            PlanStatusLabel = plan.Status switch
            {
                CleanupPlanStatus.Ready => "Plan Validated",
                CleanupPlanStatus.ReadyWithWarnings => "Ready with Warnings",
                CleanupPlanStatus.StaleScan => "Scan Expired — Rescan Required",
                CleanupPlanStatus.NoEligibleItems => "No Eligible Files",
                CleanupPlanStatus.EmptySelection => "Empty Selection",
                _ => "Invalid Scan"
            };
            PlanStatusTone = plan.Status switch
            {
                CleanupPlanStatus.Ready => StatusBadgeTone.Success,
                CleanupPlanStatus.ReadyWithWarnings => StatusBadgeTone.Warning,
                CleanupPlanStatus.StaleScan => StatusBadgeTone.Warning,
                _ => StatusBadgeTone.Neutral
            };
            PlanEligibleCountText = string.Format(CultureInfo.InvariantCulture, "{0:N0}", plan.EligibleCandidateCount);
            PlanRejectedCountText = string.Format(CultureInfo.InvariantCulture, "{0:N0}", plan.RejectedCandidateCount);
            PlanEstimatedBytesText = ByteSizeFormatter.Format(plan.EstimatedCleanupBytes);
            PlanHeadlineText = plan.CanExecute
                ? $"{plan.EligibleCandidateCount:N0} eligible {(plan.EligibleCandidateCount == 1 ? "file" : "files")} validated for permanent removal ({ByteSizeFormatter.Format(plan.EstimatedCleanupBytes)} logical size)."
                : "No selected files passed Phase 4 cleanup eligibility checks.";
            HasPlanWarnings = plan.Warnings.Count > 0;
            PlanWarningsText = string.Join("  •  ", plan.Warnings.Take(3));

            foreach (CleanupPlanItem item in plan.PlanItems)
            {
                string catTitle = _categoryCatalog.GetCategory(item.Category).Title;
                PlanItems.Add(new CleanupPlanItemViewModel(item, catTitle));
            }
        }
        else
        {
            HasPlanWarnings = false;
            PlanWarningsText = string.Empty;
        }

        CleanupResult? cleanupResult = _cleanupExecutionStore.LastResult;
        HasCleanupResult = cleanupResult is not null;
        CleanupFileResults.Clear();

        if (cleanupResult is not null)
        {
            var vm = new CleanupResultViewModel(cleanupResult);
            CleanupResultStatusLabel = vm.StatusLabel;
            CleanupResultStatusTone = vm.StatusTone;
            CleanupResultTimestampText = vm.CompletedTimestampText;
            CleanupResultDurationText = vm.DurationText;
            CleanupResultProcessedText = vm.FilesProcessedText;
            CleanupResultDeletedText = vm.DeletedCountText;
            CleanupResultPendingText = vm.PendingRemovalCountText;
            CleanupResultSkippedText = vm.SkippedCountText;
            CleanupResultFailedText = vm.FailedCountText;
            CleanupResultLogicalDeletedBytesText = vm.LogicalDeletedBytesText;
            CleanupResultPendingBytesText = vm.PendingRemovalBytesText;
            CleanupResultObservedDeltaText = vm.ObservedFreeSpaceChangeText;
            CleanupResultWarningsText = vm.WarningsText;

            foreach (CleanupFileResult fileOutcome in cleanupResult.Items)
            {
                string catTitle = _categoryCatalog.GetCategory(fileOutcome.Category).Title;
                CleanupFileResults.Add(new CleanupFileResultItemViewModel(fileOutcome, catTitle));
            }
        }
    }

    private void UpdateCombinedErrorBanner()
    {
        string? err = _cleanupExecutionStore.LastErrorMessage ?? _scanSessionStore.LastErrorMessage;
        HasError = !string.IsNullOrWhiteSpace(err);
        ErrorMessage = err ?? string.Empty;
    }

    private void UpdateCategoryCardsFromResult(ScanResult result)
    {
        Dictionary<CleanupCategory, ScanCategorySummary> byCategory =
            result.CategorySummaries.ToDictionary(s => s.Category);

        foreach (CleanupCategoryItemViewModel card in Categories)
        {
            bool execEnabled = CleanupPolicy.SafeDefault.IsCategoryExecutionEnabled(card.Category);
            if (byCategory.TryGetValue(card.Category, out ScanCategorySummary? summary))
            {
                if (summary.TargetsScanned > 0)
                {
                    card.EstimatedSizeText =
                        $"{summary.CandidateFiles:N0} {(summary.CandidateFiles == 1 ? "candidate" : "candidates")} • {ByteSizeFormatter.Format(summary.EstimatedCandidateBytes)}";
                    card.StatusText = !execEnabled
                        ? "Scan-Only (Phase 5)"
                        : summary.CandidateFiles > 0 ? "Cleanup Enabled" : "No Old Files";
                    card.StatusTone = !execEnabled
                        ? StatusBadgeTone.Neutral
                        : summary.CandidateFiles > 0 ? StatusBadgeTone.Accent : StatusBadgeTone.Success;
                }
                else
                {
                    card.EstimatedSizeText = summary.EffectiveStatus == CleanupTargetStatus.NotOnSelectedDrive
                        ? "Not on selected drives"
                        : "Unavailable on host";
                    card.StatusText = "Unavailable";
                    card.StatusTone = StatusBadgeTone.Neutral;
                }
            }
        }
    }

    private void RebuildCandidateItemsFromResult(ScanResult result)
    {
        _allCandidateItems.Clear();

        foreach (CleanupCandidate candidate in result.Candidates)
        {
            string categoryName = _categoryCatalog.GetCategory(candidate.Category).Title;
            bool selected = _scanSessionStore.IsCandidateSelected(candidate.CandidateId);

            _allCandidateItems.Add(new CleanupCandidateItemViewModel(
                candidate,
                categoryName,
                selected,
                (id, isSel) =>
                {
                    _cleanupExecutionStore.ClearCurrentPlan();
                    _scanSessionStore.SetCandidateSelected(id, isSel);
                }));
        }

        _isRebuildingFilters = true;
        PopulateDynamicFilterOptions(_allCandidateItems);
        _isRebuildingFilters = false;

        ApplyCandidateFiltersAndSort();
    }

    private void PopulateDynamicFilterOptions(IReadOnlyList<CleanupCandidateItemViewModel> items)
    {
        string currentDrive = GetSelectedOption(DriveFilterOptions, SelectedDriveFilterIndex);
        string currentCategory = GetSelectedOption(CategoryFilterOptions, SelectedCategoryFilterIndex);
        string currentExt = GetSelectedOption(ExtensionFilterOptions, SelectedExtensionFilterIndex);

        DriveFilterOptions.Clear();
        DriveFilterOptions.Add("All Drives");
        foreach (string drive in items.Select(i => i.DriveId).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            DriveFilterOptions.Add(drive);
        }

        CategoryFilterOptions.Clear();
        CategoryFilterOptions.Add("All Categories");
        foreach (string cat in items.Select(i => i.CategoryDisplayName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c, StringComparer.OrdinalIgnoreCase))
        {
            CategoryFilterOptions.Add(cat);
        }

        ExtensionFilterOptions.Clear();
        ExtensionFilterOptions.Add("All Extensions");
        foreach (string ext in items.Select(i => i.FileExtensionLabel).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(e => e, StringComparer.OrdinalIgnoreCase))
        {
            ExtensionFilterOptions.Add(ext);
        }

        SelectedDriveFilterIndex = Math.Max(0, DriveFilterOptions.IndexOf(currentDrive));
        SelectedCategoryFilterIndex = Math.Max(0, CategoryFilterOptions.IndexOf(currentCategory));
        SelectedExtensionFilterIndex = Math.Max(0, ExtensionFilterOptions.IndexOf(currentExt));
    }

    private void ApplyCandidateFiltersAndSort()
    {
        if (_isRebuildingFilters)
        {
            return;
        }

        IEnumerable<CleanupCandidateItemViewModel> query = _allCandidateItems;

        if (SelectedDriveFilterIndex > 0 && SelectedDriveFilterIndex < DriveFilterOptions.Count)
        {
            string driveFilter = DriveFilterOptions[SelectedDriveFilterIndex];
            query = query.Where(c => c.DriveId.Equals(driveFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedCategoryFilterIndex > 0 && SelectedCategoryFilterIndex < CategoryFilterOptions.Count)
        {
            string categoryFilter = CategoryFilterOptions[SelectedCategoryFilterIndex];
            query = query.Where(c => c.CategoryDisplayName.Equals(categoryFilter, StringComparison.OrdinalIgnoreCase));
        }

        if (SelectedExtensionFilterIndex > 0 && SelectedExtensionFilterIndex < ExtensionFilterOptions.Count)
        {
            string extFilter = ExtensionFilterOptions[SelectedExtensionFilterIndex];
            query = query.Where(c => c.FileExtensionLabel.Equals(extFilter, StringComparison.OrdinalIgnoreCase));
        }

        query = SelectedSizeFilterIndex switch
        {
            1 => query.Where(c => c.SizeBytes >= 1_048_576L),
            2 => query.Where(c => c.SizeBytes >= 10_485_760L),
            3 => query.Where(c => c.SizeBytes >= 104_857_600L),
            _ => query
        };

        query = SelectedAgeFilterIndex switch
        {
            1 => query.Where(c => c.AgeDays >= 7d),
            2 => query.Where(c => c.AgeDays >= 30d),
            3 => query.Where(c => c.AgeDays >= 90d),
            _ => query
        };

        query = SelectedSortIndex switch
        {
            1 => query.OrderBy(c => c.SizeBytes).ThenBy(c => c.FileName, StringComparer.OrdinalIgnoreCase),
            2 => query.OrderBy(c => c.LastModifiedUtc).ThenByDescending(c => c.SizeBytes),
            3 => query.OrderByDescending(c => c.LastModifiedUtc).ThenByDescending(c => c.SizeBytes),
            4 => query.OrderBy(c => c.FileName, StringComparer.OrdinalIgnoreCase),
            5 => query.OrderByDescending(c => c.FileName, StringComparer.OrdinalIgnoreCase),
            _ => query.OrderByDescending(c => c.SizeBytes).ThenBy(c => c.FileName, StringComparer.OrdinalIgnoreCase)
        };

        List<CleanupCandidateItemViewModel> filtered = query.ToList();

        DisplayedCandidates.Clear();
        foreach (CleanupCandidateItemViewModel item in filtered)
        {
            item.UpdateSelectionFromStore(_scanSessionStore.IsCandidateSelected(item.CandidateId));
            DisplayedCandidates.Add(item);
        }

        CandidateGroups.Clear();
        var grouped = filtered
            .GroupBy(i => (i.DriveId, i.Category, i.CategoryDisplayName))
            .OrderBy(g => g.Key.DriveId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Key.CategoryDisplayName, StringComparer.OrdinalIgnoreCase);

        foreach (var group in grouped)
        {
            CandidateGroups.Add(new CandidateGroupViewModel(
                group.Key.DriveId,
                group.Key.Category,
                group.Key.CategoryDisplayName,
                group));
        }

        DisplayedCandidatesCountText = $"{DisplayedCandidates.Count:N0} of {_allCandidateItems.Count:N0} candidates shown";
        OnPropertyChanged(nameof(HasDisplayedCandidates));
        OnPropertyChanged(nameof(ShowZeroCandidatesPanel));
    }

    private void UpdateSelectionSummaryText()
    {
        (int count, long bytes) = _scanSessionStore.CalculateSelectionSummary();
        SelectedCandidateCount = count;
        SelectedCandidatesSummaryText =
            $"Selected Candidates: {count:N0}  •  Selected Estimated Size: {ByteSizeFormatter.Format(bytes)}";
    }

    private static string GetSelectedOption(ObservableCollection<string> list, int index) =>
        index >= 0 && index < list.Count ? list[index] : string.Empty;

    private static string FormatSelectedCategoriesSummary(int selected, int total) =>
        $"{selected} of {total} categories selected";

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
        _scanSessionStore.ProgressUpdated -= OnScanProgressUpdated;
        _cleanupExecutionStore.StateChanged -= OnCleanupExecutionStateChanged;
        _cleanupExecutionStore.ProgressUpdated -= OnCleanupExecutionProgressUpdated;
    }
}
