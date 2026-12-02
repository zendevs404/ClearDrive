using ClearDrive.Core.Enums;
using ClearDrive.Infrastructure.Cleanup.Scanning;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class CandidateEligibilityEvaluatorTests
{
    private readonly CandidateEligibilityEvaluator _evaluator = new();
    private readonly DateTimeOffset _nowUtc = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FileOlderThanSevenDays_IsEligibleCandidate()
    {
        var meta = CreateMeta("old.tmp", _nowUtc.AddDays(-8));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["*"], _nowUtc);

        Assert.True(result.IsCandidate);
        Assert.True(result.AgeDays >= 8d);
        Assert.Equal(CleanupSkipReason.None, result.SkipReason);
    }

    [Fact]
    public void FileExactlyAtSevenDayBoundary_IsEligibleCandidate()
    {
        var meta = CreateMeta("boundary.tmp", _nowUtc.AddDays(-7));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["*"], _nowUtc);

        Assert.True(result.IsCandidate);
        Assert.Equal(7d, result.AgeDays, precision: 3);
    }

    [Fact]
    public void FileNewerThanSevenDays_IsExcluded()
    {
        var meta = CreateMeta("recent.tmp", _nowUtc.AddDays(-6).AddHours(-23));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["*"], _nowUtc);

        Assert.False(result.IsCandidate);
        Assert.Equal(CleanupSkipReason.FileTooRecent, result.SkipReason);
    }

    [Fact]
    public void FutureModificationTimestamp_IsRejected()
    {
        var meta = CreateMeta("future.tmp", _nowUtc.AddMinutes(5));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 0, ["*"], _nowUtc);

        Assert.False(result.IsCandidate);
        Assert.Equal(CleanupSkipReason.FileTooRecent, result.SkipReason);
    }

    [Fact]
    public void InvalidAncientTimestamp_IsRejected()
    {
        var meta = CreateMeta("corrupt-date.tmp", new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["*"], _nowUtc);

        Assert.False(result.IsCandidate);
    }

    [Theory]
    [InlineData(1, 2, true)]
    [InlineData(3, 2, false)]
    [InlineData(14, 15, true)]
    [InlineData(30, 29, false)]
    public void DifferentAgeThresholds_EvaluateAccurately(int thresholdDays, int fileAgeDays, bool expected)
    {
        var meta = CreateMeta("sample.tmp", _nowUtc.AddDays(-fileAgeDays));

        var result = _evaluator.Evaluate(meta, thresholdDays, ["*"], _nowUtc);

        Assert.Equal(expected, result.IsCandidate);
    }

    [Theory]
    [InlineData("thumbcache_256.db", true)]
    [InlineData("THUMBCACHE_1024.DB", true)]
    [InlineData("iconcache_256.db", false)]
    [InlineData("explorer_settings.dat", false)]
    public void ThumbnailCachePattern_MatchesOnlyThumbcacheFiles(string fileName, bool expected)
    {
        var meta = CreateMeta(fileName, _nowUtc.AddDays(-20));

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["thumbcache_*.db"], _nowUtc);

        Assert.Equal(expected, result.IsCandidate);
    }

    [Fact]
    public void ReparsePointAttribute_IsAlwaysRejected()
    {
        var meta = CreateMeta("symlink.tmp", _nowUtc.AddDays(-30), FileAttributes.ReparsePoint);

        var result = _evaluator.Evaluate(meta, minimumFileAgeDays: 7, ["*"], _nowUtc);

        Assert.False(result.IsCandidate);
        Assert.Equal(CleanupSkipReason.ReparsePointOrSymlink, result.SkipReason);
    }

    private static FileMetadataSnapshot CreateMeta(
        string fileName,
        DateTimeOffset modifiedUtc,
        FileAttributes attributes = FileAttributes.Normal) =>
        new(
            FileName: fileName,
            FullPath: Path.Combine(@"C:\Temp", fileName),
            DirectoryPath: @"C:\Temp",
            Extension: Path.GetExtension(fileName),
            SizeBytes: 4096,
            LastWriteTimeUtc: modifiedUtc,
            Attributes: attributes);
}
