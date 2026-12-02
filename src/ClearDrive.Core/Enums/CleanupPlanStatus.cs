namespace ClearDrive.Core.Enums;

/// <summary>
/// Validation status of a generated Phase 4 cleanup execution plan.
/// </summary>
public enum CleanupPlanStatus
{
    Ready = 0,
    ReadyWithWarnings = 1,
    StaleScan = 2,
    EmptySelection = 3,
    InvalidScan = 4,
    NoEligibleItems = 5
}
