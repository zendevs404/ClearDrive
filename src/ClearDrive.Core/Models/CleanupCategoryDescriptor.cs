using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Describes metadata, user-facing guidance, and safety boundaries for a cleanup category.
/// </summary>
public sealed record CleanupCategoryDescriptor(
    CleanupCategory Category,
    string Title,
    string ShortDescription,
    string SafetyGuidance,
    string IconGlyph,
    string PlannedPhase,
    bool DefaultSelected,
    bool FeaturedOnDashboard);
