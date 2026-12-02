using ClearDrive.Core.Models;

namespace ClearDrive.Core.Interfaces;

/// <summary>
/// Generates a validated, rechecked Phase 4 <see cref="CleanupPlan"/> from a fresh Phase 3 scan result
/// and an explicit user candidate selection. Never mutates or deletes any files.
/// </summary>
public interface ICleanupPlanner
{
    Task<CleanupPlan> CreatePlanAsync(
        ScanResult scanResult,
        IReadOnlyCollection<string> selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken = default);
}
