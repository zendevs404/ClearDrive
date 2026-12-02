using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Executes sequential, user-confirmed, revalidated Phase 4 cleanup operations.
/// Refuses unconfirmed plans, enforces idempotency, and supports cooperative cancellation.
/// </summary>
public interface ICleanupExecutor
{
    Task<CleanupResult> ExecuteAsync(
        CleanupPlan plan,
        IProgress<CleanupProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
