using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Outcome of revalidating a single file against its approved root, policy rules,
/// metadata snapshot, age floor, and volume-scoped file identity.
/// </summary>
public sealed record FileRevalidationOutcome(
    CleanupItemStatus Status,
    FileIdentity? CurrentIdentity,
    string? Reason,
    int? NativeErrorCode = null)
{
    public bool IsValid => Status == CleanupItemStatus.Eligible;
}

/// <summary>
/// Revalidates candidate files at two mandatory stages:
/// (1) cleanup plan generation and (2) immediately before controlled per-file deletion.
/// </summary>
public interface IFileRevalidationService
{
    FileRevalidationOutcome RevalidateCandidate(
        CleanupCandidate candidate,
        string approvedTargetRoot,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc);

    FileRevalidationOutcome RevalidatePlanItemBeforeDeletion(
        CleanupPlanItem item,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc);
}
