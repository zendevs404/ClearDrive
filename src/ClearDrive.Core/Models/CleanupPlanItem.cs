using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Represents a single user-selected candidate evaluated during cleanup planning,
/// capturing original metadata, file identity, eligibility, and any rejection reason.
/// </summary>
public sealed class CleanupPlanItem
{
    public CleanupPlanItem(
        string candidateId,
        string filePath,
        string fileName,
        string approvedRootPath,
        string driveId,
        CleanupCategory category,
        long originalSizeBytes,
        DateTimeOffset originalLastWriteTimeUtc,
        FileAttributes originalAttributes,
        FileIdentity? originalFileIdentity,
        FileIdentity? currentFileIdentity,
        CleanupItemStatus eligibilityStatus,
        string? rejectionReason = null)
    {
        CandidateId = candidateId ?? throw new ArgumentNullException(nameof(candidateId));
        FilePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        FileName = fileName ?? Path.GetFileName(filePath);
        ApprovedRootPath = approvedRootPath ?? string.Empty;
        DriveId = driveId ?? string.Empty;
        Category = category;
        OriginalSizeBytes = Math.Max(0L, originalSizeBytes);
        OriginalLastWriteTimeUtc = originalLastWriteTimeUtc.ToUniversalTime();
        OriginalAttributes = originalAttributes;
        OriginalFileIdentity = originalFileIdentity;
        CurrentFileIdentity = currentFileIdentity;
        EligibilityStatus = eligibilityStatus;
        RejectionReason = eligibilityStatus == CleanupItemStatus.Eligible ? null : rejectionReason?.Trim();
        EstimatedCleanupBytes = eligibilityStatus == CleanupItemStatus.Eligible ? OriginalSizeBytes : 0L;
    }

    public string CandidateId { get; }

    public string FilePath { get; }

    public string FileName { get; }

    public string ApprovedRootPath { get; }

    public string DriveId { get; }

    public CleanupCategory Category { get; }

    public long OriginalSizeBytes { get; }

    public DateTimeOffset OriginalLastWriteTimeUtc { get; }

    public FileAttributes OriginalAttributes { get; }

    public FileIdentity? OriginalFileIdentity { get; }

    public FileIdentity? CurrentFileIdentity { get; }

    public CleanupItemStatus EligibilityStatus { get; }

    public bool IsEligible => EligibilityStatus == CleanupItemStatus.Eligible;

    public string? RejectionReason { get; }

    public long EstimatedCleanupBytes { get; }
}
