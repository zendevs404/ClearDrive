using ClearDrive.Core.Models;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class ProtectedPathRulesTests
{
    [Theory]
    [InlineData(@"C:\Windows\System32")]
    [InlineData(@"C:\Windows\System32\drivers\etc")]
    [InlineData(@"C:\Windows\WinSxS")]
    [InlineData(@"C:\Windows\Installer")]
    [InlineData(@"C:\Windows\servicing\Packages")]
    [InlineData(@"C:\Program Files")]
    [InlineData(@"C:\Program Files (x86)\Common Files")]
    [InlineData(@"C:\Users\Alice\Documents\report.docx")]
    [InlineData(@"C:\Users\Alice\Downloads\archive.zip")]
    [InlineData(@"C:\Users\Alice\Desktop")]
    [InlineData(@"C:\Users\Alice\Pictures\photo.jpg")]
    [InlineData(@"C:\Users\Alice\AppData")]
    [InlineData(@"C:\Users\Alice\AppData\Local")]
    [InlineData(@"C:\Users\Alice\AppData\Roaming")]
    [InlineData(@"C:\")]
    [InlineData(@"C:\Users\Alice\AppData\Local\Temp\..\..\Documents")]
    public void IsProtectedLocation_ReturnsTrue_ForProtectedAndTraversalPaths(string path)
    {
        Assert.True(ProtectedPathRules.IsProtectedLocation(path));
    }

    [Theory]
    [InlineData(@"C:\Users\Alice\AppData\Local\Temp\build-cache.tmp")]
    [InlineData(@"C:\Windows\Temp\installer-log.tmp")]
    [InlineData(@"D:\Temp\render-preview.tmp")]
    public void IsProtectedLocation_ReturnsFalse_ForAllowableSubdirectories(string path)
    {
        Assert.False(ProtectedPathRules.IsProtectedLocation(path));
    }

    [Theory]
    [InlineData(@"C:\Temp\..\Windows\System32", true)]
    [InlineData(@"../secrets", true)]
    [InlineData(@"C:\Users\Alice\AppData\Local\Temp\file.tmp", false)]
    public void ContainsPathTraversal_DetectsParentDirectorySegments(string path, bool expected)
    {
        Assert.Equal(expected, ProtectedPathRules.ContainsPathTraversal(path));
    }
}
