using System.Runtime.InteropServices;
using ClearDrive.Core.Interfaces;

namespace ClearDrive.Infrastructure.WindowsApi;

/// <summary>
/// Read-only runtime and operating system metadata provider.
/// </summary>
public sealed class WindowsPlatformInfoProvider : IPlatformInfoProvider
{
    public string ApplicationName => "ClearDrive";

    public string ApplicationVersion => "0.4.0 (Phase 4)";

    public string CurrentPhaseLabel => "Phase 4 — Safe Cleanup Engine";

    public string RuntimeDescription => RuntimeInformation.FrameworkDescription;

    public string OperatingSystemDescription => RuntimeInformation.OSDescription;

    public string ProcessArchitecture => RuntimeInformation.ProcessArchitecture.ToString();
}
