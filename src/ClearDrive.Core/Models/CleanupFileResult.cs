using ClearDrive.Core.Enums;

namespace ClearDrive.Core.Models;

/// <summary>
/// Detailed per-file outcome recorded during Phase 4 sequential cleanup execution.
/// </summary>
public sealed record CleanupFileResult(
    string CandidateId,
    string FileName,
    string FilePath,
    string DriveId,
    CleanupCategory Category,
    long OriginalSizeBytes,
    CleanupItemStatus Status,
    string Reason,
    int? ErrorCode,
    string? ErrorMessage,
    DateTimeOffset CompletedAtUtc);
