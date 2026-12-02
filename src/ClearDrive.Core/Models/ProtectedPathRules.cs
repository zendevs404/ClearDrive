namespace ClearDrive.Core.Models;

/// <summary>
/// Pure OS-independent safety rules encoding ClearDrive's protected directory catalog
/// and path traversal defenses.
/// </summary>
public static class ProtectedPathRules
{
    private static readonly string[] ProtectedWindowsSubpaths =
    [
        @"windows\system32",
        @"windows\syswow64",
        @"windows\winsxs",
        @"windows\installer",
        @"windows\servicing",
        @"windows\softwaredistribution",
        @"program files",
        @"program files (x86)",
        @"programdata\microsoft\windows defender"
    ];

    private static readonly string[] ProtectedUserProfileFolders =
    [
        "documents",
        "downloads",
        "desktop",
        "pictures",
        "videos",
        "music"
    ];

    /// <summary>
    /// Detects raw path traversal segments such as <c>..</c> before canonical resolution.
    /// </summary>
    public static bool ContainsPathTraversal(string candidatePath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath))
        {
            return true;
        }

        string[] segments = candidatePath.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        return segments.Any(segment => segment.Equals("..", StringComparison.Ordinal));
    }

    /// <summary>
    /// Evaluates whether the supplied path targets a protected Windows system directory,
    /// personal user folder, or an entire AppData root.
    /// </summary>
    public static bool IsProtectedLocation(string candidatePath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath))
        {
            return true;
        }

        if (ContainsPathTraversal(candidatePath))
        {
            return true;
        }

        string normalized = NormalizeForComparison(candidatePath);

        // Reject bare drive roots such as "c:" or "c:\"
        if (normalized.Length <= 3 && normalized.EndsWith(":\\", StringComparison.Ordinal))
        {
            return true;
        }

        // Strip leading drive letter prefix (e.g. "c:\") for drive-agnostic matching
        string relativeToDrive = StripDrivePrefix(normalized);

        foreach (string protectedPrefix in ProtectedWindowsSubpaths)
        {
            if (IsSameOrSubpath(relativeToDrive, protectedPrefix))
            {
                return true;
            }
        }

        // Protect personal folders and entire AppData roots under Users\<name>\...
        if (relativeToDrive.StartsWith(@"users\", StringComparison.OrdinalIgnoreCase))
        {
            string[] parts = relativeToDrive.Split('\\', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length <= 2)
            {
                // Entire Users root or user profile root is always protected
                return true;
            }

            string topUserFolder = parts[2];

            foreach (string personalFolder in ProtectedUserProfileFolders)
            {
                if (topUserFolder.Equals(personalFolder, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            // Protect entire AppData root and direct AppData\{Local,Roaming,LocalLow} roots
            if (topUserFolder.Equals("appdata", StringComparison.OrdinalIgnoreCase) && parts.Length <= 4)
            {
                return true;
            }
        }

        return false;
    }

    private static string NormalizeForComparison(string path)
    {
        string normalized = path.Trim().Replace('/', '\\');
        while (normalized.Contains(@"\\", StringComparison.Ordinal) && !normalized.StartsWith(@"\\", StringComparison.Ordinal))
        {
            normalized = normalized.Replace(@"\\", @"\", StringComparison.Ordinal);
        }

        return normalized.Length > 3 ? normalized.TrimEnd('\\') : normalized;
    }

    private static string StripDrivePrefix(string normalizedPath)
    {
        if (normalizedPath.Length >= 3 &&
            char.IsLetter(normalizedPath[0]) &&
            normalizedPath[1] == ':' &&
            normalizedPath[2] == '\\')
        {
            return normalizedPath[3..];
        }

        return normalizedPath.TrimStart('\\');
    }

    private static bool IsSameOrSubpath(string candidateRelative, string protectedRelative)
    {
        if (candidateRelative.Equals(protectedRelative, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return candidateRelative.StartsWith(protectedRelative + "\\", StringComparison.OrdinalIgnoreCase);
    }
}
