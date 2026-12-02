using System.Diagnostics;
using System.Security;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Scanning;

/// <summary>
/// Counters and warnings accumulated while traversing a single approved <see cref="CleanupTarget"/>.
/// </summary>
public sealed class TargetScanMetrics
{
    public int FilesInspected { get; set; }

    public int CandidatesFound { get; set; }

    public long CandidateBytes { get; set; }

    public int SkippedFiles { get; set; }

    public int SkippedDirectories { get; set; }

    public int ReparsePointsSkipped { get; set; }

    public int InaccessibleCount { get; set; }

    public int MetadataErrors { get; set; }

    public bool ReachedCandidateLimit { get; set; }

    public bool TargetDisconnected { get; set; }

    public List<string> Warnings { get; } = [];
}

/// <summary>
/// Controlled, explicit breadth-first directory enumerator backed by <see cref="EnumerationOptions"/>.
/// Never blindly recurses, never follows symbolic links or junctions, enforces strict canonical
/// containment via <see cref="IPathSafetyValidator"/>, and isolates recoverable filesystem errors.
/// </summary>
public sealed class FileSystemEnumerator
{
    private readonly IPathSafetyValidator _pathValidator;
    private readonly FileMetadataReader _metadataReader;
    private readonly CandidateEligibilityEvaluator _eligibilityEvaluator;

    public FileSystemEnumerator(
        IPathSafetyValidator pathValidator,
        FileMetadataReader metadataReader,
        CandidateEligibilityEvaluator eligibilityEvaluator)
    {
        _pathValidator = pathValidator ?? throw new ArgumentNullException(nameof(pathValidator));
        _metadataReader = metadataReader ?? throw new ArgumentNullException(nameof(metadataReader));
        _eligibilityEvaluator = eligibilityEvaluator ?? throw new ArgumentNullException(nameof(eligibilityEvaluator));
    }

    public TargetScanMetrics EnumerateTarget(
        CleanupTarget target,
        int minimumFileAgeDays,
        int maximumDirectoryDepth,
        int remainingCandidateBudget,
        DateTimeOffset referenceUtc,
        List<CleanupCandidate> candidateSink,
        Action<string, TargetScanMetrics>? onDirectoryOrBatchVisited,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(candidateSink);

        var metrics = new TargetScanMetrics();
        if (!target.IsAvailable || string.IsNullOrWhiteSpace(target.RootPath))
        {
            return metrics;
        }

        // Revalidate target root immediately before enumeration (TOCTOU + reparse-point check).
        var rootValidation = _pathValidator.ValidateTargetRoot(target.RootPath);
        if (!rootValidation.IsValid)
        {
            metrics.SkippedDirectories++;
            if (rootValidation.FailureStatus == CleanupTargetStatus.RejectedReparsePoint)
            {
                metrics.ReparsePointsSkipped++;
            }

            metrics.Warnings.Add($"{target.DisplayName}: {rootValidation.Reason ?? "Target is unavailable."}");
            return metrics;
        }

        string approvedRoot = rootValidation.CanonicalPath;
        int effectiveMaxDepth = Math.Min(target.MaximumDirectoryDepth, maximumDirectoryDepth);

        // Non-recursive EnumerationOptions: we control subdirectory queuing manually after inspecting ReparsePoint attributes.
        var singleLevelOptions = new EnumerationOptions
        {
            RecurseSubdirectories = false,
            IgnoreInaccessible = false,
            ReturnSpecialDirectories = false,
            AttributesToSkip = 0
        };

        var pendingDirectories = new Queue<(string DirectoryPath, int Depth)>();
        pendingDirectories.Enqueue((approvedRoot, 0));

        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (remainingCandidateBudget <= 0)
            {
                metrics.ReachedCandidateLimit = true;
                break;
            }

            (string currentDir, int depth) = pendingDirectories.Dequeue();

            // Verify drive/root still exists to detect mid-scan drive disconnection gracefully.
            if (!Directory.Exists(approvedRoot))
            {
                metrics.TargetDisconnected = true;
                metrics.Warnings.Add($"Volume {target.DriveId} or target '{target.DisplayName}' became unavailable during scanning.");
                break;
            }

            onDirectoryOrBatchVisited?.Invoke(currentDir, metrics);

            // 1. Enumerate regular files in current directory lazily.
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(currentDir, "*", singleLevelOptions);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException)
            {
                metrics.SkippedDirectories++;
                metrics.InaccessibleCount++;
                Debug.WriteLine($"[ClearDrive] Inaccessible directory skipped: '{currentDir}' ({ex.Message})");
                continue;
            }
            catch (Exception ex) when (ex is DirectoryNotFoundException or PathTooLongException or IOException)
            {
                metrics.SkippedDirectories++;
                if (!Directory.Exists(approvedRoot))
                {
                    metrics.TargetDisconnected = true;
                    metrics.Warnings.Add($"Volume {target.DriveId} disconnected while scanning '{target.DisplayName}'.");
                    break;
                }

                Debug.WriteLine($"[ClearDrive] Skipped directory '{currentDir}': {ex.GetType().Name} - {ex.Message}");
                continue;
            }

            try
            {
                foreach (string filePath in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (remainingCandidateBudget <= 0)
                    {
                        metrics.ReachedCandidateLimit = true;
                        break;
                    }

                    metrics.FilesInspected++;

                    var childValidation = _pathValidator.ValidateChildEntry(approvedRoot, filePath, isDirectory: false);
                    if (!childValidation.IsSafe)
                    {
                        metrics.SkippedFiles++;
                        if (childValidation.SkipReason == CleanupSkipReason.ReparsePointOrSymlink)
                        {
                            metrics.ReparsePointsSkipped++;
                        }

                        continue;
                    }

                    (FileMetadataReadOutcome readOutcome, FileMetadataSnapshot? metadata, _) =
                        _metadataReader.TryReadMetadata(childValidation.CanonicalPath);

                    if (readOutcome != FileMetadataReadOutcome.Success || metadata is null)
                    {
                        metrics.SkippedFiles++;
                        switch (readOutcome)
                        {
                            case FileMetadataReadOutcome.ReparsePoint:
                                metrics.ReparsePointsSkipped++;
                                break;
                            case FileMetadataReadOutcome.AccessDenied:
                                metrics.InaccessibleCount++;
                                break;
                            case FileMetadataReadOutcome.IoError or FileMetadataReadOutcome.PathTooLong:
                                metrics.MetadataErrors++;
                                break;
                        }

                        continue;
                    }

                    var evaluation = _eligibilityEvaluator.Evaluate(
                        metadata,
                        minimumFileAgeDays,
                        target.FilePatterns,
                        referenceUtc);

                    if (!evaluation.IsCandidate)
                    {
                        metrics.SkippedFiles++;
                        continue;
                    }

                    var candidate = new CleanupCandidate(
                        candidateId: Guid.NewGuid().ToString("N"),
                        filePath: metadata.FullPath,
                        driveId: target.DriveId,
                        category: target.Category,
                        sizeBytes: metadata.SizeBytes,
                        lastModifiedUtc: metadata.LastWriteTimeUtc,
                        ageDays: evaluation.AgeDays,
                        fileAttributes: metadata.Attributes,
                        isEligibleForReview: true,
                        approvedRootPath: approvedRoot,
                        fileIdentity: metadata.FileIdentity);

                    candidateSink.Add(candidate);
                    metrics.CandidatesFound++;
                    metrics.CandidateBytes = checked(metrics.CandidateBytes + metadata.SizeBytes);
                    remainingCandidateBudget--;

                    if (metrics.FilesInspected % 64 == 0)
                    {
                        onDirectoryOrBatchVisited?.Invoke(currentDir, metrics);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException or DirectoryNotFoundException or PathTooLongException)
            {
                metrics.MetadataErrors++;
                Debug.WriteLine($"[ClearDrive] Enumeration interrupted in '{currentDir}': {ex.GetType().Name} - {ex.Message}");
            }

            if (metrics.ReachedCandidateLimit || metrics.TargetDisconnected || depth >= effectiveMaxDepth)
            {
                continue;
            }

            // 2. Enumerate immediate subdirectories and enqueue only validated, non-reparse-point folders.
            IEnumerable<string> subDirectories;
            try
            {
                subDirectories = Directory.EnumerateDirectories(currentDir, "*", singleLevelOptions);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException)
            {
                metrics.SkippedDirectories++;
                metrics.InaccessibleCount++;
                continue;
            }
            catch (Exception ex) when (ex is DirectoryNotFoundException or PathTooLongException or IOException)
            {
                metrics.SkippedDirectories++;
                continue;
            }

            try
            {
                foreach (string subDir in subDirectories)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var dirValidation = _pathValidator.ValidateChildEntry(approvedRoot, subDir, isDirectory: true);
                    if (!dirValidation.IsSafe)
                    {
                        metrics.SkippedDirectories++;
                        if (dirValidation.SkipReason == CleanupSkipReason.ReparsePointOrSymlink)
                        {
                            metrics.ReparsePointsSkipped++;
                        }

                        continue;
                    }

                    pendingDirectories.Enqueue((dirValidation.CanonicalPath, depth + 1));
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or SecurityException or IOException or DirectoryNotFoundException or PathTooLongException)
            {
                metrics.SkippedDirectories++;
                Debug.WriteLine($"[ClearDrive] Subdirectory listing interrupted in '{currentDir}': {ex.GetType().Name} - {ex.Message}");
            }
        }

        return metrics;
    }
}
