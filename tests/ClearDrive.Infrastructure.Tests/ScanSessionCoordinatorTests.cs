using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Scanning;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class ScanSessionCoordinatorTests
{
    [Fact]
    public async Task StartScanAsync_RejectsInvalidRequestWithoutInvokingScanner()
    {
        int scannerCalls = 0;
        var stub = new StubScanner((_, _, _) =>
        {
            scannerCalls++;
            return Task.FromResult(CreateSampleResult());
        });

        var coordinator = new ScanSessionCoordinator(stub);
        ScanResult? result = await coordinator.StartScanAsync(new ScanRequest());

        Assert.Null(result);
        Assert.Equal(0, scannerCalls);
        Assert.False(string.IsNullOrWhiteSpace(coordinator.LastErrorMessage));
    }

    [Fact]
    public async Task StartScanAsync_PreventsDuplicateOverlappingScans_AndReportsProgress()
    {
        var gate = new TaskCompletionSource<ScanResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        int calls = 0;
        ScanProgress? observedProgress = null;

        var stub = new StubScanner((_, progress, _) =>
        {
            Interlocked.Increment(ref calls);
            progress?.Report(new ScanProgress(@"C:\", CleanupCategory.UserTemporaryFiles, "User Temp", @"C:\Temp", 10, 3, 4096, 7, 0));
            return gate.Task;
        });

        var coordinator = new ScanSessionCoordinator(stub);
        coordinator.ProgressUpdated += (_, p) => observedProgress = p;

        ScanRequest validRequest = CreateValidRequest();
        Task<ScanResult?> firstTask = coordinator.StartScanAsync(validRequest);

        Assert.True(coordinator.IsScanning);
        Assert.NotNull(observedProgress);

        ScanResult? duplicateAttempt = await coordinator.StartScanAsync(validRequest);
        Assert.Null(duplicateAttempt);
        Assert.Equal(1, calls);

        gate.SetResult(CreateSampleResult());
        ScanResult? firstResult = await firstTask;

        Assert.NotNull(firstResult);
        Assert.False(coordinator.IsScanning);
        Assert.Equal(2, coordinator.CalculateSelectionSummary().SelectedCount);
        Assert.Equal(5_000L, coordinator.CalculateSelectionSummary().SelectedBytes);
    }

    [Fact]
    public async Task CandidateSelection_SupportsToggleDeselectAndCategorySelection()
    {
        var stub = new StubScanner((_, _, _) => Task.FromResult(CreateSampleResult()));
        var coordinator = new ScanSessionCoordinator(stub);

        await coordinator.StartScanAsync(CreateValidRequest());

        Assert.Equal((2, 5_000L), coordinator.CalculateSelectionSummary());

        coordinator.SelectByCategory(CleanupCategory.CrashDumps, isSelected: false);
        Assert.Equal((1, 1_500L), coordinator.CalculateSelectionSummary());

        coordinator.DeselectAllCandidates();
        Assert.Equal((0, 0L), coordinator.CalculateSelectionSummary());

        coordinator.SetCandidateSelected("c2", true);
        Assert.Equal((1, 3_500L), coordinator.CalculateSelectionSummary());
    }

    [Fact]
    public async Task StartScanAsync_PreservesPreviousResultWhenSubsequentScanFails()
    {
        int call = 0;
        var stub = new StubScanner((_, _, _) =>
        {
            call++;
            if (call == 1)
            {
                return Task.FromResult(CreateSampleResult());
            }

            throw new IOException("Simulated scan error");
        });

        var coordinator = new ScanSessionCoordinator(stub);
        await coordinator.StartScanAsync(CreateValidRequest());
        Assert.NotNull(coordinator.LastResult);

        ScanResult? failedResult = await coordinator.StartScanAsync(CreateValidRequest());
        Assert.Null(failedResult);
        Assert.NotNull(coordinator.LastResult);
        Assert.NotNull(coordinator.LastErrorMessage);
    }

    private static ScanRequest CreateValidRequest() =>
        new()
        {
            SelectedDriveIds = [@"C:\"],
            SelectedCategories = [CleanupCategory.UserTemporaryFiles, CleanupCategory.CrashDumps],
            MinimumFileAgeDays = 7
        };

    private static ScanResult CreateSampleResult()
    {
        var now = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
        CleanupCandidate[] candidates =
        [
            new("c1", @"C:\Temp\a.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 1_500, now.AddDays(-10), 10d, FileAttributes.Normal, true),
            new("c2", @"C:\CrashDumps\app.dmp", @"C:\", CleanupCategory.CrashDumps, 3_500, now.AddDays(-14), 14d, FileAttributes.Normal, true)
        ];

        return new ScanResult(
            "sess-test",
            now.AddSeconds(-1),
            now,
            ScanStatus.Completed,
            10,
            8,
            0,
            0,
            0,
            0,
            Array.Empty<string>(),
            Array.Empty<CleanupTarget>(),
            candidates,
            [new ScanDriveSummary(@"C:\", 2, 2, 5_000, 8, true)],
            [
                new ScanCategorySummary(CleanupCategory.UserTemporaryFiles, "User Temp", 1, 1, 1_500, 4, CleanupTargetStatus.Available),
                new ScanCategorySummary(CleanupCategory.CrashDumps, "Crash Dumps", 1, 1, 3_500, 4, CleanupTargetStatus.Available)
            ],
            false,
            false,
            false,
            7);
    }

    private sealed class StubScanner(Func<ScanRequest, IProgress<ScanProgress>?, CancellationToken, Task<ScanResult>> handler) : ICleanupScanner
    {
        public Task<ScanResult> ScanAsync(
            ScanRequest request,
            IProgress<ScanProgress>? progress = null,
            CancellationToken cancellationToken = default) =>
            handler(request, progress, cancellationToken);
    }
}
