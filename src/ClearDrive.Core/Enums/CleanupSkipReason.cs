namespace ClearDrive.Core.Enums;

/// <summary>
/// Explains why a cleanup candidate was marked ineligible or skipped.
/// </summary>
public enum CleanupSkipReason
{
    None = 0,
    ProtectedLocation = 1,
    OutsideAllowlist = 2,
    PathTraversalDetected = 3,
    ReparsePointOrSymlink = 4,
    FileTooRecent = 5,
    FileLocked = 6,
    AccessDenied = 7,
    PhaseDisabled = 8
}
