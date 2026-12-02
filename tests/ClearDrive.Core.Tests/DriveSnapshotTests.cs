using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class DriveSnapshotTests
{
    [Fact]
    public void Constructor_DistinctTotalFreeAndAvailableFree_ComputesUsedSpaceFromTotalFreeSpace()
    {
        var snapshot = new DriveSnapshot(
            driveId: "c:",
            displayName: "Windows (C:)",
            rootPath: "c:/",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 1_000_000_000,
            totalFreeSpaceBytes: 250_000_000,
            availableFreeSpaceBytes: 200_000_000,
            isReady: true);

        Assert.Equal(@"C:\", snapshot.DriveId);
        Assert.Equal(@"C:\", snapshot.RootPath);
        Assert.Equal("C:", snapshot.DriveLetter);
        Assert.Equal("Windows (C:)", snapshot.DisplayName);
        Assert.Equal(DriveKind.Fixed, snapshot.DriveKind);
        Assert.Equal("NTFS", snapshot.FileSystem);
        Assert.Equal(250_000_000, snapshot.TotalFreeSpaceBytes);
        Assert.Equal(200_000_000, snapshot.AvailableFreeSpaceBytes);
        Assert.Equal(750_000_000, snapshot.UsedSpaceBytes);
        Assert.Equal(75d, snapshot.UsedPercentage, precision: 2);
        Assert.Equal(25d, snapshot.FreePercentage, precision: 2);
        Assert.Equal(75d, snapshot.UtilizationPercentage, precision: 2);
        Assert.Equal(StorageHealthState.Normal, snapshot.HealthState);
        Assert.True(snapshot.IsReady);
    }

    [Fact]
    public void Constructor_ZeroTotalBytes_ReturnsZeroPercentagesAndNormalHealth()
    {
        var snapshot = new DriveSnapshot(
            driveId: "E:",
            displayName: "",
            rootPath: @"E:\",
            driveKind: DriveKind.Removable,
            fileSystem: "",
            totalSizeBytes: 0,
            totalFreeSpaceBytes: 0,
            availableFreeSpaceBytes: 0,
            isReady: false);

        Assert.Equal("Removable Disk (E:)", snapshot.DisplayName);
        Assert.Equal("Unknown", snapshot.FileSystem);
        Assert.Equal(0L, snapshot.UsedSpaceBytes);
        Assert.Equal(0d, snapshot.UsedPercentage);
        Assert.Equal(0d, snapshot.FreePercentage);
        Assert.Equal(StorageHealthState.Normal, snapshot.HealthState);
    }

    [Theory]
    [InlineData(1_000, 150, StorageHealthState.Normal)]
    [InlineData(1_000, 100, StorageHealthState.Low)]
    [InlineData(1_000, 60, StorageHealthState.Low)]
    [InlineData(1_000, 50, StorageHealthState.Critical)]
    [InlineData(1_000, 10, StorageHealthState.Critical)]
    public void HealthState_EvaluatesLowAndCriticalThresholds(long total, long totalFree, StorageHealthState expected)
    {
        var snapshot = new DriveSnapshot(
            driveId: @"C:\",
            displayName: "Windows (C:)",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: total,
            totalFreeSpaceBytes: totalFree,
            availableFreeSpaceBytes: totalFree,
            isReady: true);

        Assert.Equal(expected, snapshot.HealthState);
    }

    [Theory]
    [InlineData("Windows", DriveKind.Fixed, @"c:\", "Windows (C:)")]
    [InlineData("", DriveKind.Fixed, @"d:\", "Local Disk (D:)")]
    [InlineData("   ", DriveKind.Removable, @"e:\", "Removable Disk (E:)")]
    [InlineData("External SSD", DriveKind.Removable, @"f:", "External SSD (F:)")]
    public void FormatDisplayName_AppliesVolumeLabelOrFallback(
        string label,
        DriveKind kind,
        string root,
        string expected)
    {
        Assert.Equal(expected, DriveSnapshot.FormatDisplayName(label, kind, root));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_EmptyDriveId_ThrowsArgumentException(string invalidDriveId)
    {
        Assert.Throws<ArgumentException>(() => new DriveSnapshot(
            driveId: invalidDriveId,
            displayName: "System",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 1000,
            availableFreeSpaceBytes: 500,
            isReady: true));
    }

    [Fact]
    public void Constructor_NegativeTotalSize_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DriveSnapshot(
            driveId: "C:",
            displayName: "System",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: -1,
            availableFreeSpaceBytes: 0,
            isReady: true));
    }

    [Fact]
    public void Constructor_TotalFreeExceedsTotal_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DriveSnapshot(
            driveId: "C:",
            displayName: "System",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 100,
            totalFreeSpaceBytes: 101,
            availableFreeSpaceBytes: 50,
            isReady: true));
    }

    [Fact]
    public void Constructor_AvailableFreeExceedsTotal_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DriveSnapshot(
            driveId: "C:",
            displayName: "System",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 100,
            totalFreeSpaceBytes: 50,
            availableFreeSpaceBytes: 101,
            isReady: true));
    }
}
