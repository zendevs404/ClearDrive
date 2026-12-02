using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using ClearDrive.Core.Services;
using ClearDrive.Infrastructure.Storage;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class DriveInventoryCoordinatorTests
{
    [Fact]
    public async Task RefreshAsync_SelectsAllEligibleDrivesOnFirstLoad_AndUpdatesOverview()
    {
        var drives = new[]
        {
            CreateDrive(@"C:\", "Windows (C:)", DriveKind.Fixed, 500_000, 100_000),
            CreateDrive(@"E:\", "External SSD (E:)", DriveKind.Removable, 500_000, 400_000)
        };
        var discovery = new StubDiscoveryService(_ => Task.FromResult(
            new DriveDiscoveryResult(drives, Array.Empty<SkippedDriveInfo>(), DateTimeOffset.UtcNow)));

        var coordinator = new DriveInventoryCoordinator(discovery, new StorageAnalyticsCalculator());

        bool refreshed = await coordinator.RefreshAsync(DriveScopeOptions.Default);

        Assert.True(refreshed);
        Assert.False(coordinator.IsRefreshing);
        Assert.True(coordinator.HasCompletedInitialDiscovery);
        Assert.Null(coordinator.LastErrorMessage);
        Assert.Equal(2, coordinator.Drives.Count);
        Assert.True(coordinator.IsDriveSelected(@"C:\"));
        Assert.True(coordinator.IsDriveSelected(@"E:\"));
        Assert.Equal(1_000_000L, coordinator.Overview.TotalCapacityBytes);
        Assert.Equal(500_000L, coordinator.Overview.TotalUsedBytes);
    }

    [Fact]
    public async Task RefreshAsync_PreventsDuplicateConcurrentRefresh()
    {
        var gate = new TaskCompletionSource<DriveDiscoveryResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        int callCount = 0;

        var discovery = new StubDiscoveryService(_ =>
        {
            Interlocked.Increment(ref callCount);
            return gate.Task;
        });

        var coordinator = new DriveInventoryCoordinator(discovery, new StorageAnalyticsCalculator());

        Task<bool> firstRefresh = coordinator.RefreshAsync(DriveScopeOptions.Default);
        Assert.True(coordinator.IsRefreshing);

        bool secondResult = await coordinator.RefreshAsync(DriveScopeOptions.Default);
        Assert.False(secondResult);
        Assert.Equal(1, callCount);

        gate.SetResult(DriveDiscoveryResult.Empty());
        Assert.True(await firstRefresh);
        Assert.False(coordinator.IsRefreshing);
    }

    [Fact]
    public async Task RefreshAsync_HandlesDiscoveryFailureGracefully_WithoutExposingStackTrace()
    {
        var discovery = new StubDiscoveryService(_ => throw new IOException("Low-level Win32 I/O failure"));
        var coordinator = new DriveInventoryCoordinator(discovery, new StorageAnalyticsCalculator());

        bool refreshed = await coordinator.RefreshAsync(DriveScopeOptions.Default);

        Assert.False(refreshed);
        Assert.False(coordinator.IsRefreshing);
        Assert.NotNull(coordinator.LastErrorMessage);
        Assert.DoesNotContain("IOException", coordinator.LastErrorMessage, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("at ", coordinator.LastErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Selection_PreservesContinuingDrives_RemovesDisappearedDrives_AndSupportsSelectAllDeselectAll()
    {
        DriveSnapshot driveC = CreateDrive(@"C:\", "Windows (C:)", DriveKind.Fixed, 500_000, 100_000);
        DriveSnapshot driveD = CreateDrive(@"D:\", "Data (D:)", DriveKind.Fixed, 1_000_000, 500_000);
        DriveSnapshot driveE = CreateDrive(@"E:\", "USB (E:)", DriveKind.Removable, 200_000, 100_000);

        IReadOnlyList<DriveSnapshot> currentSet = [driveC, driveD, driveE];
        var discovery = new StubDiscoveryService(_ => Task.FromResult(
            new DriveDiscoveryResult(currentSet, Array.Empty<SkippedDriveInfo>(), DateTimeOffset.UtcNow)));

        var coordinator = new DriveInventoryCoordinator(discovery, new StorageAnalyticsCalculator());

        await coordinator.RefreshAsync(DriveScopeOptions.Default);

        // User deselects D:
        coordinator.SetDriveSelected(@"D:\", false);
        Assert.True(coordinator.IsDriveSelected(@"C:\"));
        Assert.False(coordinator.IsDriveSelected(@"D:\"));
        Assert.True(coordinator.IsDriveSelected(@"E:\"));
        Assert.Equal(700_000L, coordinator.CalculateSelectedOverview().TotalCapacityBytes);

        // USB E: disconnects before next refresh
        currentSet = [driveC, driveD];
        await coordinator.RefreshAsync(DriveScopeOptions.Default);

        Assert.Equal(2, coordinator.Drives.Count);
        Assert.False(coordinator.IsDriveSelected(@"E:\"));
        Assert.True(coordinator.IsDriveSelected(@"C:\"));
        Assert.False(coordinator.IsDriveSelected(@"D:\"));

        coordinator.SelectAll();
        Assert.Equal(2, coordinator.SelectedDriveIds.Count);
        Assert.Equal(1_500_000L, coordinator.CalculateSelectedOverview().TotalCapacityBytes);

        coordinator.DeselectAll();
        Assert.Empty(coordinator.SelectedDriveIds);
        Assert.Equal(0, coordinator.CalculateSelectedOverview().TotalDrives);
    }

    private static DriveSnapshot CreateDrive(string root, string name, DriveKind kind, long total, long free) =>
        new(root, name, root, kind, "NTFS", total, free, free, isReady: true);

    private sealed class StubDiscoveryService : IDriveDiscoveryService
    {
        private readonly Func<CancellationToken, Task<DriveDiscoveryResult>> _handler;

        public StubDiscoveryService(Func<CancellationToken, Task<DriveDiscoveryResult>> handler)
        {
            _handler = handler;
        }

        public async Task<IReadOnlyList<DriveSnapshot>> GetDrivesAsync(
            DriveScopeOptions options,
            CancellationToken cancellationToken = default) =>
            (await DiscoverAsync(options, cancellationToken)).Drives;

        public Task<DriveDiscoveryResult> DiscoverAsync(
            DriveScopeOptions options,
            CancellationToken cancellationToken = default) =>
            _handler(cancellationToken);
    }
}
