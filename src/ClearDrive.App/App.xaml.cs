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
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        UnhandledException += OnUnhandledException;

        try
        {
            Services = AppServiceRegistration.BuildServiceProvider();
            InitializeComponent();
        }
        catch (Exception ex)
        {
            LogCrashDiagnostic("App.ctor / InitializeComponent", ex);
            throw;
        }
    }

    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            _mainWindow = new MainWindow();
            _mainWindow.Activate();
        }
        catch (Exception ex)
        {
            LogCrashDiagnostic("App.OnLaunched / MainWindow", ex);
            throw;
        }
    }

    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        // Never silently swallow exceptions; persist diagnostic detail for troubleshooting while preserving crash transparency.
        LogCrashDiagnostic($"App.UnhandledException ({e.Message})", e.Exception);
    }

    private static void OnDomainUnhandledException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            LogCrashDiagnostic("AppDomain.UnhandledException", ex);
        }
        else
        {
            LogCrashDiagnostic("AppDomain.UnhandledException", new Exception(e.ExceptionObject?.ToString() ?? "Unknown unhandled exception"));
        }
    }

    private static void LogCrashDiagnostic(string stage, Exception? exception)
    {
        string timestamp = DateTimeOffset.UtcNow.ToString("O");
        string details = exception is null
            ? "(no managed exception object)"
            : $"{exception.GetType().FullName} (HResult=0x{exception.HResult:X8}): {exception}";

        string entry = $"[{timestamp}] [ClearDrive] {stage}{Environment.NewLine}{details}{Environment.NewLine}{new string('-', 72)}{Environment.NewLine}";
        Debug.WriteLine(entry);

        try
        {
            string logDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ClearDrive");
            Directory.CreateDirectory(logDir);
            string logPath = Path.Combine(logDir, "startup-error.log");
            File.AppendAllText(logPath, entry);
        }
        catch
        {
            // Never mask the original exception if diagnostic logging itself cannot write to disk.
        }
    }
}
