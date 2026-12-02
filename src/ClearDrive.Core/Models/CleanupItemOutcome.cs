using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Represents the per-item outcome recorded during a future cleanup execution.
/// </summary>
public sealed record CleanupItemOutcome(
    string FilePath,
    CleanupCategory Category,
    long BytesRecovered,
    CleanupOperationStatus Status,
    CleanupSkipReason SkipReason = CleanupSkipReason.None,
    string? Message = null);
