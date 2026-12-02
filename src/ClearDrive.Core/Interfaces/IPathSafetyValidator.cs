using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Validates canonical paths, root containment boundaries, protected directories,
/// volume roots, and reparse-point safety prior to and during file scanning.
/// </summary>
public interface IPathSafetyValidator
{
    (bool IsValid, string CanonicalPath, string DriveId, CleanupTargetStatus FailureStatus, string? Reason)
        ValidateTargetRoot(string? rawRootPath, bool allowTestRootOutsideUserProfile = false);

    (bool IsSafe, string CanonicalPath, CleanupSkipReason SkipReason, string? Reason)
        ValidateChildEntry(string approvedRootCanonical, string candidatePath, bool isDirectory);

    bool IsPathInsideRoot(string approvedRootCanonical, string candidateCanonical);

    bool IsReparsePoint(string path);

    bool IsVolumeRoot(string canonicalPath);

    string TryExtractDriveId(string canonicalPath);
}
