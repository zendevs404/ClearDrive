using System.Globalization;
using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.App.Models;

/// <summary>
/// Formatted presentation projection of a Phase 3 <see cref="ScanResult"/>.
/// Uses accurate "Estimated Candidate Size" terminology and never claims exact disk recovery.
/// </summary>
public sealed class ScanResultViewModel
{
    public ScanResultViewModel(ScanResult result)
    {
        Result = result ?? throw new ArgumentNullException(nameof(result));
        Summary = result.ToSummary();
    }

    public ScanResult Result { get; }

    public ScanSummary Summary { get; }

    public string StatusLabel =>
        Result.Status switch
        {
            ScanStatus.Completed => "Scan Completed",
            ScanStatus.CompletedWithWarnings => "Completed with Warnings",
            ScanStatus.Partial => "Partial Scan",
            ScanStatus.Cancelled => "Scan Cancelled (Partial)",
            ScanStatus.Failed => "Scan Failed",
            _ => "Scan Complete"
        };

    public StatusBadgeTone StatusTone =>
        Result.Status switch
        {
            ScanStatus.Completed => StatusBadgeTone.Success,
            ScanStatus.CompletedWithWarnings => StatusBadgeTone.Warning,
            ScanStatus.Partial => StatusBadgeTone.Warning,
            ScanStatus.Cancelled => StatusBadgeTone.Neutral,
            ScanStatus.Failed => StatusBadgeTone.Error,
            _ => StatusBadgeTone.Neutral
        };

    public string FilesInspectedText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.TotalFilesInspected);

    public string CandidatesFoundText => string.Format(CultureInfo.InvariantCulture, "{0:N0}", Result.TotalCandidatesFound);

    public string EstimatedCandidateSizeText => ByteSizeFormatter.Format(Result.TotalCandidateBytes);

    public string ScannedDrivesText =>
        Summary.ScannedDriveCount == 1
            ? "1 Drive Selected"
            : $"{Summary.ScannedDriveCount} Drives Selected";

    public string ScannedCategoriesText =>
        Summary.ScannedCategoryCount == 1
            ? "1 Category Scanned"
            : $"{Summary.ScannedCategoryCount} Categories Scanned";

    public string DurationText =>
        Result.Duration.TotalSeconds < 1d
            ? string.Format(CultureInfo.InvariantCulture, "{0:0} ms", Result.Duration.TotalMilliseconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} s", Result.Duration.TotalSeconds);

    public string CompletedTimestampText =>
        $"Last scan: {Result.CompletedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";

    public string SkippedSummaryText =>
        $"{Result.TotalSkippedFiles:N0} files skipped • {Result.TotalSkippedDirectories:N0} dirs skipped • {Result.TotalReparsePointsSkipped:N0} links skipped";

    public bool HasWarnings => Result.Warnings.Count > 0;

    public string WarningsSummaryText =>
        Result.Warnings.Count == 0
            ? string.Empty
            : string.Join("  •  ", Result.Warnings.Take(3));
}
