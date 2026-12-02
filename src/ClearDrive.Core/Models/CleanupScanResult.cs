namespace ClearDrive.Core.Models;

/// <summary>
/// Immutable result returned by <see cref="Interfaces.ICleanupScanner"/> after a dry-run scan.
/// </summary>
public sealed class CleanupScanResult
{
    public CleanupScanResult(
        IReadOnlyList<DriveSnapshot> scannedDrives,
        IReadOnlyList<CleanupCandidate> candidates,
        DateTimeOffset completedAtUtc,
        IReadOnlyList<string>? warnings = null)
    {
        ScannedDrives = scannedDrives ?? throw new ArgumentNullException(nameof(scannedDrives));
        Candidates = candidates ?? throw new ArgumentNullException(nameof(candidates));
        CompletedAtUtc = completedAtUtc.ToUniversalTime();
        Warnings = warnings ?? Array.Empty<string>();
    }

    public IReadOnlyList<DriveSnapshot> ScannedDrives { get; }

    public IReadOnlyList<CleanupCandidate> Candidates { get; }

    public DateTimeOffset CompletedAtUtc { get; }

    public IReadOnlyList<string> Warnings { get; }

    public int EligibleCount => Candidates.Count(c => c.IsEligible);

    public int SkippedCount => Candidates.Count(c => !c.IsEligible);

    public long EstimatedRecoverableBytes => Candidates.Where(c => c.IsEligible).Sum(c => c.SizeBytes);

    public static CleanupScanResult Empty(DateTimeOffset? timestampUtc = null) =>
        new(
            Array.Empty<DriveSnapshot>(),
            Array.Empty<CleanupCandidate>(),
            timestampUtc ?? DateTimeOffset.UtcNow);
}
