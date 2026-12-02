using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Live progress update emitted during sequential cleanup execution based strictly on processed items.
/// </summary>
public sealed record CleanupProgress(
    string CurrentFileName,
    CleanupCategory CurrentCategory,
    string CurrentDriveId,
    int ProcessedCount,
    int TotalCount,
    int DeletedCount,
    int PendingRemovalCount,
    int SkippedCount,
    int FailedCount,
    long EstimatedBytes,
    long DeletedBytes,
    double ProgressPercentage);
