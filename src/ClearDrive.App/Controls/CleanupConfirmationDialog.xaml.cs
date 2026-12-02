using System.Globalization;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

/// <summary>
/// Explicit interactive WinUI 3 confirmation dialog summarizing the validated <see cref="CleanupPlan"/>
/// before any file deletion may occur. Defaults focus to Cancel so accidental Enter never deletes files.
/// </summary>
public sealed partial class CleanupConfirmationDialog : ContentDialog
{
    public CleanupConfirmationDialog(CleanupPlan plan, ICleanupCategoryCatalog categoryCatalog)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(categoryCatalog);

        EligibleFilesHeadline = string.Format(
            CultureInfo.InvariantCulture,
            "{0:N0} selected {1}",
            plan.EligibleCandidateCount,
            plan.EligibleCandidateCount == 1 ? "file" : "files");

        EstimatedLogicalSizeLine = $"Estimated logical file size: {ByteSizeFormatter.Format(plan.EstimatedCleanupBytes)}";
        AffectedVolumesText = plan.SelectedDriveIds.Count == 0
            ? "None"
            : string.Join(", ", plan.SelectedDriveIds);

        CategoriesText = plan.SelectedCategories.Count == 0
            ? "None"
            : string.Join(", ", plan.SelectedCategories.Select(c => categoryCatalog.GetCategory(c).Title));

        MinimumAgeText = $"{plan.MinimumFileAgeDays} days";
        PartialScanWarningVisibility = plan.IsSourceScanPartial ? Visibility.Visible : Visibility.Collapsed;

        InitializeComponent();
    }

    public string EligibleFilesHeadline { get; }

    public string EstimatedLogicalSizeLine { get; }

    public string AffectedVolumesText { get; }

    public string CategoriesText { get; }

    public string MinimumAgeText { get; }

    public Visibility PartialScanWarningVisibility { get; }
}
