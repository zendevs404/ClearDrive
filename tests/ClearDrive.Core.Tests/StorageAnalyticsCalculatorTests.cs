using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using ClearDrive.Core.Services;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class StorageAnalyticsCalculatorTests
{
    private readonly StorageAnalyticsCalculator _calculator = new();

    [Fact]
    public void CalculateOverview_EmptyCollection_ReturnsZeroOverviewWithoutNaN()
    {
        StorageOverviewSnapshot overview = _calculator.CalculateOverview(Array.Empty<DriveSnapshot>());

        Assert.Equal(0, overview.TotalDrives);
        Assert.Equal(0L, overview.TotalCapacityBytes);
        Assert.Equal(0L, overview.TotalUsedBytes);
        Assert.Equal(0L, overview.TotalFreeSpaceBytes);
        Assert.Equal(0L, overview.TotalAvailableFreeSpaceBytes);
        Assert.Equal(0d, overview.UsedPercentage);
        Assert.Equal(0d, overview.FreePercentage);
        Assert.False(double.IsNaN(overview.UsedPercentage));
        Assert.False(double.IsInfinity(overview.UsedPercentage));
    }

    [Fact]
    public void CalculateOverview_ZeroCapacityVolume_ReturnsZeroPercentages()
    {
        var zeroDrive = new DriveSnapshot(
            driveId: @"E:\",
            displayName: "Removable Disk (E:)",
            rootPath: @"E:\",
            driveKind: DriveKind.Removable,
            fileSystem: "FAT32",
            totalSizeBytes: 0,
            totalFreeSpaceBytes: 0,
            availableFreeSpaceBytes: 0,
            isReady: true);

        StorageOverviewSnapshot overview = _calculator.CalculateOverview([zeroDrive]);

        Assert.Equal(1, overview.TotalDrives);
        Assert.Equal(1, overview.RemovableDriveCount);
        Assert.Equal(0d, overview.UsedPercentage);
        Assert.Equal(0d, overview.FreePercentage);
    }

    [Fact]
    public void CalculateOverview_MultipleVolumes_AggregatesTotalsAndDeduplicatesRoots()
    {
        var driveC = new DriveSnapshot(
            driveId: @"C:\",
            displayName: "Windows (C:)",
            rootPath: @"C:\",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 500_000,
            totalFreeSpaceBytes: 100_000,
            availableFreeSpaceBytes: 90_000,
            isReady: true);

        var duplicateC = new DriveSnapshot(
            driveId: "c:",
            displayName: "Duplicate C",
            rootPath: "c:/",
            driveKind: DriveKind.Fixed,
            fileSystem: "NTFS",
            totalSizeBytes: 500_000,
            totalFreeSpaceBytes: 100_000,
            availableFreeSpaceBytes: 90_000,
            isReady: true);

        var driveE = new DriveSnapshot(
            driveId: @"E:\",
            displayName: "External SSD (E:)",
            rootPath: @"E:\",
            driveKind: DriveKind.Removable,
            fileSystem: "exFAT",
            totalSizeBytes: 500_000,
            totalFreeSpaceBytes: 400_000,
            availableFreeSpaceBytes: 400_000,
            isReady: true);

        var timestamp = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        StorageOverviewSnapshot overview = _calculator.CalculateOverview([driveC, duplicateC, driveE], timestamp);

        Assert.Equal(2, overview.TotalDrives);
        Assert.Equal(1, overview.FixedDriveCount);
        Assert.Equal(1, overview.RemovableDriveCount);
        Assert.Equal(1_000_000L, overview.TotalCapacityBytes);
        Assert.Equal(500_000L, overview.TotalFreeSpaceBytes);
        Assert.Equal(500_000L, overview.TotalUsedBytes);
        Assert.Equal(490_000L, overview.TotalAvailableFreeSpaceBytes);
        Assert.Equal(50d, overview.UsedPercentage, precision: 2);
        Assert.Equal(50d, overview.FreePercentage, precision: 2);
        Assert.Equal(timestamp, overview.LastRefreshedUtc);
    }
}
