using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Represents a single file identified and evaluated during non-destructive scanning.
/// Carries its approved scanning root and optional OS <see cref="FileIdentity"/> for Phase 4 TOCTOU revalidation.
/// </summary>
public sealed class CleanupCandidate
{
    /// <summary>
    /// Phase 1 compatible constructor.
    /// </summary>
    public CleanupCandidate(
        string filePath,
        CleanupCategory category,
        long sizeBytes,
        DateTimeOffset lastModifiedUtc,
        bool isEligible,
        string? skipReason = null)
        : this(
            candidateId: Guid.NewGuid().ToString("N"),
            filePath: filePath,
            driveId: ExtractDriveIdOrEmpty(filePath),
            category: category,
            sizeBytes: sizeBytes,
            lastModifiedUtc: lastModifiedUtc,
            ageDays: ComputeAgeDays(lastModifiedUtc, DateTimeOffset.UtcNow),
            fileAttributes: FileAttributes.Normal,
            isEligibleForReview: isEligible,
            skipReason: skipReason,
            approvedRootPath: string.Empty,
            fileIdentity: null)
    {
    }

    /// <summary>
    /// Phase 3 / Phase 4 full metadata constructor populated from read-only filesystem inspection.
    /// </summary>
    public CleanupCandidate(
        string candidateId,
        string filePath,
        string driveId,
        CleanupCategory category,
        long sizeBytes,
        DateTimeOffset lastModifiedUtc,
        double ageDays,
        FileAttributes fileAttributes,
        bool isEligibleForReview,
        string? skipReason = null,
        string? approvedRootPath = null,
        FileIdentity? fileIdentity = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Candidate file path cannot be null or whitespace.", nameof(filePath));
        }

        if (sizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), sizeBytes, "File size cannot be negative.");
        }

        if (!isEligibleForReview && string.IsNullOrWhiteSpace(skipReason))
        {
            throw new ArgumentException(
                "Ineligible cleanup candidates must specify a clear skip reason.",
                nameof(skipReason));
        }

        string trimmedPath = filePath.Trim();
        CandidateId = string.IsNullOrWhiteSpace(candidateId) ? Guid.NewGuid().ToString("N") : candidateId.Trim();
        FilePath = trimmedPath;
        FileName = Path.GetFileName(trimmedPath);
        DirectoryPath = Path.GetDirectoryName(trimmedPath) ?? string.Empty;
        FileExtension = Path.GetExtension(trimmedPath);
        DriveId = string.IsNullOrWhiteSpace(driveId) ? string.Empty : DriveSnapshot.NormalizeRootPath(driveId);
        Category = category;
        SizeBytes = sizeBytes;
        LastModifiedUtc = lastModifiedUtc.ToUniversalTime();
        AgeDays = Math.Max(0d, double.IsFinite(ageDays) ? ageDays : 0d);
        FileAttributes = fileAttributes;
        IsEligibleForReview = isEligibleForReview;
        SkipReason = isEligibleForReview ? null : skipReason!.Trim();
        ApprovedRootPath = approvedRootPath?.Trim() ?? string.Empty;
        FileIdentity = fileIdentity;
    }

    public string CandidateId { get; }

    public string FileName { get; }

    public string FilePath { get; }

    public string DirectoryPath { get; }

    public string FileExtension { get; }

    public string DriveId { get; }

    public CleanupCategory Category { get; }

    public long SizeBytes { get; }

    public DateTimeOffset LastModifiedUtc { get; }

    public double AgeDays { get; }

    public FileAttributes FileAttributes { get; }

    public bool IsEligibleForReview { get; }

    /// <summary>
    /// Phase 1 compatible alias for <see cref="IsEligibleForReview"/>.
    /// </summary>
    public bool IsEligible => IsEligibleForReview;

    public string? SkipReason { get; }

    /// <summary>
    /// The canonical approved target root directory from which this candidate was originally scanned.
    /// </summary>
    public string ApprovedRootPath { get; }

    /// <summary>
    /// Filesystem object identity captured at scan time for Phase 4 TOCTOU validation.
    /// </summary>
    public FileIdentity? FileIdentity { get; }

    /// <summary>
    /// Determines whether the candidate satisfies the minimum file age threshold using UTC comparison.
    /// Rejects future timestamps relative to <paramref name="referenceUtc"/>.
    /// </summary>
    public bool MeetsAgeThreshold(TimeSpan minimumAge, DateTimeOffset referenceUtc)
    {
        if (minimumAge < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumAge), minimumAge, "Minimum age cannot be negative.");
        }

        DateTimeOffset refUtc = referenceUtc.ToUniversalTime();
        if (LastModifiedUtc > refUtc)
        {
            return false;
        }

        return (refUtc - LastModifiedUtc) >= minimumAge;
    }

    private static double ComputeAgeDays(DateTimeOffset lastModifiedUtc, DateTimeOffset referenceUtc)
    {
        TimeSpan age = referenceUtc.ToUniversalTime() - lastModifiedUtc.ToUniversalTime();
        return age.TotalDays > 0d ? age.TotalDays : 0d;
    }

    private static string ExtractDriveIdOrEmpty(string filePath)
    {
        string trimmed = filePath.Trim();
        if (trimmed.Length >= 2 && char.IsLetter(trimmed[0]) && trimmed[1] == ':')
        {
            return DriveSnapshot.NormalizeRootPath(trimmed[..2]);
        }

        return string.Empty;
    }
}
