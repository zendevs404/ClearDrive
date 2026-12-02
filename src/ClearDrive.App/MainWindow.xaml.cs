using System.Diagnostics;
using ClearDrive.App.Navigation;
using ClearDrive.App.Services;
using ClearDrive.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace ClearDrive.App;

public sealed partial class MainWindow : Window
{
    private readonly INavigationService _navigationService;
    private readonly IThemeService _themeService;
    private readonly IDriveInventoryStore _driveInventoryStore;
    private readonly IScanSessionStore _scanSessionStore;
    private readonly ICleanupExecutionSessionStore _cleanupExecutionStore;

    public MainWindow()
    {
        ViewModel = App.Services.GetRequiredService<MainWindowViewModel>();
        _navigationService = App.Services.GetRequiredService<INavigationService>();
        _themeService = App.Services.GetRequiredService<IThemeService>();
        _driveInventoryStore = App.Services.GetRequiredService<IDriveInventoryStore>();
        _scanSessionStore = App.Services.GetRequiredService<IScanSessionStore>();
        _cleanupExecutionStore = App.Services.GetRequiredService<ICleanupExecutionSessionStore>();

        InitializeComponent();

        ConfigureWindowChrome();

        _themeService.AttachWindow(this, RootShellGrid);
        _themeService.AppearanceChanged += (_, _) => UpdateTransparencyVisualState();
        UpdateTransparencyVisualState();

        // Bind WinUI DispatcherQueue so background drive discovery, scans, and cleanup update UI safely.
        _driveInventoryStore.AttachDispatcher(DispatcherQueue);
        _scanSessionStore.AttachDispatcher(DispatcherQueue);
        _cleanupExecutionStore.AttachDispatcher(DispatcherQueue);

        _navigationService.AttachFrame(ContentFrame);
        _navigationService.NavigateTo(NavigationDestination.Dashboard);

        // Attach ThemeShadow receiver and start non-blocking drive discovery once the visual tree is loaded.
        RootShellGrid.Loaded += OnShellLoaded;
    }

    public MainWindowViewModel ViewModel { get; }

    private void OnShellLoaded(object sender, RoutedEventArgs e)
    {
        RootShellGrid.Loaded -= OnShellLoaded;
        ConfigureSidebarShadow();
        _ = _driveInventoryStore.EnsureInitializedAsync();
    }

    private void ConfigureWindowChrome()
    {
        Title = "ClearDrive";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        if (AppWindow is not null)
        {
            AppWindow.Resize(new SizeInt32(1280, 820));

            if (AppWindow.Presenter is OverlappedPresenter presenter)
            {
                presenter.PreferredMinimumWidth = 920;
                presenter.PreferredMinimumHeight = 620;
            }
        }
    }

    private void ConfigureSidebarShadow()
    {
        try
        {
            // Attach the non-ancestor sibling receiver after visual tree load so ThemeShadow renders cleanly.
            if (!SidebarShadow.Receivers.Contains(ShadowReceiverGrid))
            {
                SidebarShadow.Receivers.Add(ShadowReceiverGrid);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Sidebar ThemeShadow initialization skipped: {ex.Message}");
        }
    }

    private void UpdateTransparencyVisualState()
    {
        bool glassActive = _themeService.IsTransparencyEnabled && _themeService.IsSystemTransparencySupported;

        OpaqueCanvasBackdrop.Opacity = glassActive ? 0d : 1d;
        AmbientOverlayLayer.Opacity = glassActive ? 1d : 0d;
        SidebarOpaqueOverlay.Opacity = glassActive ? 0d : 1d;
        SidebarTopSheen.Opacity = glassActive ? 1d : 0d;
    }

    private void OnNavigateDashboard(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Dashboard);

    private void OnNavigateDrives(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Drives);

    private void OnNavigateCleanup(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Cleanup);

    private void OnNavigateSchedule(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Schedule);

    private void OnNavigateActivity(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Activity);

    private void OnNavigateSettings(object sender, RoutedEventArgs e) =>
        ViewModel.NavigateCommand.Execute(NavigationDestination.Settings);
}
