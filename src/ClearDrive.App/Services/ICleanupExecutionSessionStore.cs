using ClearDrive.Core.Models;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Shared application-level Phase 4 cleanup planning & execution session store
/// marshaling progress and completion updates onto the WinUI 3 UI thread.
/// </summary>
public interface ICleanupExecutionSessionStore
{
    bool IsPlanning { get; }

    bool IsExecuting { get; }

    CleanupPlan? CurrentPlan { get; }

    CleanupProgress? CurrentProgress { get; }

    CleanupResult? LastResult { get; }

    string? LastErrorMessage { get; }

    event EventHandler? StateChanged;

    event EventHandler<CleanupProgress>? ProgressUpdated;

    void AttachDispatcher(DispatcherQueue dispatcherQueue);

    Task<CleanupPlan?> GeneratePlanAsync(
        ScanResult scanResult,
        IReadOnlyCollection<string> selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken = default);

    Task<CleanupResult?> ExecuteConfirmedPlanAsync(
        CleanupPlan confirmedPlan,
        CancellationToken cancellationToken = default);

    void CancelActiveCleanup();

    void ClearCurrentPlan();
}
