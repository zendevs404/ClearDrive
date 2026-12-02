using System.Diagnostics;
using ClearDrive.App.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;

namespace ClearDrive.App;

public sealed partial class App : Application
{
    private Window? _mainWindow;

    public App()
    {
        Services = AppServiceRegistration.BuildServiceProvider();
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mainWindow = new MainWindow();
        _mainWindow.Activate();
    }

    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        // Never silently swallow exceptions; write diagnostic detail for debugging while preserving crash transparency.
        Debug.WriteLine($"[ClearDrive] Unhandled UI exception: {e.Exception}");
    }
}
