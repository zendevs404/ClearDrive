using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Planning;

/// <summary>
/// Builds a validated Phase 4 <see cref="CleanupPlan"/> from a fresh Phase 3 <see cref="ScanResult"/>
/// and an explicit user candidate selection. Never modifies or deletes any files.
/// </summary>
public sealed class CleanupPlanner : ICleanupPlanner
{
    private readonly IFileRevalidationService _revalidationService;
    private readonly Func<DateTimeOffset> _utcNowProvider;

    public CleanupPlanner(
        IFileRevalidationService revalidationService,
        Func<DateTimeOffset>? utcNowProvider = null)
    {
        _revalidationService = revalidationService ?? throw new ArgumentNullException(nameof(revalidationService));
        _utcNowProvider = utcNowProvider ?? (() => DateTimeOffset.UtcNow);
    }

    public Task<CleanupPlan> CreatePlanAsync(
        ScanResult scanResult,
        IReadOnlyCollection<string> selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(policy);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.Run(
            () => CreatePlanInternal(scanResult, selectedCandidateIds, policy, cancellationToken),
            cancellationToken);
    }

    private CleanupPlan CreatePlanInternal(
        ScanResult? scanResult,
        IReadOnlyCollection<string>? selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken)
    {
        DateTimeOffset nowUtc = _utcNowProvider().ToUniversalTime();
        var warnings = new List<string>();

        if (scanResult is null || scanResult.Status is ScanStatus.Cancelled or ScanStatus.Failed)
        {
            return BuildEmptyPlan(
                scanResult,
                nowUtc,
                policy,
                CleanupPlanStatus.InvalidScan,
                ["Cleanup cannot be planned from a cancelled, failed, or missing scan result. Please run a new scan."]);
        }

        // Enforce scan freshness (default 30 minutes)
        if ((nowUtc - scanResult.CompletedAtUtc) > policy.MaximumScanAge)
        {
            return BuildEmptyPlan(
                scanResult,
                nowUtc,
                policy,
                CleanupPlanStatus.StaleScan,
                [$"Scan result is older than {(int)policy.MaximumScanAge.TotalMinutes} minutes. Please run a fresh scan before cleaning."]);
        }

        if (selectedCandidateIds is null || selectedCandidateIds.Count == 0)
        {
            return BuildEmptyPlan(
                scanResult,
                nowUtc,
                policy,
                CleanupPlanStatus.EmptySelection,
                ["No candidate files were selected for cleanup."]);
        }

        if (scanResult.WasPartial)
        {
            warnings.Add("Source scan was partial. Only explicitly selected candidates with complete metadata and valid identities are evaluated; uninspected locations are never treated as safe.");
        }

        Dictionary<string, CleanupCandidate> candidatesById = scanResult.Candidates
            .GroupBy(c => c.CandidateId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        // Fallback lookup of evaluated target roots by (DriveId, Category) when a candidate has an empty root.
        Dictionary<(string DriveId, CleanupCategory Category), string> rootsByDriveCategory = scanResult.EvaluatedTargets
            .Where(t => t.IsAvailable && !string.IsNullOrWhiteSpace(t.RootPath))
            .GroupBy(t => (t.DriveId, t.Category))
            .ToDictionary(g => g.Key, g => g.First().RootPath);

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var planItems = new List<CleanupPlanItem>(selectedCandidateIds.Count);
        var affectedDrives = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var affectedCategories = new HashSet<CleanupCategory>();
        int duplicateCount = 0;

        foreach (string rawId in selectedCandidateIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(rawId))
            {
                continue;
            }

            if (!seenIds.Add(rawId))
            {
                duplicateCount++;
                continue;
            }

            if (!candidatesById.TryGetValue(rawId, out CleanupCandidate? candidate))
            {
                warnings.Add($"Selected candidate '{rawId}' was not found in the active scan session and was skipped.");
                continue;
            }

            string approvedRoot = candidate.ApprovedRootPath;
            if (string.IsNullOrWhiteSpace(approvedRoot) &&
                rootsByDriveCategory.TryGetValue((candidate.DriveId, candidate.Category), out string? fallbackRoot))
            {
                approvedRoot = fallbackRoot;
            }

            FileRevalidationOutcome validation = _revalidationService.RevalidateCandidate(
                candidate,
                approvedRoot,
                policy,
                nowUtc);

            var planItem = new CleanupPlanItem(
                candidateId: candidate.CandidateId,
                filePath: candidate.FilePath,
                fileName: candidate.FileName,
                approvedRootPath: approvedRoot,
                driveId: candidate.DriveId,
                category: candidate.Category,
                originalSizeBytes: candidate.SizeBytes,
                originalLastWriteTimeUtc: candidate.LastModifiedUtc,
                originalAttributes: candidate.FileAttributes,
                originalFileIdentity: candidate.FileIdentity,
                currentFileIdentity: validation.CurrentIdentity,
                eligibilityStatus: validation.Status,
                rejectionReason: validation.Reason);

            planItems.Add(planItem);

            if (planItem.IsEligible)
            {
                if (!string.IsNullOrWhiteSpace(planItem.DriveId))
                {
                    affectedDrives.Add(planItem.DriveId);
                }

                affectedCategories.Add(planItem.Category);
            }
        }

        if (duplicateCount > 0)
        {
            warnings.Add($"{duplicateCount} duplicate candidate selection {(duplicateCount == 1 ? "entry was" : "entries were")} ignored.");
        }

        int eligibleCount = planItems.Count(i => i.IsEligible);
        int rejectedCount = planItems.Count - eligibleCount;

        if (rejectedCount > 0)
        {
            warnings.Add($"{rejectedCount:N0} selected {(rejectedCount == 1 ? "file was" : "files were")} rejected during pre-cleanup revalidation and will not be deleted.");
        }

        CleanupPlanStatus finalStatus = eligibleCount == 0
            ? CleanupPlanStatus.NoEligibleItems
            : warnings.Count > 0 ? CleanupPlanStatus.ReadyWithWarnings : CleanupPlanStatus.Ready;

        return new CleanupPlan(
            planId: Guid.NewGuid().ToString("N"),
            sourceScanSessionId: scanResult.ScanSessionId,
            createdAtUtc: nowUtc,
            sourceScanCompletedAtUtc: scanResult.CompletedAtUtc,
            selectedDriveIds: affectedDrives.OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray(),
            selectedCategories: affectedCategories.OrderBy(c => c).ToArray(),
            requestedCandidateCount: seenIds.Count,
            minimumFileAgeDays: policy.EffectiveMinimumFileAgeDays,
            status: finalStatus,
            isSourceScanPartial: scanResult.WasPartial,
            planItems: planItems,
            warnings: warnings,
            policy: policy);
    }

    private static CleanupPlan BuildEmptyPlan(
        ScanResult? scanResult,
        DateTimeOffset nowUtc,
        CleanupPolicy policy,
        CleanupPlanStatus status,
        IReadOnlyList<string> warnings) =>
        new(
            planId: Guid.NewGuid().ToString("N"),
            sourceScanSessionId: scanResult?.ScanSessionId ?? string.Empty,
            createdAtUtc: nowUtc,
            sourceScanCompletedAtUtc: scanResult?.CompletedAtUtc ?? DateTimeOffset.MinValue,
            selectedDriveIds: Array.Empty<string>(),
            selectedCategories: Array.Empty<CleanupCategory>(),
            requestedCandidateCount: 0,
            minimumFileAgeDays: policy.EffectiveMinimumFileAgeDays,
            status: status,
            isSourceScanPartial: scanResult?.WasPartial ?? false,
            planItems: Array.Empty<CleanupPlanItem>(),
            warnings: warnings,
            policy: policy);
}
