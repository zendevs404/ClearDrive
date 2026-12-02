using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Records diagnostic context when a logical drive encountered during enumeration
/// is skipped due to policy exclusion, unreadiness, invalid metadata, or an I/O error.
/// </summary>
public sealed record SkippedDriveInfo(
    string RootPath,
    DriveKind DriveKind,
    string Reason,
    bool IsError);
