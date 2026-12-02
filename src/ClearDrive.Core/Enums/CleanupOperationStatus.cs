namespace ClearDrive.Core.Enums;

/// <summary>
/// Aggregate outcome status of a cleanup execution session.
/// </summary>
public enum CleanupOperationStatus
{
    Pending = 0,
    Success = 1,
    PartiallyCompleted = 2,
    Skipped = 3,
    Failed = 4,
    Cancelled = 5,
    DisabledInPhase = 6
}
