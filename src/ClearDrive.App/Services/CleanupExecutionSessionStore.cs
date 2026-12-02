using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Execution;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Singleton WinUI 3 session store wrapping <see cref="CleanupExecutionCoordinator"/>,
/// dispatching updates onto the UI thread and refreshing Phase 2 drive inventory after cleanup.
/// </summary>
public sealed class CleanupExecutionSessionStore : ICleanupExecutionSessionStore
{
    private readonly CleanupExecutionCoordinator _coordinator;
    private readonly IDriveScopeStateService _scopeStateService;
    private readonly IDriveInventoryStore _driveInventoryStore;
    private DispatcherQueue? _dispatcherQueue;

    public CleanupExecutionSessionStore(
        CleanupExecutionCoordinator coordinator,
        IDriveScopeStateService scopeStateService,
        IDriveInventoryStore driveInventoryStore)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _scopeStateService = scopeStateService ?? throw new ArgumentNullException(nameof(scopeStateService));
        _driveInventoryStore = driveInventoryStore ?? throw new ArgumentNullException(nameof(driveInventoryStore));

        _coordinator.StateChanged += OnCoordinatorStateChanged;
        _coordinator.ProgressUpdated += OnCoordinatorProgressUpdated;
    }

    public bool IsPlanning => _coordinator.IsPlanning;

    public bool IsExecuting => _coordinator.IsExecuting;

    public CleanupPlan? CurrentPlan => _coordinator.CurrentPlan;

    public CleanupProgress? CurrentProgress => _coordinator.CurrentProgress;

    public CleanupResult? LastResult => _coordinator.LastResult;

    public string? LastErrorMessage => _coordinator.LastErrorMessage;

    public event EventHandler? StateChanged;

    public event EventHandler<CleanupProgress>? ProgressUpdated;

    public void AttachDispatcher(DispatcherQueue dispatcherQueue)
    {
        _dispatcherQueue = dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
    }

    public Task<CleanupPlan?> GeneratePlanAsync(
        ScanResult scanResult,
        IReadOnlyCollection<string> selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken = default) =>
        _coordinator.GeneratePlanAsync(scanResult, selectedCandidateIds, policy, cancellationToken);

    public async Task<CleanupResult?> ExecuteConfirmedPlanAsync(
        CleanupPlan confirmedPlan,
        CancellationToken cancellationToken = default)
    {
        CleanupResult? result = await _coordinator
            .ExecuteConfirmedPlanAsync(confirmedPlan, _scopeStateService.CurrentOptions, cancellationToken)
            .ConfigureAwait(false);

        if (result is not null)
        {
            // Refresh live Phase 2 drive capacities so Dashboard & Drives reflect current free space.
            _ = _driveInventoryStore.RefreshAsync();
        }

        return result;
    }

    public void CancelActiveCleanup() => _coordinator.CancelActiveCleanup();

    public void ClearCurrentPlan() => _coordinator.ClearCurrentPlan();

    private void OnCoordinatorStateChanged(object? sender, EventArgs e)
    {
        DispatchToUi(() => StateChanged?.Invoke(this, EventArgs.Empty));
    }

    private void OnCoordinatorProgressUpdated(object? sender, CleanupProgress progress)
    {
        DispatchToUi(() => ProgressUpdated?.Invoke(this, progress));
    }

    private void DispatchToUi(Action action)
    {
        DispatcherQueue? queue = _dispatcherQueue;
        if (queue is not null && !queue.HasThreadAccess)
        {
            queue.TryEnqueue(() => action());
        }
        else
        {
            action();
        }
    }
}
