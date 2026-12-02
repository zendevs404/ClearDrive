using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Performs non-destructive, read-only scanning of explicitly approved temporary and cache directories.
/// Never deletes, modifies, moves, or alters file timestamps or permissions.
/// </summary>
public interface ICleanupScanner
{
    Task<ScanResult> ScanAsync(
        ScanRequest request,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
