using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using ClearDrive.Infrastructure.Cleanup.Execution;
using ClearDrive.Infrastructure.Cleanup.Security;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class CleanupExecutorAndConfirmationTests : IDisposable
{
    private readonly string _sandboxRoot;
    private readonly DateTimeOffset _nowUtc = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public CleanupExecutorAndConfirmationTests()
    {
        _sandboxRoot = Path.Combine(Path.GetTempPath(), $"ClearDrive_Executor_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sandboxRoot);
    }

    [Fact]
    public async Task ExecuteAsync_RefusesUnconfirmedPlan_AndDeletesZeroFiles()
    {
        int deleteCalls = 0;
        var executor = new CleanupExecutor(
            new AlwaysValidRevalidator(),
            new DelegateDeletionProvider((item, _, now) =>
            {
                deleteCalls++;
                return BuildOutcome(item, CleanupItemStatus.Deleted, now);
            }),
            new CleanupAuditLogger(),
            () => _nowUtc);

        CleanupPlan unconfirmedPlan = BuildPlan("plan-unconfirmed", CreateItem("c1", "a.tmp", 1024));

        await Assert.ThrowsAsync<InvalidOperationException>(() => executor.ExecuteAsync(unconfirmedPlan));
        Assert.Equal(0, deleteCalls);
    }

    [Fact]
    public async Task ExecuteAsync_PreventsDuplicateExecutionOfSamePlan()
    {
        int deleteCalls = 0;
        var executor = new CleanupExecutor(
            new AlwaysValidRevalidator(),
            new DelegateDeletionProvider((item, _, now) =>
            {
                deleteCalls++;
                return BuildOutcome(item, CleanupItemStatus.Deleted, now);
            }),
            new CleanupAuditLogger(),
            () => _nowUtc);

        CleanupPlan plan = BuildPlan("plan-idem", CreateItem("c1", "a.tmp", 1024));
        plan.MarkConfirmedByUser(_nowUtc);

        CleanupResult first = await executor.ExecuteAsync(plan);
        Assert.Equal(CleanupOperationStatus.Success, first.Status);
        Assert.Equal(1, deleteCalls);

        await Assert.ThrowsAsync<InvalidOperationException>(() => executor.ExecuteAsync(plan));
        Assert.Equal(1, deleteCalls);
    }

    [Fact]
    public async Task ExecuteAsync_RevalidatesBeforeDeletion_IsolatesErrors_AndSupportsCancellation()
    {
        using var cts = new CancellationTokenSource();
        var processedOrder = new List<string>();

        var revalidator = new DelegateRevalidator(item =>
            item.CandidateId == "c2"
                ? new FileRevalidationOutcome(CleanupItemStatus.ChangedSinceScan, null, "Changed after planning.")
                : new FileRevalidationOutcome(CleanupItemStatus.Eligible, item.OriginalFileIdentity, null));

        var deletionProvider = new DelegateDeletionProvider((item, _, now) =>
        {
            processedOrder.Add(item.CandidateId);
            if (item.CandidateId == "c3")
            {
                cts.Cancel();
                return BuildOutcome(item, CleanupItemStatus.PendingRemoval, now);
            }

            return BuildOutcome(item, CleanupItemStatus.Deleted, now);
        });

        var auditLogger = new CleanupAuditLogger();
        var executor = new CleanupExecutor(revalidator, deletionProvider, auditLogger, () => _nowUtc);

        CleanupPlan plan = BuildPlan(
            "plan-seq",
            CreateItem("c1", "first.tmp", 1_000),
            CreateItem("c2", "changed.tmp", 2_000),
            CreateItem("c3", "pending.tmp", 3_000),
            CreateItem("c4", "unprocessed.tmp", 4_000));
        plan.MarkConfirmedByUser(_nowUtc);

        CleanupResult result = await executor.ExecuteAsync(plan, cancellationToken: cts.Token);

        Assert.Equal(["c1", "c3"], processedOrder); // c2 rejected by revalidator, c4 cancelled before start
        Assert.True(result.WasCancelled);
        Assert.Equal(CleanupOperationStatus.PartiallyCompleted, result.Status);
        Assert.Equal(1, result.SuccessfullyDeletedCount);
        Assert.Equal(1, result.ChangedFileCount);
        Assert.Equal(1, result.PendingRemovalCount);
        Assert.Equal(1, result.NotProcessedCount);
        Assert.Equal(1_000L, result.TotalDeletedBytes);
        Assert.Equal(3_000L, result.TotalPendingRemovalBytes);
        Assert.Equal(4, auditLogger.GetSessionEntries(result.CleanupSessionId).Count);
    }

    [Fact]
    public async Task CleanupExecutionCoordinator_MeasuresObservedFreeSpaceDelta()
    {
        int driveQueryCall = 0;
        var stubDrives = new StubDriveDiscovery(() =>
        {
            driveQueryCall++;
            long freeBytes = driveQueryCall == 1 ? 100_000L : 104_096L;
            return [new DriveSnapshot(@"C:\", "Windows (C:)", @"C:\", DriveKind.Fixed, "NTFS", 500_000L, freeBytes, freeBytes, true)];
        });

        var executor = new CleanupExecutor(
            new AlwaysValidRevalidator(),
            new DelegateDeletionProvider((item, _, now) => BuildOutcome(item, CleanupItemStatus.Deleted, now)),
            new CleanupAuditLogger(),
            () => _nowUtc);

        var coordinator = new CleanupExecutionCoordinator(new UnusedPlanner(), executor, stubDrives);
        CleanupPlan plan = BuildPlan("plan-delta", CreateItem("c1", "old.tmp", 4_000));
        plan.MarkConfirmedByUser(_nowUtc);

        CleanupResult? result = await coordinator.ExecuteConfirmedPlanAsync(plan, DriveScopeOptions.Default);

        Assert.NotNull(result);
        Assert.Equal(4_000L, result.TotalDeletedBytes);
        Assert.Equal(4_096L, result.ObservedFreeSpaceChangeBytes);
    }

    [Fact]
    public void WindowsFileDeletionProvider_RejectsUnsupportedCategoryAndPathOutsideRoot()
    {
        var provider = new WindowsFileDeletionProvider(new FileHandleManager(), new PathSafetyValidator());

        string outsideFile = Path.Combine(_sandboxRoot, "outside.tmp");
        File.WriteAllText(outsideFile, "keep-safe");

        var unsupportedItem = new CleanupPlanItem(
            "u1", outsideFile, "outside.tmp", Path.Combine(_sandboxRoot, "Inner"), @"C:\",
            CleanupCategory.CrashDumps, 9L, _nowUtc.AddDays(-10), FileAttributes.Normal,
            new FileIdentity(1UL, "0123456789ABCDEF0123456789ABCDEF"), null, CleanupItemStatus.Eligible);

        CleanupFileResult result = provider.DeleteValidatedFile(unsupportedItem, CleanupPolicy.SafeDefault, _nowUtc);

        Assert.True(File.Exists(outsideFile)); // Never deleted, no fallback
        Assert.NotEqual(CleanupItemStatus.Deleted, result.Status);
    }

    private CleanupPlanItem CreateItem(string id, string fileName, long size) =>
        new(
            candidateId: id,
            filePath: Path.Combine(_sandboxRoot, fileName),
            fileName: fileName,
            approvedRootPath: _sandboxRoot,
            driveId: @"C:\",
            category: CleanupCategory.UserTemporaryFiles,
            originalSizeBytes: size,
            originalLastWriteTimeUtc: _nowUtc.AddDays(-10),
            originalAttributes: FileAttributes.Normal,
            originalFileIdentity: new FileIdentity(0x11223344UL, "0123456789ABCDEF0123456789ABCDEF"),
            currentFileIdentity: new FileIdentity(0x11223344UL, "0123456789ABCDEF0123456789ABCDEF"),
            eligibilityStatus: CleanupItemStatus.Eligible);

    private CleanupPlan BuildPlan(string planId, params CleanupPlanItem[] items) =>
        new(
            planId: planId,
            sourceScanSessionId: "scan-1",
            createdAtUtc: _nowUtc,
            sourceScanCompletedAtUtc: _nowUtc.AddMinutes(-1),
            selectedDriveIds: [@"C:\"],
            selectedCategories: [CleanupCategory.UserTemporaryFiles],
            requestedCandidateCount: items.Length,
            minimumFileAgeDays: 7,
            status: CleanupPlanStatus.Ready,
            isSourceScanPartial: false,
            planItems: items,
            warnings: Array.Empty<string>(),
            policy: CleanupPolicy.SafeDefault);

    private static CleanupFileResult BuildOutcome(CleanupPlanItem item, CleanupItemStatus status, DateTimeOffset now) =>
        new(item.CandidateId, item.FileName, item.FilePath, item.DriveId, item.Category, item.OriginalSizeBytes, status, status.ToString(), null, null, now);

    public void Dispose()
    {
        if (Directory.Exists(_sandboxRoot))
        {
            Directory.Delete(_sandboxRoot, recursive: true);
        }
    }

    private sealed class AlwaysValidRevalidator : IFileRevalidationService
    {
        public FileRevalidationOutcome RevalidateCandidate(CleanupCandidate candidate, string approvedTargetRoot, CleanupPolicy policy, DateTimeOffset referenceUtc) =>
            new(CleanupItemStatus.Eligible, candidate.FileIdentity, null);

        public FileRevalidationOutcome RevalidatePlanItemBeforeDeletion(CleanupPlanItem item, CleanupPolicy policy, DateTimeOffset referenceUtc) =>
            new(CleanupItemStatus.Eligible, item.OriginalFileIdentity, null);
    }

    private sealed class DelegateRevalidator(Func<CleanupPlanItem, FileRevalidationOutcome> handler) : IFileRevalidationService
    {
        public FileRevalidationOutcome RevalidateCandidate(CleanupCandidate candidate, string approvedTargetRoot, CleanupPolicy policy, DateTimeOffset referenceUtc) =>
            new(CleanupItemStatus.Eligible, candidate.FileIdentity, null);

        public FileRevalidationOutcome RevalidatePlanItemBeforeDeletion(CleanupPlanItem item, CleanupPolicy policy, DateTimeOffset referenceUtc) =>
            handler(item);
    }

    private sealed class DelegateDeletionProvider(Func<CleanupPlanItem, CleanupPolicy, DateTimeOffset, CleanupFileResult> handler) : IFileDeletionProvider
    {
        public CleanupFileResult DeleteValidatedFile(CleanupPlanItem item, CleanupPolicy policy, DateTimeOffset referenceUtc) =>
            handler(item, policy, referenceUtc);
    }

    private sealed class UnusedPlanner : ICleanupPlanner
    {
        public Task<CleanupPlan> CreatePlanAsync(ScanResult scanResult, IReadOnlyCollection<string> selectedCandidateIds, CleanupPolicy policy, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }

    private sealed class StubDriveDiscovery(Func<IReadOnlyList<DriveSnapshot>> provider) : IDriveDiscoveryService
    {
        public Task<IReadOnlyList<DriveSnapshot>> GetDrivesAsync(DriveScopeOptions options, CancellationToken cancellationToken = default) =>
            Task.FromResult(provider());

        public Task<DriveDiscoveryResult> DiscoverAsync(DriveScopeOptions options, CancellationToken cancellationToken = default) =>
            Task.FromResult(new DriveDiscoveryResult(provider(), Array.Empty<SkippedDriveInfo>(), DateTimeOffset.UtcNow));
    }
}
