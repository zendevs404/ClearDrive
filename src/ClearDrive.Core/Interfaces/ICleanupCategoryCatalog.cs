using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Provides authoritative metadata and safety guidance for all supported cleanup categories.
/// </summary>
public interface ICleanupCategoryCatalog
{
    IReadOnlyList<CleanupCategoryDescriptor> GetAllCategories();

    IReadOnlyList<CleanupCategoryDescriptor> GetDashboardCategories();

    CleanupCategoryDescriptor GetCategory(CleanupCategory category);
}
