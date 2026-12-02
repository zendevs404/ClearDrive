namespace ClearDrive.Core.Enums;

/// <summary>
/// Purely informational capacity health classification for a storage volume or aggregate view.
/// Never triggers automatic deletion or modification.
/// </summary>
public enum StorageHealthState
{
    Normal = 0,
    Low = 1,
    Critical = 2
}
