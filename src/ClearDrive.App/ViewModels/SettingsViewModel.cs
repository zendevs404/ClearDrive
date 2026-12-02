using System.Collections.ObjectModel;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Options;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _themeService;
    private readonly IDriveScopeStateService _driveScopeStateService;
    private bool _isInitializing;

    public SettingsViewModel(
        IThemeService themeService,
        IDriveScopeStateService driveScopeStateService,
        IPlatformInfoProvider platformInfo)
    {
        _themeService = themeService;
        _driveScopeStateService = driveScopeStateService;

        _isInitializing = true;

        ThemeOptions = new ObservableCollection<string>
        {
            "System default",
            "Light",
            "Dark"
        };

        FileAgeThresholdOptions = new ObservableCollection<string>
        {
            "1 day",
            "3 days",
            "7 days (Recommended)",
            "14 days",
            "30 days"
        };

        SelectedThemeIndex = (int)_themeService.ThemePreference;
        EnableTransparencyEffects = _themeService.IsTransparencyEnabled;
        BackdropSupportSummary = _themeService.IsSystemTransparencySupported
            ? "Supported (Windows Mica / Acrylic active when transparency is enabled)"
            : "Fallback opaque surfaces active on this display configuration";

        DriveScopeOptions scope = _driveScopeStateService.CurrentOptions;
        DefaultScopeSummary = scope.ToSummaryText();
        IncludeRemovableDrives = scope.IncludeRemovableDrives;
        ExcludeNetworkDrives = scope.ExcludeNetworkDrives;
        ExcludeOpticalDrives = scope.ExcludeOpticalDrives;

        SelectedFileAgeThresholdIndex = 2;
        RequireConfirmationBeforeDeletion = true;
        SkipReparsePointsAndLinks = true;
        AutomationPlaceholderSummary =
            "Background execution via ClearDrive.Worker and Windows Task Scheduler will be configurable in Phase 6.";

        ApplicationName = platformInfo.ApplicationName;
        ApplicationVersion = platformInfo.ApplicationVersion;
        CurrentPhaseLabel = platformInfo.CurrentPhaseLabel;
        RuntimeInformationText = $"{platformInfo.RuntimeDescription} ({platformInfo.ProcessArchitecture})";
        OperatingSystemText = platformInfo.OperatingSystemDescription;
        ProjectDetailsText =
            "Clean Architecture + MVVM (.NET 10 LTS, WinUI 3, Windows App SDK 2.7.0) built with least-privilege storage safety as its highest priority.";

        _isInitializing = false;
    }

    public ObservableCollection<string> ThemeOptions { get; }

    public ObservableCollection<string> FileAgeThresholdOptions { get; }

    [ObservableProperty]
    public partial int SelectedThemeIndex { get; set; }

    [ObservableProperty]
    public partial bool EnableTransparencyEffects { get; set; }

    [ObservableProperty]
    public partial string BackdropSupportSummary { get; set; }

    [ObservableProperty]
    public partial string DefaultScopeSummary { get; set; }

    [ObservableProperty]
    public partial bool IncludeRemovableDrives { get; set; }

    [ObservableProperty]
    public partial bool ExcludeNetworkDrives { get; set; }

    [ObservableProperty]
    public partial bool ExcludeOpticalDrives { get; set; }

    [ObservableProperty]
    public partial int SelectedFileAgeThresholdIndex { get; set; }

    [ObservableProperty]
    public partial bool RequireConfirmationBeforeDeletion { get; set; }

    [ObservableProperty]
    public partial bool SkipReparsePointsAndLinks { get; set; }

    [ObservableProperty]
    public partial string AutomationPlaceholderSummary { get; set; }

    [ObservableProperty]
    public partial string ApplicationName { get; set; }

    [ObservableProperty]
    public partial string ApplicationVersion { get; set; }

    [ObservableProperty]
    public partial string CurrentPhaseLabel { get; set; }

    [ObservableProperty]
    public partial string RuntimeInformationText { get; set; }

    [ObservableProperty]
    public partial string OperatingSystemText { get; set; }

    [ObservableProperty]
    public partial string ProjectDetailsText { get; set; }

    partial void OnSelectedThemeIndexChanged(int value)
    {
        if (_isInitializing)
        {
            return;
        }

        AppThemePreference preference = value switch
        {
            1 => AppThemePreference.Light,
            2 => AppThemePreference.Dark,
            _ => AppThemePreference.System
        };

        _themeService.SetThemePreference(preference);
    }

    partial void OnEnableTransparencyEffectsChanged(bool value)
    {
        if (_isInitializing)
        {
            return;
        }

        _themeService.SetTransparencyEnabled(value);
    }

    partial void OnIncludeRemovableDrivesChanged(bool value) => SyncStorageScope();

    partial void OnExcludeNetworkDrivesChanged(bool value) => SyncStorageScope();

    partial void OnExcludeOpticalDrivesChanged(bool value) => SyncStorageScope();

    private void SyncStorageScope()
    {
        if (_isInitializing)
        {
            return;
        }

        DriveScopeOptions updated = _driveScopeStateService.CurrentOptions with
        {
            AllMountedLocalVolumes = IncludeRemovableDrives,
            IncludeRemovableDrives = IncludeRemovableDrives,
            ExcludeNetworkDrives = ExcludeNetworkDrives,
            ExcludeOpticalDrives = ExcludeOpticalDrives
        };

        _driveScopeStateService.UpdateOptions(updated);
        DefaultScopeSummary = updated.ToSummaryText();
    }
}
