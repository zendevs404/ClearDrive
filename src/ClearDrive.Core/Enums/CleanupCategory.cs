namespace ClearDrive.Core.Enums;

/// <summary>
/// Supported cleanup categories planned across ClearDrive phases.
/// </summary>
public enum CleanupCategory
{
    UserTemporaryFiles = 0,
    WindowsTemporaryFiles = 1,
    RecycleBin = 2,
    ThumbnailCache = 3,
    ShaderCache = 4,
    ApplicationCache = 5,
    CrashDumps = 6,
    ErrorReports = 7
}
