using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Resolves and validates the active user's temporary directory via <see cref="Path.GetTempPath"/>.
/// Never blindly trusts arbitrary environment overrides without canonical, root, protected-path,
/// and reparse-point validation.
/// </summary>
public sealed class UserTempTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly Func<string> _tempPathResolver;

    public UserTempTargetProvider(
        IPathSafetyValidator pathValidator,
        Func<string>? tempPathResolver = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _tempPathResolver = tempPathResolver ?? Path.GetTempPath;
    }

    public CleanupCategory Category => CleanupCategory.UserTemporaryFiles;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        string rawTempPath;
        try
        {
            rawTempPath = _tempPathResolver();
        }
        catch (Exception ex)
        {
            return
            [
                new CleanupTarget(
                    targetId: "user-temp",
                    displayName: "User Temporary Files",
                    category: Category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: true,
                    isAvailable: false,
                    minimumFileAgeDays: minimumFileAgeDays,
                    maximumDirectoryDepth: maximumDirectoryDepth,
                    filePatterns: ["*"],
                    description: "Current user's resolved temporary folder (%TEMP%).",
                    targetStatus: CleanupTargetStatus.Unavailable,
                    statusReason: $"Could not resolve user temp directory: {ex.GetType().Name}.")
            ];
        }

        var validation = _pathValidator.ValidateTargetRoot(rawTempPath);

        return
        [
            new CleanupTarget(
                targetId: "user-temp",
                displayName: "User Temporary Files",
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: validation.IsValid,
                minimumFileAgeDays: minimumFileAgeDays,
                maximumDirectoryDepth: maximumDirectoryDepth,
                filePatterns: ["*"],
                description: "Current user's resolved temporary directory (%TEMP%).",
                targetStatus: validation.IsValid ? CleanupTargetStatus.Available : validation.FailureStatus,
                statusReason: validation.Reason)
        ];
    }
}
