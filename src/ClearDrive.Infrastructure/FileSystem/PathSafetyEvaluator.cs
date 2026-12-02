using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.FileSystem;

/// <summary>
/// Non-destructive path safety evaluator that applies canonical checks and
/// <see cref="ProtectedPathRules"/> before any future scanner or cleanup engine acts on a path.
/// </summary>
public sealed class PathSafetyEvaluator
{
    /// <summary>
    /// Evaluates whether a path passes ClearDrive's baseline static safety rules.
    /// Does not touch the filesystem or mutate any files.
    /// </summary>
    public (bool IsSafe, CleanupSkipReason SkipReason, string? Explanation) EvaluateStaticPath(string? candidatePath)
    {
        if (string.IsNullOrWhiteSpace(candidatePath))
        {
            return (false, CleanupSkipReason.OutsideAllowlist, "Path is empty.");
        }

        if (ProtectedPathRules.ContainsPathTraversal(candidatePath))
        {
            return (false, CleanupSkipReason.PathTraversalDetected, "Relative parent traversal segments ('..') are forbidden.");
        }

        if (ProtectedPathRules.IsProtectedLocation(candidatePath))
        {
            return (false, CleanupSkipReason.ProtectedLocation, "Path targets a protected operating system or personal user directory.");
        }

        return (true, CleanupSkipReason.None, null);
    }
}
