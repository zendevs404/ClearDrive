using ClearDrive.Core.Enums;
using ClearDrive.Core.Options;
using ClearDrive.Infrastructure.Storage;
using Xunit;

namespace ClearDrive.Infrastructure.Tests;

public sealed class DriveEligibilityPolicyTests
{
    private readonly DriveEligibilityPolicy _policy = new();

    [Fact]
    public void ReadyFixedDrive_IsIncludedByDefault()
    {
        var probe = CreateProbe(@"C:\", DriveKind.Fixed, isReady: true);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var result = _policy.Evaluate(probe, DriveScopeOptions.Default, seen);

        Assert.True(result.IsEligible);
        Assert.Equal(@"C:\", result.NormalizedRoot);
        Assert.Null(result.Skipped);
    }

    [Fact]
    public void ReadyRemovableDrive_IsIncludedByDefault()
    {
        var probe = CreateProbe(@"E:\", DriveKind.Removable, isReady: true);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var result = _policy.Evaluate(probe, DriveScopeOptions.Default, seen);

        Assert.True(result.IsEligible);
        Assert.Null(result.Skipped);
    }

    [Fact]
    public void RemovableDrive_ExcludedWhenDisabledInOptions()
    {
        var probe = CreateProbe(@"E:\", DriveKind.Removable, isReady: true);
        var options = DriveScopeOptions.Default with { IncludeRemovableDrives = false };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var result = _policy.Evaluate(probe, options, seen);

        Assert.False(result.IsEligible);
        Assert.NotNull(result.Skipped);
        Assert.False(result.Skipped.IsError);
    }

    [Theory]
    [InlineData(DriveKind.Network)]
    [InlineData(DriveKind.Optical)]
    [InlineData(DriveKind.Ram)]
    [InlineData(DriveKind.Unknown)]
    public void ExcludedDriveKinds_AreRejectedByDefault(DriveKind driveKind)
    {
        var probe = CreateProbe(@"Z:\", driveKind, isReady: true);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var result = _policy.Evaluate(probe, DriveScopeOptions.Default, seen);

        Assert.False(result.IsEligible);
        Assert.NotNull(result.Skipped);
        Assert.False(result.Skipped.IsError);
    }

    [Fact]
    public void NotReadyDrive_IsExcludedSafely()
    {
        var probe = CreateProbe(@"F:\", DriveKind.Removable, isReady: false);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var result = _policy.Evaluate(probe, DriveScopeOptions.Default, seen);

        Assert.False(result.IsEligible);
        Assert.NotNull(result.Skipped);
        Assert.False(result.Skipped.IsError);
    }

    [Fact]
    public void DuplicateNormalizedRootPath_IsDeduplicated()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var first = CreateProbe(@"C:\", DriveKind.Fixed, isReady: true);
        var duplicate = CreateProbe("c:/", DriveKind.Fixed, isReady: true);

        var firstResult = _policy.Evaluate(first, DriveScopeOptions.Default, seen);
        var duplicateResult = _policy.Evaluate(duplicate, DriveScopeOptions.Default, seen);

        Assert.True(firstResult.IsEligible);
        Assert.False(duplicateResult.IsEligible);
        Assert.NotNull(duplicateResult.Skipped);
        Assert.Contains("Duplicate", duplicateResult.Skipped.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void InvalidCapacityMetadata_IsRejectedAsErrorSkip()
    {
        var invalidProbe = new SystemDriveProbe(
            Name: @"D:\",
            RootPath: @"D:\",
            DriveKind: DriveKind.Fixed,
            IsReady: true,
            VolumeLabel: "Broken",
            FileSystem: "NTFS",
            TotalSizeBytes: 1_000,
            TotalFreeSpaceBytes: 2_000,
            AvailableFreeSpaceBytes: 500);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = _policy.Evaluate(invalidProbe, DriveScopeOptions.Default, seen);

        Assert.False(result.IsEligible);
        Assert.NotNull(result.Skipped);
        Assert.True(result.Skipped.IsError);
    }

    private static SystemDriveProbe CreateProbe(string root, DriveKind kind, bool isReady) =>
        new(
            Name: root,
            RootPath: root,
            DriveKind: kind,
            IsReady: isReady,
            VolumeLabel: "Volume",
            FileSystem: "NTFS",
            TotalSizeBytes: 100_000_000,
            TotalFreeSpaceBytes: 40_000_000,
            AvailableFreeSpaceBytes: 35_000_000);
}
