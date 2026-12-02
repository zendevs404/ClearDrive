namespace ClearDrive.Core.Enums;

/// <summary>
/// Per-file eligibility or execution outcome recorded during cleanup planning and controlled deletion.
/// </summary>
public enum CleanupItemStatus
{
    Eligible = 0,
    Deleted = 1,
    PendingRemoval = 2,
    Skipped = 3,
    Failed = 4,
    ChangedSinceScan = 5,
    NoLongerExists = 6,
    NotProcessed = 7,
    AccessDenied = 8,
    FileInUse = 9,
    UnsupportedCategory = 10,
    InvalidPath = 11,
    InvalidIdentity = 12,
    ProtectedLocation = 13,
    ReparsePointDetected = 14,
    TooRecent = 15,
    ReadOnlyOrSystemFile = 16,
    DirectoryNotAllowed = 17
}
