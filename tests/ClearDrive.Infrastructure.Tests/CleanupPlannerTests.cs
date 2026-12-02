using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Planning;
using ClearDrive.Infrastructure.Cleanup.Security;
using ClearDrive.Infrastructure.Cleanup.Validation;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class CleanupPlannerTests : IDisposable
{
    private readonly string _sandboxRoot;
    private readonly string _approvedRoot;
    private readonly string _driveId;
    private readonly PathSafetyValidator _validator = new();
    private readonly DateTimeOffset _nowUtc = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    public CleanupPlannerTests()
    {
        _sandboxRoot = Path.Combine(Path.GetTempPath(), $"ClearDrive_Planner_{Guid.NewGuid():N}");
        _approvedRoot = Path.Combine(_sandboxRoot, "TempRoot");
        Directory.CreateDirectory(_approvedRoot);
        _driveId = _validator.TryExtractDriveId(Path.GetFullPath(_approvedRoot));
    }

    [Fact]
    public async Task CreatePlanAsync_RejectsCancelledScanAndStaleScanAndEmptySelection()
    {
        var planner = CreatePlanner(new Dictionary<string, FileIdentityProbeResult>());

        ScanResult cancelled = CreateScanResult(ScanStatus.Cancelled, _nowUtc.AddMinutes(-1), []);
        CleanupPlan cancelledPlan = await planner.CreatePlanAsync(cancelled, ["c1"], CleanupPolicy.SafeDefault);
        Assert.Equal(CleanupPlanStatus.InvalidScan, cancelledPlan.Status);
        Assert.False(cancelledPlan.CanExecute);

        ScanResult stale = CreateScanResult(ScanStatus.Completed, _nowUtc.AddMinutes(-45), []);
        CleanupPlan stalePlan = await planner.CreatePlanAsync(stale, ["c1"], CleanupPolicy.SafeDefault);
        Assert.Equal(CleanupPlanStatus.StaleScan, stalePlan.Status);
        Assert.False(stalePlan.CanExecute);

        ScanResult fresh = CreateScanResult(ScanStatus.Completed, _nowUtc.AddMinutes(-2), []);
        CleanupPlan emptyPlan = await planner.CreatePlanAsync(fresh, Array.Empty<string>(), CleanupPolicy.SafeDefault);
        Assert.Equal(CleanupPlanStatus.EmptySelection, emptyPlan.Status);
        Assert.False(emptyPlan.CanExecute);
    }

    [Fact]
    public async Task CreatePlanAsync_ValidatesEligibleCandidates_DeduplicatesIds_AndRejectsUnsupportedCategories()
    {
        string validFile = Path.Combine(_approvedRoot, "valid.tmp");
        string crashDumpFile = Path.Combine(_approvedRoot, "app.dmp");
        File.WriteAllText(validFile, "old-temp");
        File.WriteAllText(crashDumpFile, "dump-data");

        DateTimeOffset oldTime = _nowUtc.AddDays(-10);
        var validIdentity = new FileIdentity(0x12345678UL, "11111111222222223333333344444444");
        var dumpIdentity = new FileIdentity(0x12345678UL, "AAAAAAAABBBBBBBBCCCCCCCCDDDDDDDD");

        CleanupCandidate validCandidate = new(
            "cand-valid", validFile, _driveId, CleanupCategory.UserTemporaryFiles,
            8L, oldTime, 10d, FileAttributes.Normal, true, approvedRootPath: _approvedRoot, fileIdentity: validIdentity);

        CleanupCandidate unsupportedCandidate = new(
            "cand-dump", crashDumpFile, _driveId, CleanupCategory.CrashDumps,
            9L, oldTime, 10d, FileAttributes.Normal, true, approvedRootPath: _approvedRoot, fileIdentity: dumpIdentity);

        var probes = new Dictionary<string, FileIdentityProbeResult>(StringComparer.OrdinalIgnoreCase)
        {
            [Path.GetFullPath(validFile)] = new(CleanupItemStatus.Eligible, validIdentity, 8L, oldTime, FileAttributes.Normal, 0U, false),
            [Path.GetFullPath(crashDumpFile)] = new(CleanupItemStatus.Eligible, dumpIdentity, 9L, oldTime, FileAttributes.Normal, 0U, false)
        };

        CleanupPlanner planner = CreatePlanner(probes);
        ScanResult scan = CreateScanResult(ScanStatus.Partial, _nowUtc.AddMinutes(-5), [validCandidate, unsupportedCandidate], wasPartial: true);

        CleanupPlan plan = await planner.CreatePlanAsync(
            scan,
            ["cand-valid", "cand-valid", "cand-dump"],
            CleanupPolicy.SafeDefault);

        Assert.True(plan.CanExecute);
        Assert.Equal(CleanupPlanStatus.ReadyWithWarnings, plan.Status);
        Assert.Equal(1, plan.EligibleCandidateCount);
        Assert.Equal(1, plan.RejectedCandidateCount);
        Assert.Equal(8L, plan.EstimatedCleanupBytes);
        Assert.Contains(plan.Warnings, w => w.Contains("partial", StringComparison.OrdinalIgnoreCase));

        CleanupPlanItem rejectedDump = Assert.Single(plan.PlanItems, i => i.CandidateId == "cand-dump");
        Assert.Equal(CleanupItemStatus.UnsupportedCategory, rejectedDump.EligibilityStatus);
    }

    private CleanupPlanner CreatePlanner(Dictionary<string, FileIdentityProbeResult> probes)
    {
        var identityProvider = new StubFileIdentityProvider(probes);
        var revalidator = new FileRevalidationService(_validator, identityProvider);
        return new CleanupPlanner(revalidator, () => _nowUtc);
    }

    private ScanResult CreateScanResult(
        ScanStatus status,
        DateTimeOffset completedAtUtc,
        IReadOnlyList<CleanupCandidate> candidates,
        bool wasPartial = false) =>
        new(
            scanSessionId: "scan-1",
            startedAtUtc: completedAtUtc.AddSeconds(-5),
            completedAtUtc: completedAtUtc,
            status: status,
            totalFilesInspected: candidates.Count,
            totalSkippedFiles: 0,
            totalSkippedDirectories: 0,
            totalReparsePointsSkipped: 0,
            totalInaccessibleCount: 0,
            totalMetadataErrors: 0,
            warnings: Array.Empty<string>(),
            evaluatedTargets: Array.Empty<CleanupTarget>(),
            candidates: candidates,
            driveSummaries: Array.Empty<ScanDriveSummary>(),
            categorySummaries: Array.Empty<ScanCategorySummary>(),
            wasCancelled: status == ScanStatus.Cancelled,
            wasPartial: wasPartial,
            reachedCandidateLimit: false,
            minimumFileAgeDays: 7);

    public void Dispose()
    {
        if (Directory.Exists(_sandboxRoot))
        {
            Directory.Delete(_sandboxRoot, recursive: true);
        }
    }

    private sealed class StubFileIdentityProvider(Dictionary<string, FileIdentityProbeResult> map) : IFileIdentityProvider
    {
        public FileIdentityProbeResult TryGetIdentity(string filePath) =>
            map.TryGetValue(Path.GetFullPath(filePath), out FileIdentityProbeResult? result)
                ? result
                : new FileIdentityProbeResult(CleanupItemStatus.NoLongerExists, null, 0L, DateTimeOffset.MinValue, FileAttributes.Normal, 0U, false);
    }
}
