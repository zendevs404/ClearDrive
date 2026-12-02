namespace ClearDrive.Core.Enums;

/// <summary>
/// Availability and validation outcome for a registered cleanup target directory.
/// </summary>
public enum CleanupTargetStatus
{
    Available = 0,
    NotFound = 1,
    NotOnSelectedDrive = 2,
    RejectedProtectedPath = 3,
    RejectedReparsePoint = 4,
    AccessDenied = 5,
    UnsupportedInPhase = 6,
    Unavailable = 7
}
