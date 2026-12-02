using System.IO.Enumeration;
using ClearDrive.Core.Enums;

namespace ClearDrive.Infrastructure.Cleanup.Scanning;

/// <summary>
/// Pure UTC age-threshold and file-pattern evaluator determining whether an inspected file
/// qualifies as a potential Phase 3 cleanup candidate for user review.
/// </summary>
public sealed class CandidateEligibilityEvaluator
{
    private static readonly DateTimeOffset EarliestPlausibleUtc = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public (bool IsCandidate, double AgeDays, CleanupSkipReason SkipReason, string? Reason) Evaluate(
        FileMetadataSnapshot metadata,
        int minimumFileAgeDays,
        IReadOnlyList<string> filePatterns,
        DateTimeOffset referenceUtc)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        if ((metadata.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            return (false, 0d, CleanupSkipReason.ReparsePointOrSymlink, "Reparse points are never eligible.");
        }

        if (!MatchesAnyPattern(metadata.FileName, filePatterns))
        {
            return (false, 0d, CleanupSkipReason.OutsideAllowlist, "File name does not match approved category pattern.");
        }

        DateTimeOffset nowUtc = referenceUtc.ToUniversalTime();
        DateTimeOffset modifiedUtc = metadata.LastWriteTimeUtc.ToUniversalTime();

        // Reject invalid, uninitialized, or implausibly ancient timestamps (e.g., 1601/1970 sentinel values).
        if (modifiedUtc < EarliestPlausibleUtc)
        {
            return (false, 0d, CleanupSkipReason.FileTooRecent, "File has an invalid or implausible modification timestamp.");
        }

        // Reject future timestamps relative to current UTC time.
        if (modifiedUtc > nowUtc)
        {
            return (false, 0d, CleanupSkipReason.FileTooRecent, "File modification timestamp is in the future.");
        }

        TimeSpan age = nowUtc - modifiedUtc;
        DateTimeOffset cutoffUtc = nowUtc - TimeSpan.FromDays(Math.Max(0, minimumFileAgeDays));

        if (modifiedUtc > cutoffUtc)
        {
            return (false, age.TotalDays, CleanupSkipReason.FileTooRecent, $"File is newer than the {minimumFileAgeDays}-day threshold.");
        }

        return (true, age.TotalDays, CleanupSkipReason.None, null);
    }

    public static bool MatchesAnyPattern(string fileName, IReadOnlyList<string>? patterns)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        if (patterns is null || patterns.Count == 0)
        {
            return true;
        }

        foreach (string pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern) || pattern == "*")
            {
                return true;
            }

            if (FileSystemName.MatchesSimpleExpression(pattern, fileName, ignoreCase: true))
            {
                return true;
            }
        }

        return false;
    }
}
