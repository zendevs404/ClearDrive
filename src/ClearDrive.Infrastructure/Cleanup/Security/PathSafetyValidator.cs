using System.Diagnostics;
using System.Security;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Security;

/// <summary>
/// Production read-only path safety validator enforcing canonical full paths,
/// directory-boundary containment, protected location bans, and Windows reparse-point checks.
/// </summary>
public sealed class PathSafetyValidator : IPathSafetyValidator
{
    public (bool IsValid, string CanonicalPath, string DriveId, CleanupTargetStatus FailureStatus, string? Reason)
        ValidateTargetRoot(string? rawRootPath, bool allowTestRootOutsideUserProfile = false)
    {
        if (string.IsNullOrWhiteSpace(rawRootPath))
        {
            return (false, string.Empty, string.Empty, CleanupTargetStatus.Unavailable, "Target directory path is empty.");
        }

        if (ProtectedPathRules.ContainsPathTraversal(rawRootPath))
        {
            return (false, string.Empty, string.Empty, CleanupTargetStatus.RejectedProtectedPath, "Target path contains relative traversal segments ('..').");
        }

        string canonical;
        try
        {
            canonical = NormalizeDirectoryPath(Path.GetFullPath(rawRootPath.Trim()));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            Debug.WriteLine($"[ClearDrive] Invalid target path '{rawRootPath}': {ex.Message}");
            return (false, string.Empty, string.Empty, CleanupTargetStatus.Unavailable, "Target path could not be resolved to a valid canonical path.");
        }

        string driveId = TryExtractDriveId(canonical);

        if (IsVolumeRoot(canonical))
        {
            return (false, canonical, driveId, CleanupTargetStatus.RejectedProtectedPath, "Volume root directories can never be scanned as cleanup targets.");
        }

        if (ProtectedPathRules.IsProtectedLocation(canonical))
        {
            return (false, canonical, driveId, CleanupTargetStatus.RejectedProtectedPath, "Target resolves to a protected Windows system or personal user directory.");
        }

        if (!Directory.Exists(canonical))
        {
            return (false, canonical, driveId, CleanupTargetStatus.NotFound, "Target directory does not exist on this system.");
        }

        if (IsReparsePoint(canonical))
        {
            return (false, canonical, driveId, CleanupTargetStatus.RejectedReparsePoint, "Target root is a symbolic link, junction, or reparse point and will not be followed.");
        }

        return (true, canonical, driveId, CleanupTargetStatus.Available, null);
    }

    public (bool IsSafe, string CanonicalPath, CleanupSkipReason SkipReason, string? Reason)
        ValidateChildEntry(string approvedRootCanonical, string candidatePath, bool isDirectory)
    {
        if (string.IsNullOrWhiteSpace(approvedRootCanonical) || string.IsNullOrWhiteSpace(candidatePath))
        {
            return (false, string.Empty, CleanupSkipReason.OutsideAllowlist, "Candidate path is empty.");
        }

        if (ProtectedPathRules.ContainsPathTraversal(candidatePath))
        {
            return (false, string.Empty, CleanupSkipReason.PathTraversalDetected, "Path traversal segments are forbidden.");
        }

        string canonicalChild;
        try
        {
            canonicalChild = NormalizeDirectoryPath(Path.GetFullPath(candidatePath.Trim()));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or SecurityException)
        {
            return (false, string.Empty, CleanupSkipReason.OutsideAllowlist, $"Path could not be normalized: {ex.GetType().Name}.");
        }

        string canonicalRoot = NormalizeDirectoryPath(Path.GetFullPath(approvedRootCanonical.Trim()));

        if (!IsPathInsideRoot(canonicalRoot, canonicalChild))
        {
            return (false, canonicalChild, CleanupSkipReason.OutsideAllowlist, "Entry escapes the approved scanning root boundary.");
        }

        if (ProtectedPathRules.IsProtectedLocation(canonicalChild))
        {
            return (false, canonicalChild, CleanupSkipReason.ProtectedLocation, "Entry targets a protected operating system or personal folder.");
        }

        if (IsReparsePoint(canonicalChild))
        {
            return (false, canonicalChild, CleanupSkipReason.ReparsePointOrSymlink, "Entry is a reparse point (symbolic link or junction) and is skipped.");
        }

        return (true, canonicalChild, CleanupSkipReason.None, null);
    }

    /// <summary>
    /// Verifies strict directory-boundary containment using a trailing separator so sibling
    /// prefix collisions (e.g., <c>C:\Temp2\file</c> vs <c>C:\Temp</c>) are always rejected.
    /// </summary>
    public bool IsPathInsideRoot(string approvedRootCanonical, string candidateCanonical)
    {
        if (string.IsNullOrWhiteSpace(approvedRootCanonical) || string.IsNullOrWhiteSpace(candidateCanonical))
        {
            return false;
        }

        string root = NormalizeDirectoryPath(approvedRootCanonical);
        string candidate = NormalizeDirectoryPath(candidateCanonical);

        if (root.Equals(candidate, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar) || root.EndsWith(Path.AltDirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        return candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase);
    }

    public bool IsReparsePoint(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return true;
        }

        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            return (attributes & FileAttributes.ReparsePoint) != 0;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or SecurityException or PathTooLongException)
        {
            Debug.WriteLine($"[ClearDrive] Unable to read attributes for '{path}': {ex.Message}");
            return false;
        }
    }

    public bool IsVolumeRoot(string canonicalPath)
    {
        if (string.IsNullOrWhiteSpace(canonicalPath))
        {
            return true;
        }

        string normalized = canonicalPath.Trim();
        string? root = Path.GetPathRoot(normalized);
        if (string.IsNullOrEmpty(root))
        {
            return false;
        }

        return normalized.TrimEnd('\\', '/').Equals(root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
    }

    public string TryExtractDriveId(string canonicalPath)
    {
        if (string.IsNullOrWhiteSpace(canonicalPath))
        {
            return string.Empty;
        }

        string? root = Path.GetPathRoot(canonicalPath.Trim());
        if (string.IsNullOrWhiteSpace(root))
        {
            return string.Empty;
        }

        return DriveSnapshot.NormalizeRootPath(root);
    }

    private static string NormalizeDirectoryPath(string fullPath)
    {
        string trimmed = fullPath.Trim();
        string? root = Path.GetPathRoot(trimmed);

        if (!string.IsNullOrEmpty(root) &&
            trimmed.TrimEnd('\\', '/').Equals(root.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase))
        {
            return root;
        }

        return trimmed.TrimEnd('\\', '/');
    }
}
