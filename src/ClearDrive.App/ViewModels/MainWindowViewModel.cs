using ClearDrive.App.Navigation;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;

namespace ClearDrive.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly IDriveScopeStateService _driveScopeStateService;

    public MainWindowViewModel(
        INavigationService navigationService,
        IThemeService themeService,
        IDriveScopeStateService driveScopeStateService)
    {
        _navigationService = navigationService;
        _themeService = themeService;
        _driveScopeStateService = driveScopeStateService;

        CurrentDestination = NavigationDestination.Dashboard;
        ActiveDriveScopeSummary = _driveScopeStateService.CurrentOptions.ToSummaryText();
        ThemeToggleGlyph = "\uE706";
        ThemeToggleTooltip = "Switch theme";
        UseOpaqueFallback = !_themeService.IsTransparencyEnabled;

        _navigationService.Navigated += OnNavigated;
        _themeService.AppearanceChanged += OnAppearanceChanged;
        _driveScopeStateService.ScopeChanged += (_, options) =>
            ActiveDriveScopeSummary = options.ToSummaryText();

        SyncThemeIndicators();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDashboardSelected))]
    [NotifyPropertyChangedFor(nameof(IsDrivesSelected))]
    [NotifyPropertyChangedFor(nameof(IsCleanupSelected))]
    [NotifyPropertyChangedFor(nameof(IsScheduleSelected))]
    [NotifyPropertyChangedFor(nameof(IsActivitySelected))]
    [NotifyPropertyChangedFor(nameof(IsSettingsSelected))]
    public partial NavigationDestination CurrentDestination { get; set; }

    [ObservableProperty]
    public partial string ActiveDriveScopeSummary { get; set; }

    [ObservableProperty]
    public partial string ThemeToggleGlyph { get; set; }

    [ObservableProperty]
    public partial string ThemeToggleTooltip { get; set; }

    [ObservableProperty]
    public partial bool UseOpaqueFallback { get; set; }

    public bool IsDashboardSelected => CurrentDestination == NavigationDestination.Dashboard;

    public bool IsDrivesSelected => CurrentDestination == NavigationDestination.Drives;

    public bool IsCleanupSelected => CurrentDestination == NavigationDestination.Cleanup;

    public bool IsScheduleSelected => CurrentDestination == NavigationDestination.Schedule;

    public bool IsActivitySelected => CurrentDestination == NavigationDestination.Activity;

    public bool IsSettingsSelected => CurrentDestination == NavigationDestination.Settings;

    [RelayCommand]
    private void Navigate(NavigationDestination destination)
    {
        _navigationService.NavigateTo(destination);
    }

    [RelayCommand]
    private void ToggleLightDarkTheme()
    {
        AppThemePreference next = _themeService.EffectiveElementTheme == ElementTheme.Dark
            ? AppThemePreference.Light
            : AppThemePreference.Dark;

        _themeService.SetThemePreference(next);
    }

    private void OnNavigated(object? sender, NavigationDestination destination)
    {
        CurrentDestination = destination;
    }

    private void OnAppearanceChanged(object? sender, EventArgs e)
    {
        UseOpaqueFallback = !_themeService.IsTransparencyEnabled;
        SyncThemeIndicators();
    }

    private void SyncThemeIndicators()
    {
        bool isDark = _themeService.EffectiveElementTheme == ElementTheme.Dark;
        ThemeToggleGlyph = isDark ? "\uE706" : "\uE708";
        ThemeToggleTooltip = isDark ? "Switch to Light Theme" : "Switch to Dark Theme";
    }
}
