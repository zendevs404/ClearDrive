using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Resolves and validates the exact <c>&lt;WindowsDirectory&gt;\Temp</c> location using
/// <see cref="Environment.SpecialFolder.Windows"/> without requesting administrator privileges.
/// </summary>
public sealed class WindowsTempTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly Func<string> _windowsDirectoryResolver;

    public WindowsTempTargetProvider(
        IPathSafetyValidator pathValidator,
        Func<string>? windowsDirectoryResolver = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _windowsDirectoryResolver = windowsDirectoryResolver
            ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.Windows));
    }

    public CleanupCategory Category => CleanupCategory.WindowsTemporaryFiles;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        string windowsDir = _windowsDirectoryResolver();
        if (string.IsNullOrWhiteSpace(windowsDir))
        {
            return
            [
                new CleanupTarget(
                    targetId: "windows-temp",
                    displayName: "Windows Temporary Files",
                    category: Category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: true,
                    isAvailable: false,
                    minimumFileAgeDays: minimumFileAgeDays,
                    maximumDirectoryDepth: maximumDirectoryDepth,
                    filePatterns: ["*"],
                    description: "Windows operating system Temp subfolder (<Windows>\\Temp).",
                    targetStatus: CleanupTargetStatus.Unavailable,
                    statusReason: "Windows directory could not be resolved on this platform.")
            ];
        }

        string rawWindowsTemp = Path.Combine(windowsDir, "Temp");
        var validation = _pathValidator.ValidateTargetRoot(rawWindowsTemp);

        // Confirm the canonical target ends specifically in "\Temp" under the resolved Windows root.
        bool isExactWindowsTemp = validation.IsValid &&
            string.Equals(Path.GetFileName(validation.CanonicalPath), "Temp", StringComparison.OrdinalIgnoreCase);

        return
        [
            new CleanupTarget(
                targetId: "windows-temp",
                displayName: "Windows Temporary Files",
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: isExactWindowsTemp,
                minimumFileAgeDays: minimumFileAgeDays,
                maximumDirectoryDepth: maximumDirectoryDepth,
                filePatterns: ["*"],
                description: "Approved Windows Temp subfolder (<Windows>\\Temp); inaccessible entries are skipped without elevating.",
                targetStatus: isExactWindowsTemp
                    ? CleanupTargetStatus.Available
                    : validation.IsValid ? CleanupTargetStatus.RejectedProtectedPath : validation.FailureStatus,
                statusReason: isExactWindowsTemp
                    ? null
                    : validation.Reason ?? "Resolved path does not match the exact Windows Temp folder.")
        ];
    }
}
