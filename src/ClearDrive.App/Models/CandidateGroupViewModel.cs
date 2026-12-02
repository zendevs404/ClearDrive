using System.Collections.ObjectModel;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.Models;

/// <summary>
/// Expandable Drive + Category summary group displayed in the Cleanup review panel.
/// </summary>
public sealed partial class CandidateGroupViewModel : ObservableObject
{
    public CandidateGroupViewModel(
        string driveId,
        CleanupCategory category,
        string categoryDisplayName,
        IEnumerable<CleanupCandidateItemViewModel> items)
    {
        DriveId = driveId;
        Category = category;
        CategoryDisplayName = categoryDisplayName;
        Items = new ObservableCollection<CleanupCandidateItemViewModel>(items);
        IsExpanded = true;

        long bytes = 0L;
        foreach (CleanupCandidateItemViewModel item in Items)
        {
            bytes = checked(bytes + item.SizeBytes);
        }

        CandidateCount = Items.Count;
        EstimatedBytes = bytes;
    }

    public string DriveId { get; }

    public CleanupCategory Category { get; }

    public string CategoryDisplayName { get; }

    public ObservableCollection<CleanupCandidateItemViewModel> Items { get; }

    public int CandidateCount { get; }

    public long EstimatedBytes { get; }

    public string GroupHeaderTitle => $"{DriveId}  •  {CategoryDisplayName}";

    public string GroupSummaryText =>
        $"{CandidateCount:N0} {(CandidateCount == 1 ? "candidate" : "candidates")} • {ByteSizeFormatter.Format(EstimatedBytes)} estimated";

    [ObservableProperty]
    public partial bool IsExpanded { get; set; }
}
