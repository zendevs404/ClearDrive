using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class ScanRequestAndResultTests
{
    [Fact]
    public void ScanRequest_DefaultsToSevenDayThreshold()
    {
        var request = new ScanRequest();

        Assert.Equal(7, request.MinimumFileAgeDays);
        Assert.Equal(ScanRequest.DefaultMinimumFileAgeDays, request.MinimumFileAgeDays);
        Assert.True(request.MaximumCandidateCount > 0);
        Assert.True(request.MaximumDirectoryDepth > 0);
    }

    [Fact]
    public void ScanRequest_Validate_RejectsEmptyDrivesOrCategories()
    {
        var noDrives = new ScanRequest
        {
            SelectedDriveIds = Array.Empty<string>(),
            SelectedCategories = [CleanupCategory.UserTemporaryFiles]
        };

        var noCategories = new ScanRequest
        {
            SelectedDriveIds = [@"C:\"],
            SelectedCategories = Array.Empty<CleanupCategory>()
        };

        Assert.False(noDrives.Validate().IsValid);
        Assert.False(noCategories.Validate().IsValid);
    }

    [Fact]
    public void CleanupCandidate_RejectsFutureTimestampInMeetsAgeThreshold()
    {
        var nowUtc = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        var futureCandidate = new CleanupCandidate(
            candidateId: "cand-1",
            filePath: @"C:\Users\Demo\AppData\Local\Temp\future.tmp",
            driveId: @"C:\",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: 2048,
            lastModifiedUtc: nowUtc.AddHours(4),
            ageDays: 0d,
            fileAttributes: FileAttributes.Normal,
            isEligibleForReview: true);

        Assert.Equal("future.tmp", futureCandidate.FileName);
        Assert.Equal(".tmp", futureCandidate.FileExtension);
        Assert.Equal(@"C:\", futureCandidate.DriveId);
        Assert.False(futureCandidate.MeetsAgeThreshold(TimeSpan.Zero, nowUtc));
    }

    [Fact]
    public void ScanResult_AggregatesCandidateCountBytesAndSummaryAccurately()
    {
        var started = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        var completed = started.AddSeconds(2.5);

        CleanupCandidate[] candidates =
        [
            new("1", @"C:\Temp\a.tmp", @"C:\", CleanupCategory.UserTemporaryFiles, 1_500, started.AddDays(-10), 10d, FileAttributes.Normal, true),
            new("2", @"C:\Temp\b.dmp", @"C:\", CleanupCategory.CrashDumps, 3_500, started.AddDays(-15), 15d, FileAttributes.Normal, true)
        ];

        var result = new ScanResult(
            scanSessionId: "sess-1",
            startedAtUtc: started,
            completedAtUtc: completed,
            status: ScanStatus.Completed,
            totalFilesInspected: 20,
            totalSkippedFiles: 18,
            totalSkippedDirectories: 1,
            totalReparsePointsSkipped: 1,
            totalInaccessibleCount: 0,
            totalMetadataErrors: 0,
            warnings: Array.Empty<string>(),
            evaluatedTargets: Array.Empty<CleanupTarget>(),
            candidates: candidates,
            driveSummaries: [new ScanDriveSummary(@"C:\", 2, 2, 5_000, 19, true)],
            categorySummaries:
            [
                new ScanCategorySummary(CleanupCategory.UserTemporaryFiles, "User Temp", 1, 1, 1_500, 10, CleanupTargetStatus.Available),
                new ScanCategorySummary(CleanupCategory.CrashDumps, "Crash Dumps", 1, 1, 3_500, 9, CleanupTargetStatus.Available)
            ],
            wasCancelled: false,
            wasPartial: false,
            reachedCandidateLimit: false,
            minimumFileAgeDays: 7);

        ScanSummary summary = result.ToSummary();

        Assert.Equal(2, result.TotalCandidatesFound);
        Assert.Equal(5_000L, result.TotalCandidateBytes);
        Assert.Equal(TimeSpan.FromSeconds(2.5), result.Duration);
        Assert.Equal(2, summary.TotalCandidateFiles);
        Assert.Equal(5_000L, summary.EstimatedCandidateBytes);
        Assert.Equal(1, summary.ScannedDriveCount);
        Assert.Equal(2, summary.ScannedCategoryCount);
        Assert.Equal(ScanStatus.Completed, summary.Status);
    }
}
