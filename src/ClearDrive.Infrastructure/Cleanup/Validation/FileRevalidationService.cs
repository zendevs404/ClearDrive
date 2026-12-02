using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Validation;

/// <summary>
/// Two-stage file revalidation engine verifying category authorization, approved root containment,
/// protected-path denylist, parent directory chain reparse-point safety, file attributes,
/// UTC minimum age floor (>= 7 days), metadata continuity, and volume-scoped <see cref="FileIdentity"/>.
/// </summary>
public sealed class FileRevalidationService : IFileRevalidationService
{
    private static readonly DateTimeOffset EarliestPlausibleUtc = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly IPathSafetyValidator _pathValidator;
    private readonly IFileIdentityProvider _identityProvider;

    public FileRevalidationService(
        IPathSafetyValidator pathValidator,
        IFileIdentityProvider identityProvider)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _identityProvider = identityProvider ?? throw new ArgumentNullException(nameof(identityProvider));
    }

    public FileRevalidationOutcome RevalidateCandidate(
        CleanupCandidate candidate,
        string approvedTargetRoot,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        ArgumentNullException.ThrowIfNull(policy);

        return RevalidateCore(
            filePath: candidate.FilePath,
            approvedRoot: string.IsNullOrWhiteSpace(approvedTargetRoot) ? candidate.ApprovedRootPath : approvedTargetRoot,
            category: candidate.Category,
            expectedDriveId: candidate.DriveId,
            originalSizeBytes: candidate.SizeBytes,
            originalLastWriteUtc: candidate.LastModifiedUtc,
            originalIdentity: candidate.FileIdentity,
            policy: policy,
            referenceUtc: referenceUtc);
    }

    public FileRevalidationOutcome RevalidatePlanItemBeforeDeletion(
        CleanupPlanItem item,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(policy);

        return RevalidateCore(
            filePath: item.FilePath,
            approvedRoot: item.ApprovedRootPath,
            category: item.Category,
            expectedDriveId: item.DriveId,
            originalSizeBytes: item.OriginalSizeBytes,
            originalLastWriteUtc: item.OriginalLastWriteTimeUtc,
            originalIdentity: item.OriginalFileIdentity,
            policy: policy,
            referenceUtc: referenceUtc);
    }

    private FileRevalidationOutcome RevalidateCore(
        string filePath,
        string approvedRoot,
        CleanupCategory category,
        string expectedDriveId,
        long originalSizeBytes,
        DateTimeOffset originalLastWriteUtc,
        FileIdentity? originalIdentity,
        CleanupPolicy policy,
        DateTimeOffset referenceUtc)
    {
        // 1. Strict Phase 4 category execution policy
        if (!policy.IsCategoryExecutionEnabled(category))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.UnsupportedCategory,
                null,
                $"{category} cleanup execution is disabled in Phase 4 (scan-only until Phase 5).");
        }

        // 2. Approved target root validation (never allow unknown target deletion)
        if (string.IsNullOrWhiteSpace(approvedRoot))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.InvalidPath,
                null,
                "Candidate is missing a verified approved scanning root.");
        }

        var rootCheck = _pathValidator.ValidateTargetRoot(approvedRoot);
        if (!rootCheck.IsValid)
        {
            CleanupItemStatus rootStatus = rootCheck.FailureStatus switch
            {
                CleanupTargetStatus.RejectedReparsePoint => CleanupItemStatus.ReparsePointDetected,
                CleanupTargetStatus.RejectedProtectedPath => CleanupItemStatus.ProtectedLocation,
                _ => CleanupItemStatus.InvalidPath
            };
            return new FileRevalidationOutcome(rootStatus, null, rootCheck.Reason ?? "Approved target root is no longer valid.");
        }

        // 3. Volume association check
        if (!string.IsNullOrWhiteSpace(expectedDriveId) &&
            !string.Equals(rootCheck.DriveId, DriveSnapshot.NormalizeRootPath(expectedDriveId), StringComparison.OrdinalIgnoreCase))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.InvalidPath,
                null,
                "Candidate volume association no longer matches the approved target root.");
        }

        // 4. Canonical child path & protected-location validation
        var childCheck = _pathValidator.ValidateChildEntry(rootCheck.CanonicalPath, filePath, isDirectory: false);
        if (!childCheck.IsSafe)
        {
            CleanupItemStatus childStatus = childCheck.SkipReason switch
            {
                CleanupSkipReason.ProtectedLocation => CleanupItemStatus.ProtectedLocation,
                CleanupSkipReason.ReparsePointOrSymlink => CleanupItemStatus.ReparsePointDetected,
                _ => CleanupItemStatus.InvalidPath
            };
            return new FileRevalidationOutcome(childStatus, null, childCheck.Reason ?? "Candidate path failed containment validation.");
        }

        // 5. Verify no intermediate directory along the parent chain inside the root was replaced with a reparse point
        if (HasReparsePointInParentChain(rootCheck.CanonicalPath, childCheck.CanonicalPath))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.ReparsePointDetected,
                null,
                "An ancestor directory inside the scanning root is a symbolic link or junction.");
        }

        // 6. Query live handle-backed metadata and file identity (never follows final reparse point)
        FileIdentityProbeResult probe = _identityProvider.TryGetIdentity(childCheck.CanonicalPath);

        if (probe.ProbeStatus == CleanupItemStatus.NoLongerExists)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.NoLongerExists,
                null,
                "File no longer exists on disk.",
                probe.NativeErrorCode);
        }

        if (probe.ProbeStatus is CleanupItemStatus.AccessDenied
            or CleanupItemStatus.FileInUse
            or CleanupItemStatus.ReparsePointDetected
            or CleanupItemStatus.DirectoryNotAllowed
            or CleanupItemStatus.Skipped)
        {
            return new FileRevalidationOutcome(
                probe.ProbeStatus,
                probe.Identity,
                probe.ErrorMessage ?? "File is not eligible under current filesystem state.",
                probe.NativeErrorCode);
        }

        if (!policy.AllowDirectoryDeletion && (probe.IsDirectory || (probe.Attributes & FileAttributes.Directory) != 0))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.DirectoryNotAllowed,
                probe.Identity,
                "Directory deletion is prohibited.");
        }

        if (!policy.AllowReparsePointDeletion && ((probe.Attributes & FileAttributes.ReparsePoint) != 0 || probe.ReparseTag != 0))
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.ReparsePointDetected,
                probe.Identity,
                "Reparse points and symbolic links cannot be deleted.");
        }

        if (!policy.AllowReadOnlyFileDeletion && (probe.Attributes & FileAttributes.ReadOnly) != 0)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.ReadOnlyOrSystemFile,
                probe.Identity,
                "Read-only files are skipped by safety policy.");
        }

        if (!policy.AllowSystemFileDeletion && (probe.Attributes & FileAttributes.System) != 0)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.ReadOnlyOrSystemFile,
                probe.Identity,
                "System files are skipped by safety policy.");
        }

        // 7. Strict file identity validation (never silently weakens if unavailable)
        if (policy.RequireFileIdentityValidation)
        {
            if (originalIdentity is null || !originalIdentity.IsValid)
            {
                return new FileRevalidationOutcome(
                    CleanupItemStatus.InvalidIdentity,
                    probe.Identity,
                    "Original scan did not capture a verifiable file identity; skipping candidate for safety.",
                    probe.NativeErrorCode);
            }

            if (!probe.IsSuccess || probe.Identity is null || !probe.Identity.IsValid)
            {
                return new FileRevalidationOutcome(
                    CleanupItemStatus.InvalidIdentity,
                    probe.Identity,
                    probe.ErrorMessage ?? "Current file identity could not be verified.",
                    probe.NativeErrorCode);
            }

            if (!originalIdentity.Matches(probe.Identity))
            {
                return new FileRevalidationOutcome(
                    CleanupItemStatus.ChangedSinceScan,
                    probe.Identity,
                    "File identity changed since scan (file may have been replaced at the same path).");
            }
        }
        else if (probe.ProbeStatus != CleanupItemStatus.Eligible)
        {
            return new FileRevalidationOutcome(
                probe.ProbeStatus,
                probe.Identity,
                probe.ErrorMessage ?? "File metadata verification failed.",
                probe.NativeErrorCode);
        }

        // 8. Metadata continuity check (size and LastWriteTimeUtc)
        DateTimeOffset refUtc = referenceUtc.ToUniversalTime();
        DateTimeOffset currentWriteUtc = probe.LastWriteTimeUtc.ToUniversalTime();

        if (currentWriteUtc < EarliestPlausibleUtc || currentWriteUtc > refUtc)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.TooRecent,
                probe.Identity,
                "Current file modification timestamp is invalid or in the future.");
        }

        if (probe.SizeBytes != originalSizeBytes ||
            Math.Abs((currentWriteUtc - originalLastWriteUtc.ToUniversalTime()).TotalMilliseconds) > 10d)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.ChangedSinceScan,
                probe.Identity,
                "File size or modification timestamp changed after scanning; a fresh scan is required.");
        }

        // 9. Hard >= 7-day UTC age safety floor revalidation
        int effectiveAgeFloorDays = policy.EffectiveMinimumFileAgeDays;
        DateTimeOffset cutoffUtc = refUtc - TimeSpan.FromDays(effectiveAgeFloorDays);
        if (currentWriteUtc > cutoffUtc)
        {
            return new FileRevalidationOutcome(
                CleanupItemStatus.TooRecent,
                probe.Identity,
                $"File is newer than the mandatory {effectiveAgeFloorDays}-day cleanup age floor.");
        }

        return new FileRevalidationOutcome(CleanupItemStatus.Eligible, probe.Identity, null);
    }

    private bool HasReparsePointInParentChain(string canonicalRoot, string canonicalFilePath)
    {
        string? current = Path.GetDirectoryName(canonicalFilePath);
        while (!string.IsNullOrEmpty(current) &&
               !current.Equals(canonicalRoot, StringComparison.OrdinalIgnoreCase))
        {
            if (_pathValidator.IsReparsePoint(current))
            {
                return true;
            }

            string? parent = Path.GetDirectoryName(current);
            if (string.Equals(parent, current, StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            current = parent;
        }

        return false;
    }
}
