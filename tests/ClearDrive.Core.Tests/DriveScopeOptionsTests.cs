using ClearDrive.Core.Enums;
using ClearDrive.Core.Options;
using Xunit;

namespace ClearDrive.Core.Tests;

public sealed class DriveScopeOptionsTests
{
    [Fact]
    public void DefaultOptions_IncludeLocalFixedAndRemovable_AndExcludeNetworkAndOptical()
    {
        DriveScopeOptions options = DriveScopeOptions.Default;

        Assert.True(options.AllMountedLocalVolumes);
        Assert.True(options.IncludeFixedDrives);
        Assert.True(options.IncludeRemovableDrives);
        Assert.True(options.ExcludeNetworkDrives);
        Assert.True(options.ExcludeOpticalDrives);
    }

    [Theory]
    [InlineData(DriveKind.Fixed, true)]
    [InlineData(DriveKind.Removable, true)]
    [InlineData(DriveKind.Network, false)]
    [InlineData(DriveKind.Optical, false)]
    [InlineData(DriveKind.Ram, false)]
    [InlineData(DriveKind.Unknown, false)]
    public void DefaultOptions_EvaluateDriveKindEligibility_Correctly(DriveKind kind, bool expectedEligible)
    {
        DriveScopeOptions options = DriveScopeOptions.Default;

        Assert.Equal(expectedEligible, options.IsDriveKindEligible(kind));
    }

    [Fact]
    public void CustomOptions_CanExcludeRemovableDrives()
    {
        DriveScopeOptions options = DriveScopeOptions.Default with
        {
            IncludeRemovableDrives = false
        };

        Assert.True(options.IsDriveKindEligible(DriveKind.Fixed));
        Assert.False(options.IsDriveKindEligible(DriveKind.Removable));
        Assert.Equal("Fixed local volumes only", options.ToSummaryText());
    }

    [Fact]
    public void CustomOptions_CanExcludeFixedDrives()
    {
        DriveScopeOptions options = DriveScopeOptions.Default with
        {
            IncludeFixedDrives = false
        };

        Assert.False(options.IsDriveKindEligible(DriveKind.Fixed));
        Assert.True(options.IsDriveKindEligible(DriveKind.Removable));
        Assert.Equal("Removable volumes only", options.ToSummaryText());
    }
}
