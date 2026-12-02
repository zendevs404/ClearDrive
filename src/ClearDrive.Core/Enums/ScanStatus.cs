namespace ClearDrive.Core.Enums;

/// <summary>
/// Final completion status of a non-destructive temporary file scan session.
/// Incomplete or interrupted scans are never reported as <see cref="Completed"/>.
/// </summary>
public enum ScanStatus
{
    Completed = 0,
    CompletedWithWarnings = 1,
    Partial = 2,
    Cancelled = 3,
    Failed = 4
}
