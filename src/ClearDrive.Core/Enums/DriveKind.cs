namespace ClearDrive.Core.Enums;

/// <summary>
/// Classification of a detected storage volume.
/// </summary>
public enum DriveKind
{
    Unknown = 0,
    Fixed = 1,
    Removable = 2,
    Network = 3,
    Optical = 4,
    Ram = 5
}
