using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup;

/// <summary>
/// Provides the authoritative catalog of ClearDrive's eight planned cleanup categories,
/// including safety notes, icon glyphs, and roadmap phase availability.
/// </summary>
public sealed class CleanupCategoryCatalog : ICleanupCategoryCatalog
{
    private static readonly IReadOnlyList<CleanupCategoryDescriptor> Categories =
    [
        new(
            CleanupCategory.UserTemporaryFiles,
            "User Temporary Files",
            "Transient scratch files inside the active user's validated %TEMP% directory.",
            "Allowlisted to %TEMP% only; enforces age threshold, canonical containment, and reparse-point skipping.",
            "\uE8B7",
            "Scan Ready",
            DefaultSelected: true,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.WindowsTemporaryFiles,
            "Windows Temporary Files",
            "Approved operating system temporary artifacts inside <Windows>\\Temp.",
            "Skips inaccessible entries without elevating privileges; excludes System32, WinSxS, and Installer.",
            "\uE770",
            "Scan Ready",
            DefaultSelected: true,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.CrashDumps,
            "User Crash Dumps",
            "Diagnostic .dmp artifacts in the current user's LocalApplicationData\\CrashDumps folder.",
            "Restricted strictly to current user's CrashDumps directory; never scans WER or ProgramData.",
            "\uE9D9",
            "Scan Ready",
            DefaultSelected: true,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.ThumbnailCache,
            "Thumbnail Cache",
            "Windows Explorer thumbnail database files (thumbcache_*.db only).",
            "Strictly matches thumbcache_*.db; excludes icon caches and unrelated Explorer files.",
            "\uEB9F",
            "Scan Ready",
            DefaultSelected: true,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.ShaderCache,
            "DirectX Shader Cache",
            "Compiled DirectX graphics pipeline caches inside LocalApplicationData\\D3DSCache.",
            "Validated before scanning; reports unavailable honestly if absent on this installation.",
            "\uE7F4",
            "Scan Ready",
            DefaultSelected: true,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.ApplicationCache,
            "Application Cache",
            "Extensible registry for explicitly reviewed application-specific temporary caches.",
            "Allowlist-only; never scans browser profiles, cookies, credentials, or entire AppData roots.",
            "\uE74C",
            "Extensible",
            DefaultSelected: false,
            FeaturedOnDashboard: true),

        new(
            CleanupCategory.RecycleBin,
            "Recycle Bin",
            "Previously deleted items staged in per-volume Recycle Bin containers.",
            "Recycle Bin scanning and confirmed emptying are scheduled for Phase 5.",
            "\uE74D",
            "Phase 5",
            DefaultSelected: false,
            FeaturedOnDashboard: false),

        new(
            CleanupCategory.ErrorReports,
            "Error Reports",
            "Archived Windows Error Reporting diagnostic bundles no longer required.",
            "Error Reports scanning and cleanup are scheduled for Phase 5.",
            "\uE7BA",
            "Phase 5",
            DefaultSelected: false,
            FeaturedOnDashboard: false)
    ];

    public IReadOnlyList<CleanupCategoryDescriptor> GetAllCategories() => Categories;

    public IReadOnlyList<CleanupCategoryDescriptor> GetDashboardCategories() =>
        Categories.Where(c => c.FeaturedOnDashboard).ToArray();

    public CleanupCategoryDescriptor GetCategory(CleanupCategory category) =>
        Categories.First(c => c.Category == category);
}
