using System.Collections.Concurrent;
using System.Diagnostics;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Execution;

/// <summary>
/// Local-only structured audit entry for a single Phase 4 cleanup operation.
/// Deliberately omits full personal file paths from routine debug output.
/// </summary>
public sealed record CleanupAuditEntry(
    string CleanupSessionId,
    string PlanId,
    DateTimeOffset TimestampUtc,
    CleanupCategory Category,
    string DriveId,
    string CandidateId,
    CleanupItemStatus Status,
    string Reason,
    int? ErrorCode,
    long LogicalDeletedBytes);

/// <summary>
/// Local-only structured cleanup audit logger capturing per-item outcomes for the active session.
/// Never transmits paths or metadata to external services.
/// </summary>
public sealed class CleanupAuditLogger
{
    private readonly ConcurrentQueue<CleanupAuditEntry> _entries = new();

    public IReadOnlyList<CleanupAuditEntry> GetSessionEntries(string cleanupSessionId) =>
        _entries.Where(e => string.Equals(e.CleanupSessionId, cleanupSessionId, StringComparison.Ordinal)).ToArray();

    public void RecordFileOutcome(string cleanupSessionId, string planId, CleanupFileResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        long logicalDeleted = result.Status == CleanupItemStatus.Deleted ? result.OriginalSizeBytes : 0L;
        var entry = new CleanupAuditEntry(
            CleanupSessionId: cleanupSessionId,
            PlanId: planId,
            TimestampUtc: result.CompletedAtUtc,
            Category: result.Category,
            DriveId: result.DriveId,
            CandidateId: result.CandidateId,
            Status: result.Status,
            Reason: result.Reason,
            ErrorCode: result.ErrorCode,
            LogicalDeletedBytes: logicalDeleted);

        _entries.Enqueue(entry);

        // Technical diagnostic log intentionally avoids logging full personal user paths.
        Debug.WriteLine(
            $"[ClearDrive.Cleanup] Session={cleanupSessionId} Plan={planId} Drive={result.DriveId} Category={result.Category} Candidate={result.CandidateId} Status={result.Status} Error={result.ErrorCode?.ToString() ?? "None"} DeletedBytes={logicalDeleted}");
    }
}
