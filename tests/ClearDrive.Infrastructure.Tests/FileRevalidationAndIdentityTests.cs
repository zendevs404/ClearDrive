using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Security;
using ClearDrive.Infrastructure.Cleanup.Validation;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class FileRevalidationAndIdentityTests : IDisposable
{
    private readonly string _sandboxRoot;
    private readonly string _approvedRoot;
    private readonly string _driveId;
    private readonly PathSafetyValidator _validator = new();
    private readonly DateTimeOffset _nowUtc = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public FileRevalidationAndIdentityTests()
    {
        _sandboxRoot = Path.Combine(Path.GetTempPath(), $"ClearDrive_Identity_{Guid.NewGuid():N}");
        _approvedRoot = Path.Combine(_sandboxRoot, "TempRoot");
        Directory.CreateDirectory(_approvedRoot);
        _driveId = _validator.TryExtractDriveId(Path.GetFullPath(_approvedRoot));
    }

    [Fact]
    public void Revalidate_AcceptsMatchingIdentityAndMetadata()
    {
        string file = CreateTempFile("ok.tmp");
        var id = new FileIdentity(0x99887766UL, "00112233445566778899AABBCCDDEEFF");
        DateTimeOffset oldTime = _nowUtc.AddDays(-10);

        var candidate = CreateCandidate(file, 100L, oldTime, id);
        var service = CreateService(new FileIdentityProbeResult(CleanupItemStatus.Eligible, id, 100L, oldTime, FileAttributes.Normal, 0U, false));

        FileRevalidationOutcome outcome = service.RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc);

        Assert.True(outcome.IsValid);
        Assert.Equal(CleanupItemStatus.Eligible, outcome.Status);
    }

    [Fact]
    public void Revalidate_RejectsReplacedFileWithDifferentFileIdOrVolume()
    {
        string file = CreateTempFile("replaced.tmp");
        var originalId = new FileIdentity(0x99887766UL, "00112233445566778899AABBCCDDEEFF");
        var replacedId = new FileIdentity(0x99887766UL, "FFEEDDCCBBAA99887766554433221100");
        var otherVolumeId = new FileIdentity(0x11111111UL, "00112233445566778899AABBCCDDEEFF");
        DateTimeOffset oldTime = _nowUtc.AddDays(-10);

        var candidate = CreateCandidate(file, 100L, oldTime, originalId);

        var replacedService = CreateService(new FileIdentityProbeResult(CleanupItemStatus.Eligible, replacedId, 100L, oldTime, FileAttributes.Normal, 0U, false));
        Assert.Equal(CleanupItemStatus.ChangedSinceScan, replacedService.RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        var otherVolService = CreateService(new FileIdentityProbeResult(CleanupItemStatus.Eligible, otherVolumeId, 100L, oldTime, FileAttributes.Normal, 0U, false));
        Assert.Equal(CleanupItemStatus.ChangedSinceScan, otherVolService.RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);
    }

    [Fact]
    public void Revalidate_RejectsMissingOrUnsupportedIdentityWithoutWeakFallback()
    {
        string file = CreateTempFile("noid.tmp");
        DateTimeOffset oldTime = _nowUtc.AddDays(-10);

        var candidateWithoutId = CreateCandidate(file, 100L, oldTime, identity: null);
        var validId = new FileIdentity(0x99887766UL, "00112233445566778899AABBCCDDEEFF");

        var service = CreateService(new FileIdentityProbeResult(CleanupItemStatus.Eligible, validId, 100L, oldTime, FileAttributes.Normal, 0U, false));
        Assert.Equal(CleanupItemStatus.InvalidIdentity, service.RevalidateCandidate(candidateWithoutId, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        var unsupportedService = CreateService(new FileIdentityProbeResult(CleanupItemStatus.InvalidIdentity, null, 100L, oldTime, FileAttributes.Normal, 0U, false));
        var candidateWithId = CreateCandidate(file, 100L, oldTime, validId);
        Assert.Equal(CleanupItemStatus.InvalidIdentity, unsupportedService.RevalidateCandidate(candidateWithId, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);
    }

    [Fact]
    public void Revalidate_RejectsReadOnlySystemReparseDirectoryChangedSizeAndTooRecent()
    {
        string file = CreateTempFile("guards.tmp");
        var id = new FileIdentity(0x99887766UL, "00112233445566778899AABBCCDDEEFF");
        DateTimeOffset oldTime = _nowUtc.AddDays(-10);
        var candidate = CreateCandidate(file, 100L, oldTime, id);

        Assert.Equal(CleanupItemStatus.ReadOnlyOrSystemFile,
            CreateService(new(CleanupItemStatus.Eligible, id, 100L, oldTime, FileAttributes.ReadOnly, 0U, false))
                .RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        Assert.Equal(CleanupItemStatus.ReadOnlyOrSystemFile,
            CreateService(new(CleanupItemStatus.Eligible, id, 100L, oldTime, FileAttributes.System, 0U, false))
                .RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        Assert.Equal(CleanupItemStatus.ReparsePointDetected,
            CreateService(new(CleanupItemStatus.ReparsePointDetected, null, 0L, oldTime, FileAttributes.ReparsePoint, 0xA000000CU, false))
                .RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        Assert.Equal(CleanupItemStatus.DirectoryNotAllowed,
            CreateService(new(CleanupItemStatus.DirectoryNotAllowed, null, 0L, oldTime, FileAttributes.Directory, 0U, true))
                .RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        Assert.Equal(CleanupItemStatus.ChangedSinceScan,
            CreateService(new(CleanupItemStatus.Eligible, id, 250L, oldTime, FileAttributes.Normal, 0U, false))
                .RevalidateCandidate(candidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);

        DateTimeOffset recentTime = _nowUtc.AddDays(-3);
        var recentCandidate = CreateCandidate(file, 100L, recentTime, id);
        Assert.Equal(CleanupItemStatus.TooRecent,
            CreateService(new(CleanupItemStatus.Eligible, id, 100L, recentTime, FileAttributes.Normal, 0U, false))
                .RevalidateCandidate(recentCandidate, _approvedRoot, CleanupPolicy.SafeDefault, _nowUtc).Status);
    }

    private string CreateTempFile(string name)
    {
        string path = Path.Combine(_approvedRoot, name);
        File.WriteAllText(path, "data");
        return path;
    }

    private CleanupCandidate CreateCandidate(string path, long size, DateTimeOffset modifiedUtc, FileIdentity? identity) =>
        new("c1", path, _driveId, CleanupCategory.UserTemporaryFiles, size, modifiedUtc, 10d, FileAttributes.Normal, true, approvedRootPath: _approvedRoot, fileIdentity: identity);

    private FileRevalidationService CreateService(FileIdentityProbeResult probe) =>
        new(_validator, new FixedProbeProvider(probe));

    public void Dispose()
    {
        if (Directory.Exists(_sandboxRoot))
        {
            Directory.Delete(_sandboxRoot, recursive: true);
        }
    }

    private sealed class FixedProbeProvider(FileIdentityProbeResult probe) : IFileIdentityProvider
    {
        public FileIdentityProbeResult TryGetIdentity(string filePath) => probe;
    }
}
