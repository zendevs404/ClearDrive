using System.Globalization;
using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.App.Models;

public sealed class CleanupFileResultItemViewModel
{
    public CleanupFileResultItemViewModel(CleanupFileResult result, string categoryDisplayName)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
        CategoryDisplayName = categoryDisplayName;
    }

    public CleanupFileResult Result { get; }

    public string FileName => Result.FileName;

    public string FullPath => Result.FilePath;

    public string ShortPath => CleanupCandidateItemViewModel.ShortenPath(Result.FilePath, 54);

    public string DriveId => Result.DriveId;

    public string CategoryDisplayName { get; }

    public string SizeText => ByteSizeFormatter.Format(Result.OriginalSizeBytes);

    public string Reason => Result.Reason;

    public string StatusLabel =>
        Result.Status switch
        {
            CleanupItemStatus.Deleted => "Deleted",
            CleanupItemStatus.PendingRemoval => "Pending Removal",
            CleanupItemStatus.ChangedSinceScan => "Changed",
            CleanupItemStatus.NoLongerExists => "Missing",
            CleanupItemStatus.NotProcessed => "Not Processed",
            CleanupItemStatus.AccessDenied => "Access Denied",
            CleanupItemStatus.FileInUse => "File In Use",
            CleanupItemStatus.Failed => "Failed",
            _ => "Skipped"
        };

    public StatusBadgeTone StatusTone =>
        Result.Status switch
        {
            CleanupItemStatus.Deleted => StatusBadgeTone.Success,
            CleanupItemStatus.PendingRemoval => StatusBadgeTone.Accent,
            CleanupItemStatus.Failed => StatusBadgeTone.Error,
            CleanupItemStatus.NotProcessed => StatusBadgeTone.Neutral,
            _ => StatusBadgeTone.Warning
        };
}

/// <summary>
/// Presentation projection of an audited Phase 4 <see cref="CleanupResult"/>.
/// Explicitly distinguishes logical deleted bytes, pending removal bytes, and observed free-space delta.
/// </summary>
public sealed class CleanupResultViewModel
{
    public CleanupResultViewModel(CleanupResult result)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
    }

    public CleanupResult Result { get; }

    public string StatusLabel =>
        Result.Status switch
        {
            CleanupOperationStatus.Success => "Cleanup Completed",
            CleanupOperationStatus.PartiallyCompleted => "Partially Completed",
            CleanupOperationStatus.Cancelled => "Cleanup Cancelled",
            CleanupOperationStatus.Skipped => "No Files Deleted (Skipped)",
            CleanupOperationStatus.Failed => "Cleanup Failed",
            _ => "Cleanup Finished"
        };

    public StatusBadgeTone StatusTone =>
        Result.Status switch
        {
            CleanupOperationStatus.Success => StatusBadgeTone.Success,
            CleanupOperationStatus.PartiallyCompleted => StatusBadgeTone.Warning,
            CleanupOperationStatus.Cancelled => StatusBadgeTone.Neutral,
            CleanupOperationStatus.Skipped => StatusBadgeTone.Warning,
            CleanupOperationStatus.Failed => StatusBadgeTone.Error,
            _ => StatusBadgeTone.Neutral
        };

    public string CompletedTimestampText =>
        $"Completed {Result.CompletedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";

    public string FilesProcessedText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.ProcessedCount);

    public string DeletedCountText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.SuccessfullyDeletedCount);

    public string SkippedCountText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.SkippedCount);

    public string FailedCountText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.FailedCount);

    public string PendingRemovalCountText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.PendingRemovalCount);

    public string LogicalDeletedBytesText => ByteSizeFormatter.Format(Result.TotalDeletedBytes);

    public string PendingRemovalBytesText => ByteSizeFormatter.Format(Result.TotalPendingRemovalBytes);

    public string ObservedFreeSpaceChangeText
    {
        get
        {
            if (!Result.ObservedFreeSpaceChangeBytes.HasValue)
            {
                return "Not measured";
            }

            long delta = Result.ObservedFreeSpaceChangeBytes.Value;
            if (delta == 0L)
            {
                return "0 B";
            }

            string formatted = ByteSizeFormatter.Format(Math.Abs(delta));
            return delta > 0L ? $"+{formatted}" : $"-{formatted}";
        }
    }

    public string DurationText =>
        Result.Duration.TotalSeconds < 1d
            ? string.Format(CultureInfo.InvariantCulture, "{0:0} ms", Result.Duration.TotalMilliseconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} s", Result.Duration.TotalSeconds);

    public bool HasWarnings => Result.Warnings.Count > 0;

    public string WarningsText => string.Join("  •  ", Result.Warnings.Take(3));
}
