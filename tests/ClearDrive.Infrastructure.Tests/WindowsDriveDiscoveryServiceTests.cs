using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using ClearDrive.Infrastructure.Storage;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class WindowsDriveDiscoveryServiceTests
{
    [Fact]
    public async Task DiscoverAsync_MapsMultipleValidDrives_AppliesLabelFallbacks_AndNormalizesIds()
    {
        var provider = new FakeSystemDriveProvider(
            new SystemDriveProbe("d:", "d:/", DriveKind.Fixed, true, "", "NTFS", 2_000_000, 500_000, 450_000),
            new SystemDriveProbe("c:\\", "c:\\", DriveKind.Fixed, true, "Windows", "NTFS", 1_000_000, 250_000, 200_000),
            new SystemDriveProbe("e:", "e:\\", DriveKind.Removable, true, "   ", "exFAT", 500_000, 400_000, 400_000),
            new SystemDriveProbe("z:\\", "z:\\", DriveKind.Network, true, "Share", "NTFS", 9_000_000, 5_000_000, 5_000_000),
            new SystemDriveProbe("g:\\", "g:\\", DriveKind.Optical, false));

        var service = new WindowsDriveDiscoveryService(provider, new DriveEligibilityPolicy());

        DriveDiscoveryResult result = await service.DiscoverAsync(DriveScopeOptions.Default);

        Assert.Equal(3, result.Drives.Count);
        Assert.Equal(2, result.SkippedDrives.Count);
        Assert.Equal(0, result.ErrorSkipCount);

        // Deterministically ordered by normalized root path: C:\, D:\, E:\
        Assert.Equal(@"C:\", result.Drives[0].DriveId);
        Assert.Equal("Windows (C:)", result.Drives[0].DisplayName);
        Assert.Equal(750_000L, result.Drives[0].UsedSpaceBytes);
        Assert.Equal(250_000L, result.Drives[0].TotalFreeSpaceBytes);
        Assert.Equal(200_000L, result.Drives[0].AvailableFreeSpaceBytes);

        Assert.Equal(@"D:\", result.Drives[1].DriveId);
        Assert.Equal("Local Disk (D:)", result.Drives[1].DisplayName);

        Assert.Equal(@"E:\", result.Drives[2].DriveId);
        Assert.Equal("Removable Disk (E:)", result.Drives[2].DisplayName);
    }

    [Fact]
    public async Task DiscoverAsync_IsolatesPerDriveProbeErrorsAndInvalidMetadata()
    {
        var provider = new FakeSystemDriveProvider(
            new SystemDriveProbe(@"C:\", @"C:\", DriveKind.Fixed, true, "Windows", "NTFS", 1_000_000, 400_000, 400_000),
            new SystemDriveProbe(@"E:\", @"E:\", DriveKind.Removable, false, ProbeErrorMessage: "Volume was disconnected."),
            new SystemDriveProbe(@"F:\", @"F:\", DriveKind.Fixed, true, "Corrupt", "NTFS", -50, 0, 0));

        var service = new WindowsDriveDiscoveryService(provider, new DriveEligibilityPolicy());

        DriveDiscoveryResult result = await service.DiscoverAsync(DriveScopeOptions.Default);

        Assert.Single(result.Drives);
        Assert.Equal(@"C:\", result.Drives[0].DriveId);
        Assert.Equal(2, result.ErrorSkipCount);
    }

    [Fact]
    public async Task GetDrivesAsync_RespectsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var provider = new FakeSystemDriveProvider(
            new SystemDriveProbe(@"C:\", @"C:\", DriveKind.Fixed, true, "Windows", "NTFS", 1_000_000, 400_000, 400_000));
        var service = new WindowsDriveDiscoveryService(provider, new DriveEligibilityPolicy());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.GetDrivesAsync(DriveScopeOptions.Default, cts.Token));
    }
}
