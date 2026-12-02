using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.App.Models;

/// <summary>
/// Presentation row for an evaluated item inside a Phase 4 <see cref="CleanupPlan"/>.
/// </summary>
public sealed class CleanupPlanItemViewModel
{
    public CleanupPlanItemViewModel(CleanupPlanItem item, string categoryDisplayName)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
        CategoryDisplayName = categoryDisplayName;
    }

    public CleanupPlanItem Item { get; }

    public string FileName => Item.FileName;

    public string FullPath => Item.FilePath;

    public string ShortPath => CleanupCandidateItemViewModel.ShortenPath(Item.FilePath, 60);

    public string DriveId => Item.DriveId;

    public string CategoryDisplayName { get; }

    public string SizeText => ByteSizeFormatter.Format(Item.OriginalSizeBytes);

    public bool IsEligible => Item.IsEligible;

    public string StatusLabel =>
        Item.EligibilityStatus switch
        {
            CleanupItemStatus.Eligible => "Eligible",
            CleanupItemStatus.UnsupportedCategory => "Scan-Only (Phase 5)",
            CleanupItemStatus.ChangedSinceScan => "Changed Since Scan",
            CleanupItemStatus.NoLongerExists => "Missing",
            CleanupItemStatus.ReadOnlyOrSystemFile => "Read-Only / System",
            CleanupItemStatus.ReparsePointDetected => "Reparse Point",
            CleanupItemStatus.ProtectedLocation => "Protected Path",
            CleanupItemStatus.TooRecent => "Too Recent (< 7d)",
            CleanupItemStatus.InvalidIdentity => "Unverified Identity",
            CleanupItemStatus.AccessDenied => "Access Denied",
            CleanupItemStatus.FileInUse => "In Use",
            _ => "Rejected"
        };

    public StatusBadgeTone StatusTone =>
        Item.IsEligible
            ? StatusBadgeTone.Success
            : Item.EligibilityStatus == CleanupItemStatus.UnsupportedCategory
                ? StatusBadgeTone.Neutral
                : StatusBadgeTone.Warning;

    public string ReasonText =>
        Item.IsEligible
            ? $"Verified identity ({Item.CurrentFileIdentity?.ToShortDisplayString() ?? "OK"}) — ready for confirmed deletion."
            : Item.RejectionReason ?? "Rejected during safety revalidation.";
}
