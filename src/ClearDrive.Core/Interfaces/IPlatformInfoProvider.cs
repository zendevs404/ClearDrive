namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Provides read-only runtime and operating system metadata for diagnostics and the About view.
/// </summary>
public interface IPlatformInfoProvider
{
    string ApplicationName { get; }

    string ApplicationVersion { get; }

    string CurrentPhaseLabel { get; }

    string RuntimeDescription { get; }

    string OperatingSystemDescription { get; }

    string ProcessArchitecture { get; }
}
