using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Targets;

/// <summary>
/// Isolated provider for the verified DirectX shader cache directory
/// (<c>LocalApplicationData\D3DSCache</c>). Reports unavailable/not-found honestly when absent.
/// </summary>
public sealed class ShaderCacheTargetProvider : ICleanupTargetProvider
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly Func<string> _localAppDataResolver;

    public ShaderCacheTargetProvider(
        IPathSafetyValidator pathValidator,
        Func<string>? localAppDataResolver = null)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _localAppDataResolver = localAppDataResolver
            ?? (() => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }

    public CleanupCategory Category => CleanupCategory.ShaderCache;

    public bool IsSupportedInCurrentPhase => true;

    public IReadOnlyList<CleanupTarget> ResolveTargets(int minimumFileAgeDays, int maximumDirectoryDepth)
    {
        string localAppData = _localAppDataResolver();
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return
            [
                new CleanupTarget(
                    targetId: "directx-shader-cache",
                    displayName: "DirectX Shader Cache",
                    category: Category,
                    rootPath: string.Empty,
                    driveId: string.Empty,
                    isEnabled: true,
                    isAvailable: false,
                    minimumFileAgeDays: minimumFileAgeDays,
                    maximumDirectoryDepth: Math.Min(maximumDirectoryDepth, 4),
                    filePatterns: ["*"],
                    description: "Verified DirectX compiled shader cache (LocalApplicationData\\D3DSCache).",
                    targetStatus: CleanupTargetStatus.Unavailable,
                    statusReason: "LocalApplicationData could not be resolved.")
            ];
        }

        string shaderCacheDir = Path.Combine(localAppData, "D3DSCache");
        var validation = _pathValidator.ValidateTargetRoot(shaderCacheDir);

        return
        [
            new CleanupTarget(
                targetId: "directx-shader-cache",
                displayName: "DirectX Shader Cache",
                category: Category,
                rootPath: validation.CanonicalPath,
                driveId: validation.DriveId,
                isEnabled: true,
                isAvailable: validation.IsValid,
                minimumFileAgeDays: minimumFileAgeDays,
                maximumDirectoryDepth: Math.Min(maximumDirectoryDepth, 4),
                filePatterns: ["*"],
                description: "Verified DirectX compiled shader cache (LocalApplicationData\\D3DSCache).",
                targetStatus: validation.IsValid ? CleanupTargetStatus.Available : validation.FailureStatus,
                statusReason: validation.Reason)
        ];
    }
}
