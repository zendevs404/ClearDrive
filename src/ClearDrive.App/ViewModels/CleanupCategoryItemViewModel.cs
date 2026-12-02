using ClearDrive.App.Controls;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.ViewModels;

/// <summary>
/// Observable presentation model for a single cleanup category card on Dashboard and Cleanup pages.
/// </summary>
public sealed partial class CleanupCategoryItemViewModel : ObservableObject
{
    public CleanupCategoryItemViewModel(CleanupCategoryDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        Category = descriptor.Category;
        Title = descriptor.Title;
        Description = descriptor.ShortDescription;
        SafetyGuidance = descriptor.SafetyGuidance;
        IconGlyph = descriptor.IconGlyph;
        PlannedPhase = descriptor.PlannedPhase;
        IsSelected = descriptor.DefaultSelected;
        EstimatedSizeText = "Not scanned yet";
        StatusText = "Awaiting Scan";
        StatusTone = StatusBadgeTone.Neutral;
    }

    public CleanupCategory Category { get; }

    public string Title { get; }

    public string Description { get; }

    public string SafetyGuidance { get; }

    public string IconGlyph { get; }

    public string PlannedPhase { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial string EstimatedSizeText { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; }

    [ObservableProperty]
    public partial StatusBadgeTone StatusTone { get; set; }
}
