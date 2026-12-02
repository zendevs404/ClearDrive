using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class CleanupCandidateTests
{
    [Fact]
    public void Constructor_EligibleCandidate_ClearsSkipReasonAndNormalizesUtc()
    {
        var localTime = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.FromHours(2));
        var candidate = new CleanupCandidate(
            filePath: @"C:\Users\Demo\AppData\Local\Temp\sample.tmp",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: 4096,
            lastModifiedUtc: localTime,
            isEligible: true,
            skipReason: "Ignored when eligible");

        Assert.True(candidate.IsEligible);
        Assert.Null(candidate.SkipReason);
        Assert.Equal(TimeSpan.Zero, candidate.LastModifiedUtc.Offset);
    }

    [Fact]
    public void Constructor_IneligibleWithoutSkipReason_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new CleanupCandidate(
            filePath: @"C:\Users\Demo\AppData\Local\Temp\locked.tmp",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: 128,
            lastModifiedUtc: DateTimeOffset.UtcNow,
            isEligible: false,
            skipReason: null));
    }

    [Fact]
    public void Constructor_NegativeSize_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CleanupCandidate(
            filePath: @"C:\Users\Demo\AppData\Local\Temp\bad.tmp",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: -10,
            lastModifiedUtc: DateTimeOffset.UtcNow,
            isEligible: true));
    }

    [Fact]
    public void MeetsAgeThreshold_EvaluatesBoundaryAccurately()
    {
        var nowUtc = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        var oldCandidate = new CleanupCandidate(
            filePath: @"C:\Users\Demo\AppData\Local\Temp\old.tmp",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: 512,
            lastModifiedUtc: nowUtc.AddHours(-25),
            isEligible: true);

        var recentCandidate = new CleanupCandidate(
            filePath: @"C:\Users\Demo\AppData\Local\Temp\recent.tmp",
            category: CleanupCategory.UserTemporaryFiles,
            sizeBytes: 512,
            lastModifiedUtc: nowUtc.AddHours(-2),
            isEligible: true);

        Assert.True(oldCandidate.MeetsAgeThreshold(TimeSpan.FromHours(24), nowUtc));
        Assert.False(recentCandidate.MeetsAgeThreshold(TimeSpan.FromHours(24), nowUtc));
    }
}
