using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Scanning;
using ClearDrive.Infrastructure.Cleanup.Security;
using ClearDrive.Infrastructure.Cleanup.Targets;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class TemporaryFileScannerTests : IDisposable
{
    private readonly string _sandboxRoot;
    private readonly PathSafetyValidator _validator = new();
    private readonly DateTimeOffset _nowUtc = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public TemporaryFileScannerTests()
    {
        _sandboxRoot = Path.Combine(Path.GetTempPath(), $"ClearDrive_ScannerTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sandboxRoot);
    }

    [Fact]
    public async Task ScanAsync_FindsOnlyEligibleOldFiles_SkipsRecentAndLinks_AndLeavesAllFilesUnchanged()
    {
        string tempTarget = Path.Combine(_sandboxRoot, "ApprovedTemp");
        string nestedDir = Path.Combine(tempTarget, "Nested");
        string emptyDir = Path.Combine(tempTarget, "EmptyFolder");
        string outsideDir = Path.Combine(_sandboxRoot, "OutsideProtected");

        Directory.CreateDirectory(nestedDir);
        Directory.CreateDirectory(emptyDir);
        Directory.CreateDirectory(outsideDir);

        string oldRootFile = CreateFileWithAge(Path.Combine(tempTarget, "old-root.tmp"), "old-root-payload", _nowUtc.AddDays(-10));
        string recentFile = CreateFileWithAge(Path.Combine(tempTarget, "recent.tmp"), "fresh-payload", _nowUtc.AddDays(-2));
        string nestedOldFile = CreateFileWithAge(Path.Combine(nestedDir, "nested-old.log"), "nested-log-payload-1234", _nowUtc.AddDays(-14));
        string outsideOldFile = CreateFileWithAge(Path.Combine(outsideDir, "outside-old.tmp"), "must-never-scan", _nowUtc.AddDays(-30));

        // Attempt creating a symbolic link inside tempTarget pointing to outsideDir (skipped safely when OS supports symlinks).
        string linkedDir = Path.Combine(tempTarget, "LinkToOutside");
        bool hasSymlink = TryCreateDirectorySymlink(linkedDir, outsideDir);

        // Snapshot exact file bytes & timestamps before scanning for strict read-only verification.
        Dictionary<string, (byte[] Bytes, DateTime LastWriteUtc)> beforeState = SnapshotFiles(
            oldRootFile, recentFile, nestedOldFile, outsideOldFile);

        TemporaryFileScanner scanner = CreateScanner(tempTarget, out string driveId);
        var request = new ScanRequest
        {
            SelectedDriveIds = [driveId],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles],
            MinimumFileAgeDays = 7
        };

        ScanResult result = await scanner.ScanAsync(request);

        Assert.Equal(2, result.TotalCandidatesFound);
        Assert.Contains(result.Candidates, c => c.FilePath.Equals(Path.GetFullPath(oldRootFile), StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.Candidates, c => c.FilePath.Equals(Path.GetFullPath(nestedOldFile), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(result.Candidates, c => c.FilePath.Equals(Path.GetFullPath(recentFile), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(result.Candidates, c => c.FilePath.Equals(Path.GetFullPath(outsideOldFile), StringComparison.OrdinalIgnoreCase));

        long expectedBytes = new FileInfo(oldRootFile).Length + new FileInfo(nestedOldFile).Length;
        Assert.Equal(expectedBytes, result.TotalCandidateBytes);

        if (hasSymlink)
        {
            Assert.True(result.TotalReparsePointsSkipped >= 1);
            Assert.Equal(ScanStatus.CompletedWithWarnings, result.Status);
        }
        else
        {
            Assert.Equal(ScanStatus.Completed, result.Status);
        }

        // Verify strict read-only invariant: every file's content and timestamp remain untouched.
        foreach ((string path, (byte[] expectedContent, DateTime expectedWriteUtc)) in beforeState)
        {
            Assert.True(File.Exists(path));
            Assert.Equal(expectedContent, File.ReadAllBytes(path));
            Assert.Equal(expectedWriteUtc, File.GetLastWriteTimeUtc(path));
        }
    }

    [Fact]
    public async Task ScanAsync_EnforcesCandidateLimit_AndMarksResultPartial()
    {
        string tempTarget = Path.Combine(_sandboxRoot, "LimitTemp");
        Directory.CreateDirectory(tempTarget);

        for (int i = 0; i < 5; i++)
        {
            CreateFileWithAge(Path.Combine(tempTarget, $"old-{i}.tmp"), $"data-{i}", _nowUtc.AddDays(-12));
        }

        TemporaryFileScanner scanner = CreateScanner(tempTarget, out string driveId);
        var request = new ScanRequest
        {
            SelectedDriveIds = [driveId],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles],
            MinimumFileAgeDays = 7,
            MaximumCandidateCount = 2
        };

        ScanResult result = await scanner.ScanAsync(request);

        Assert.Equal(2, result.TotalCandidatesFound);
        Assert.True(result.WasPartial);
        Assert.True(result.ReachedCandidateLimit);
        Assert.Equal(ScanStatus.Partial, result.Status);
        Assert.Contains(result.Warnings, w => w.Contains("limit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ScanAsync_WhenCancelled_ReturnsCancelledPartialResult()
    {
        string tempTarget = Path.Combine(_sandboxRoot, "CancelTemp");
        Directory.CreateDirectory(tempTarget);
        CreateFileWithAge(Path.Combine(tempTarget, "old.tmp"), "payload", _nowUtc.AddDays(-10));

        TemporaryFileScanner scanner = CreateScanner(tempTarget, out string driveId);
        var request = new ScanRequest
        {
            SelectedDriveIds = [driveId],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles],
            MinimumFileAgeDays = 7
        };

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        ScanResult result = await scanner.ScanAsync(request, cancellationToken: cts.Token);

        Assert.True(result.WasCancelled);
        Assert.True(result.WasPartial);
        Assert.Equal(ScanStatus.Cancelled, result.Status);
    }

    [Fact]
    public async Task ScanAsync_OffDriveSelection_ReportsNoSupportedLocationsWarning()
    {
        string tempTarget = Path.Combine(_sandboxRoot, "DriveFilterTemp");
        Directory.CreateDirectory(tempTarget);
        CreateFileWithAge(Path.Combine(tempTarget, "old.tmp"), "payload", _nowUtc.AddDays(-10));

        TemporaryFileScanner scanner = CreateScanner(tempTarget, out _);
        var request = new ScanRequest
        {
            SelectedDriveIds = [@"Q:\"],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles],
            MinimumFileAgeDays = 7
        };

        ScanResult result = await scanner.ScanAsync(request);

        Assert.Empty(result.Candidates);
        Assert.Contains(result.Warnings, w => w.Contains("No supported cleanup locations found on this drive", StringComparison.OrdinalIgnoreCase));
    }

    private TemporaryFileScanner CreateScanner(string targetPath, out string driveId)
    {
        driveId = _validator.TryExtractDriveId(Path.GetFullPath(targetPath));
        var provider = new UserTempTargetProvider(_validator, () => targetPath);
        var registry = new CleanupTargetRegistry([provider]);
        var enumerator = new FileSystemEnumerator(_validator, new FileMetadataReader(), new CandidateEligibilityEvaluator());
        return new TemporaryFileScanner(registry, enumerator, () => _nowUtc);
    }

    private static string CreateFileWithAge(string path, string content, DateTimeOffset lastWriteUtc)
    {
        File.WriteAllText(path, content);
        File.SetLastWriteTimeUtc(path, lastWriteUtc.UtcDateTime);
        return path;
    }

    private static Dictionary<string, (byte[] Bytes, DateTime LastWriteUtc)> SnapshotFiles(params string[] paths)
    {
        var map = new Dictionary<string, (byte[], DateTime)>(StringComparer.OrdinalIgnoreCase);
        foreach (string p in paths)
        {
            map[p] = (File.ReadAllBytes(p), File.GetLastWriteTimeUtc(p));
        }

        return map;
    }

    private static bool TryCreateDirectorySymlink(string linkPath, string targetPath)
    {
        try
        {
            Directory.CreateSymbolicLink(linkPath, targetPath);
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        // Clean up strictly the isolated test fixture created by this test class.
        if (Directory.Exists(_sandboxRoot))
        {
            Directory.Delete(_sandboxRoot, recursive: true);
        }
    }
}
