using ClearDrive.Core.Enums;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class CleanupCategoryTests
{
    [Fact]
    public void CleanupCategory_ContainsExactlyTheEightRequiredCategories()
    {
        CleanupCategory[] categories = Enum.GetValues<CleanupCategory>();

        Assert.Equal(8, categories.Length);
        Assert.Contains(CleanupCategory.UserTemporaryFiles, categories);
        Assert.Contains(CleanupCategory.WindowsTemporaryFiles, categories);
        Assert.Contains(CleanupCategory.RecycleBin, categories);
        Assert.Contains(CleanupCategory.ThumbnailCache, categories);
        Assert.Contains(CleanupCategory.ShaderCache, categories);
        Assert.Contains(CleanupCategory.ApplicationCache, categories);
        Assert.Contains(CleanupCategory.CrashDumps, categories);
        Assert.Contains(CleanupCategory.ErrorReports, categories);
    }
}
