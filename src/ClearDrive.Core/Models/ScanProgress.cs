using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Throttled progress snapshot emitted during an active non-destructive scan.
/// <see cref="ProgressPercentage"/> remains <c>null</c> whenever total file count is unknown.
/// </summary>
public sealed record ScanProgress(
    string CurrentDrive,
    CleanupCategory CurrentCategory,
    string CurrentCategoryName,
    string CurrentDirectory,
    int FilesInspected,
    int CandidatesFound,
    long CandidateBytes,
    int FilesSkipped,
    int DirectoriesSkipped,
    double? ProgressPercentage = null);
