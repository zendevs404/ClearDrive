using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class CleanupPolicyAndPlanTests
{
    [Fact]
    public void SafeDefaultPolicy_EnforcesStrictPhase4CategoryAndSafetyDefaults()
    {
        CleanupPolicy policy = CleanupPolicy.SafeDefault;

        Assert.True(policy.IsCategoryExecutionEnabled(CleanupCategory.UserTemporaryFiles));
        Assert.True(policy.IsCategoryExecutionEnabled(CleanupCategory.WindowsTemporaryFiles));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.CrashDumps));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.ThumbnailCache));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.ShaderCache));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.ApplicationCache));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.RecycleBin));
        Assert.False(policy.IsCategoryExecutionEnabled(CleanupCategory.ErrorReports));

        Assert.Equal(7, policy.EffectiveMinimumFileAgeDays);
        Assert.False(policy.AllowDirectoryDeletion);
        Assert.False(policy.AllowReparsePointDeletion);
        Assert.False(policy.AllowReadOnlyFileDeletion);
        Assert.False(policy.AllowSystemFileDeletion);
        Assert.False(policy.AllowUnknownTargetDeletion);
        Assert.True(policy.RequireExplicitConfirmation);
        Assert.True(policy.RequireFileIdentityValidation);
        Assert.False(policy.AllowAdministratorElevation);
    }

    [Fact]
    public void Policy_EnforcesSevenDaySafetyFloor_EvenWhenLowerAgeRequested()
    {
        CleanupPolicy weakened = CleanupPolicy.SafeDefault with { MinimumFileAgeDays = 1 };
        CleanupPolicy stricter = CleanupPolicy.SafeDefault with { MinimumFileAgeDays = 14 };

        Assert.Equal(7, weakened.EffectiveMinimumFileAgeDays);
        Assert.Equal(14, stricter.EffectiveMinimumFileAgeDays);
    }

    [Fact]
    public void FileIdentity_MatchesOnlyIdenticalValidVolumeAndFileId()
    {
        var id1 = new FileIdentity(0xAABBCCDDUL, "0123456789ABCDEF0123456789ABCDEF");
        var idSame = new FileIdentity(0xAABBCCDDUL, "0123456789abcdef0123456789abcdef");
        var idReplaced = new FileIdentity(0xAABBCCDDUL, "FEDCBA9876543210FEDCBA9876543210");
        var idOtherVol = new FileIdentity(0x11223344UL, "0123456789ABCDEF0123456789ABCDEF");
        var idZero = new FileIdentity(0UL, new string('0', 32));

        Assert.True(id1.IsValid);
        Assert.True(id1.Matches(idSame));
        Assert.False(id1.Matches(idReplaced));
        Assert.False(id1.Matches(idOtherVol));
        Assert.False(idZero.IsValid);
        Assert.False(id1.Matches(idZero));
        Assert.False(id1.Matches(null));
    }

    [Fact]
    public void CleanupResult_SeparatesDeletedPendingSkippedAndObservedDelta()
    {
        var now = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
        CleanupFileResult[] outcomes =
        [
            new("1", "a.tmp", @"C:\Temp\a.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 4_000, CleanupItemStatus.Deleted, "Deleted", null, null, now),
            new("2", "b.tmp", @"C:\Temp\b.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 2_000, CleanupItemStatus.PendingRemoval, "Pending", null, null, now),
            new("3", "c.tmp", @"C:\Temp\c.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 9_000, CleanupItemStatus.ChangedSinceScan, "Changed", null, null, now),
            new("4", "d.tmp", @"C:\Temp\d.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 1_000, CleanupItemStatus.Failed, "Failed", 5, "Access denied", now),
            new("5", "e.tmp", @"C:\Temp\e.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 3_000, CleanupItemStatus.NotProcessed, "Cancelled", null, null, now)
        ];

        var result = new CleanupResult(
            "sess-1",
            "plan-1",
            now.AddSeconds(-2),
            now,
            CleanupOperationStatus.PartiallyCompleted,
            totalRequestedFiles: 5,
            totalEligibleFiles: 5,
            totalEstimatedBytes: 19_000,
            items: outcomes,
            warnings: Array.Empty<string>(),
            wasCancelled: true,
            observedFreeSpaceChangeBytes: 4_096);

        Assert.Equal(1, result.SuccessfullyDeletedCount);
        Assert.Equal(1, result.PendingRemovalCount);
        Assert.Equal(1, result.ChangedFileCount);
        Assert.Equal(1, result.SkippedCount);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(1, result.NotProcessedCount);
        Assert.Equal(4_000L, result.TotalDeletedBytes);
        Assert.Equal(2_000L, result.TotalPendingRemovalBytes);
        Assert.Equal(4_096L, result.ObservedFreeSpaceChangeBytes);
    }
}
