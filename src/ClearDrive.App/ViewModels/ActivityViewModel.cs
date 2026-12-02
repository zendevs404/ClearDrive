using System.Collections.ObjectModel;
using ClearDrive.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.ViewModels;

public sealed record ActivityEntryPreview(
    DateTimeOffset TimestampLocal,
    string DriveId,
    string CategoryTitle,
    string RecoveredSizeText,
    CleanupOperationStatus Status);

public sealed partial class ActivityViewModel : ObservableObject
{
    public ActivityViewModel()
    {
        Entries = new ObservableCollection<ActivityEntryPreview>();
        EmptyStateTitle = "No cleanup activity recorded yet";
        EmptyStateDescription =
            "Every future scan and user-confirmed cleanup run will be logged here with timestamp, drive volume, cleanup category, recovered storage, and per-operation outcome status (Phase 7).";
        TotalRecoveredSummary = "0 B";
        TotalOperationsSummary = "0 runs";
    }

    public ObservableCollection<ActivityEntryPreview> Entries { get; }

    public bool HasEntries => Entries.Count > 0;

    [ObservableProperty]
    public partial string EmptyStateTitle { get; set; }

    [ObservableProperty]
    public partial string EmptyStateDescription { get; set; }

    [ObservableProperty]
    public partial string TotalRecoveredSummary { get; set; }

    [ObservableProperty]
    public partial string TotalOperationsSummary { get; set; }
}
