using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Validated cleanup plan generated from a fresh Phase 3 scan session.
/// Requires explicit user confirmation (<see cref="MarkConfirmedByUser"/>) before
/// <see cref="Interfaces.ICleanupExecutor"/> will process any item.
/// </summary>
public sealed class CleanupPlan
{
    private readonly object _approvalLock = new();
    private bool _isConfirmedByUser;
    private DateTimeOffset? _confirmedAtUtc;

    public CleanupPlan(
        string planId,
        string sourceScanSessionId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset sourceScanCompletedAtUtc,
        IReadOnlyList<string> selectedDriveIds,
        IReadOnlyList<CleanupCategory> selectedCategories,
        int requestedCandidateCount,
        int minimumFileAgeDays,
        CleanupPlanStatus status,
        bool isSourceScanPartial,
        IReadOnlyList<CleanupPlanItem> planItems,
        IReadOnlyList<string> warnings,
        CleanupPolicy policy)
    {
        PlanId = string.IsNullOrWhiteSpace(planId) ? Guid.NewGuid().ToString("N") : planId.Trim();
        SourceScanSessionId = sourceScanSessionId ?? string.Empty;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
        SourceScanCompletedAtUtc = sourceScanCompletedAtUtc.ToUniversalTime();
        SelectedDriveIds = selectedDriveIds ?? Array.Empty<string>();
        SelectedCategories = selectedCategories ?? Array.Empty<CleanupCategory>();
        RequestedCandidateCount = Math.Max(0, requestedCandidateCount);
        MinimumFileAgeDays = Math.Max(CleanupPolicy.MinimumSafetyFloorAgeDays, minimumFileAgeDays);
        Status = status;
        IsSourceScanPartial = isSourceScanPartial;
        PlanItems = planItems ?? Array.Empty<CleanupPlanItem>();
        Warnings = warnings ?? Array.Empty<string>();
        Policy = policy ?? CleanupPolicy.SafeDefault;

        int eligible = 0;
        long bytes = 0L;
        foreach (CleanupPlanItem item in PlanItems)
        {
            if (item.IsEligible)
            {
                eligible++;
                bytes = checked(bytes + item.EstimatedCleanupBytes);
            }
        }

        EligibleCandidateCount = eligible;
        RejectedCandidateCount = PlanItems.Count - eligible;
        EstimatedCleanupBytes = bytes;
    }

    public string PlanId { get; }

    public string SourceScanSessionId { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset SourceScanCompletedAtUtc { get; }

    public IReadOnlyList<string> SelectedDriveIds { get; }

    public IReadOnlyList<CleanupCategory> SelectedCategories { get; }

    public int RequestedCandidateCount { get; }

    public int EligibleCandidateCount { get; }

    public int RejectedCandidateCount { get; }

    public long EstimatedCleanupBytes { get; }

    public int MinimumFileAgeDays { get; }

    public CleanupPlanStatus Status { get; }

    public bool IsSourceScanPartial { get; }

    public IReadOnlyList<CleanupPlanItem> PlanItems { get; }

    public IReadOnlyList<string> Warnings { get; }

    public CleanupPolicy Policy { get; }

    public bool CanExecute =>
        Status is CleanupPlanStatus.Ready or CleanupPlanStatus.ReadyWithWarnings
        && EligibleCandidateCount > 0;

    public bool IsConfirmedByUser
    {
        get { lock (_approvalLock) { return _isConfirmedByUser; } }
    }

    public DateTimeOffset? ConfirmedAtUtc
    {
        get { lock (_approvalLock) { return _confirmedAtUtc; } }
    }

    /// <summary>
    /// Records explicit interactive user confirmation from the WinUI confirmation dialog.
    /// Must never be called automatically without user approval.
    /// </summary>
    public void MarkConfirmedByUser(DateTimeOffset? confirmedAtUtc = null)
    {
        if (!CanExecute)
        {
            throw new InvalidOperationException("Cannot confirm a cleanup plan that is not eligible for execution.");
        }

        lock (_approvalLock)
        {
            _isConfirmedByUser = true;
            _confirmedAtUtc = (confirmedAtUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();
        }
    }
}
