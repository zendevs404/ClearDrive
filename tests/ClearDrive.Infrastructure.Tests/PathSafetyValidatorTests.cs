using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Security;
using ClearDrive.Infrastructure.Cleanup.Targets;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class PathSafetyValidatorTests : IDisposable
{
    private readonly string _sandboxRoot;
    private readonly PathSafetyValidator _validator = new();

    public PathSafetyValidatorTests()
    {
        _sandboxRoot = Path.Combine(Path.GetTempPath(), $"ClearDrive_PathSafety_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sandboxRoot);
    }

    [Fact]
    public void ValidateTargetRoot_AcceptsValidExistingDirectory()
    {
        string approved = Path.Combine(_sandboxRoot, "ApprovedTemp");
        Directory.CreateDirectory(approved);

        var result = _validator.ValidateTargetRoot(approved);

        Assert.True(result.IsValid);
        Assert.Equal(CleanupTargetStatus.Available, result.FailureStatus);
    }

    [Fact]
    public void ValidateTargetRoot_RejectsVolumeRootAndProtectedLocations()
    {
        string volumeRoot = Path.GetPathRoot(_sandboxRoot) ?? @"C:\";
        Assert.False(_validator.ValidateTargetRoot(volumeRoot).IsValid);
        Assert.False(_validator.ValidateTargetRoot(@"C:\Windows\System32").IsValid);
        Assert.False(_validator.ValidateTargetRoot(@"C:\Users\Demo\Documents").IsValid);
        Assert.False(_validator.ValidateTargetRoot(@"C:\Users\Demo\AppData").IsValid);
    }

    [Fact]
    public void ValidateChildEntry_AcceptsInsideRoot_AndRejectsOutsidePrefixCollisionAndTraversal()
    {
        string approvedRoot = Path.Combine(_sandboxRoot, "Temp");
        string siblingCollision = Path.Combine(_sandboxRoot, "Temp2");
        Directory.CreateDirectory(approvedRoot);
        Directory.CreateDirectory(siblingCollision);

        string insideFile = Path.Combine(approvedRoot, "valid.tmp");
        string siblingFile = Path.Combine(siblingCollision, "outside.tmp");
        string traversalPath = Path.Combine(approvedRoot, "..", "Temp2", "outside.tmp");

        File.WriteAllText(insideFile, "ok");
        File.WriteAllText(siblingFile, "nope");

        Assert.True(_validator.ValidateChildEntry(approvedRoot, insideFile, isDirectory: false).IsSafe);
        Assert.False(_validator.ValidateChildEntry(approvedRoot, siblingFile, isDirectory: false).IsSafe);
        Assert.False(_validator.ValidateChildEntry(approvedRoot, traversalPath, isDirectory: false).IsSafe);
    }

    [Fact]
    public void ValidateTargetRoot_AndChildEntry_RejectSymbolicLinks_WhenSupported()
    {
        string approvedRoot = Path.Combine(_sandboxRoot, "Root");
        string outsideDir = Path.Combine(_sandboxRoot, "OutsideSecret");
        Directory.CreateDirectory(approvedRoot);
        Directory.CreateDirectory(outsideDir);

        string outsideFile = Path.Combine(outsideDir, "secret.txt");
        File.WriteAllText(outsideFile, "sensitive");

        string dirLink = Path.Combine(approvedRoot, "LinkedDir");
        string fileLink = Path.Combine(approvedRoot, "linked.tmp");

        bool createdLinks = TryCreateSymbolicLink(dirLink, outsideDir, isDirectory: true)
            && TryCreateSymbolicLink(fileLink, outsideFile, isDirectory: false);

        if (!createdLinks)
        {
            // Skip symlink creation assertion gracefully if current OS/user lacks symlink privileges.
            return;
        }

        Assert.True(_validator.IsReparsePoint(dirLink));
        Assert.Equal(CleanupTargetStatus.RejectedReparsePoint, _validator.ValidateTargetRoot(dirLink).FailureStatus);
        Assert.Equal(CleanupSkipReason.ReparsePointOrSymlink, _validator.ValidateChildEntry(approvedRoot, dirLink, isDirectory: true).SkipReason);
        Assert.Equal(CleanupSkipReason.ReparsePointOrSymlink, _validator.ValidateChildEntry(approvedRoot, fileLink, isDirectory: false).SkipReason);
    }

    [Fact]
    public void CleanupTargetRegistry_DeduplicatesIdenticalCanonicalTargetPaths()
    {
        string sharedDir = Path.Combine(_sandboxRoot, "SharedTemp");
        Directory.CreateDirectory(sharedDir);

        var providerA = new UserTempTargetProvider(_validator, () => sharedDir);
        var providerB = new ApplicationCacheTargetProvider(
            _validator,
            [new RegisteredApplicationCacheTarget("dup-cache", "Dup", "Dup", () => sharedDir + Path.DirectorySeparatorChar)]);

        var registry = new CleanupTargetRegistry([providerA, providerB]);
        string driveId = _validator.TryExtractDriveId(Path.GetFullPath(sharedDir));

        var request = new ScanRequest
        {
            SelectedDriveIds = [driveId],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles, CleanupCategory.ApplicationCache],
            MinimumFileAgeDays = 7
        };

        IReadOnlyList<CleanupTarget> targets = registry.ResolveForRequest(request);
        Assert.Single(targets.Where(t => t.IsAvailable));
    }

    private static bool TryCreateSymbolicLink(string linkPath, string targetPath, bool isDirectory)
    {
        try
        {
            if (isDirectory)
            {
                Directory.CreateSymbolicLink(linkPath, targetPath);
            }
            else
            {
                File.CreateSymbolicLink(linkPath, targetPath);
            }

            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_sandboxRoot))
        {
            Directory.Delete(_sandboxRoot, recursive: true);
        }
    }
}
