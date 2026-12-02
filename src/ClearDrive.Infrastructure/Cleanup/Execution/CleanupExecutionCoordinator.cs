using System.Diagnostics;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;

namespace ClearDrive.Infrastructure.Cleanup.Execution;

/// <summary>
/// Thread-safe, UI-agnostic coordinator managing Phase 4 cleanup planning,
/// single-flight execution, cancellation, observed volume free-space measurement,
/// and result preservation. Wrapped by ClearDrive.App's CleanupExecutionSessionStore.
/// </summary>
public sealed class CleanupExecutionCoordinator
{
    private readonly ICleanupPlanner _planner;
    private readonly ICleanupExecutor _executor;
    private readonly IDriveDiscoveryService _driveDiscoveryService;
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private readonly object _stateLock = new();

    private CancellationTokenSource? _activeCts;
    private bool _isPlanning;
    private bool _isExecuting;
    private CleanupPlan? _currentPlan;
    private CleanupProgress? _currentProgress;
    private CleanupResult? _lastResult;
    private string? _lastErrorMessage;

    public CleanupExecutionCoordinator(
        ICleanupPlanner planner,
        ICleanupExecutor executor,
        IDriveDiscoveryService driveDiscoveryService)
    {
        _planner = planner ?? throw new ArgumentNullException(nameof(planner));
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
        _driveDiscoveryService = driveDiscoveryService ?? throw new ArgumentNullException(nameof(driveDiscoveryService));
    }

    public event EventHandler? StateChanged;

    public event EventHandler<CleanupProgress>? ProgressUpdated;

    public bool IsPlanning
    {
        get { lock (_stateLock) { return _isPlanning; } }
    }

    public bool IsExecuting
    {
        get { lock (_stateLock) { return _isExecuting; } }
    }

    public CleanupPlan? CurrentPlan
    {
        get { lock (_stateLock) { return _currentPlan; } }
    }

    public CleanupProgress? CurrentProgress
    {
        get { lock (_stateLock) { return _currentProgress; } }
    }

    public CleanupResult? LastResult
    {
        get { lock (_stateLock) { return _lastResult; } }
    }

    public string? LastErrorMessage
    {
        get { lock (_stateLock) { return _lastErrorMessage; } }
    }

    public async Task<CleanupPlan?> GeneratePlanAsync(
        ScanResult scanResult,
        IReadOnlyCollection<string> selectedCandidateIds,
        CleanupPolicy policy,
        CancellationToken cancellationToken = default)
    {
        if (!await _operationGate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        try
        {
            lock (_stateLock)
            {
                _isPlanning = true;
                _lastErrorMessage = null;
            }

            NotifyStateChanged();

            CleanupPlan plan = await _planner
                .CreatePlanAsync(scanResult, selectedCandidateIds, policy, cancellationToken)
                .ConfigureAwait(false);

            lock (_stateLock)
            {
                _currentPlan = plan;
            }

            return plan;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Cleanup plan generation failed: {ex.GetType().Name} - {ex.Message}");
            lock (_stateLock)
            {
                _lastErrorMessage = "Unable to generate a validated cleanup plan. Please run a fresh scan and retry.";
            }

            return null;
        }
        finally
        {
            lock (_stateLock)
            {
                _isPlanning = false;
            }

            _operationGate.Release();
            NotifyStateChanged();
        }
    }

    /// <summary>
    /// Executes an EXPLICITLY CONFIRMED <see cref="CleanupPlan"/> and measures observed
    /// free-space delta across affected volumes before and after deletion.
    /// </summary>
    public async Task<CleanupResult?> ExecuteConfirmedPlanAsync(
        CleanupPlan confirmedPlan,
        DriveScopeOptions driveScopeOptions,
        CancellationToken externalCancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(confirmedPlan);
        ArgumentNullException.ThrowIfNull(driveScopeOptions);

        if (!confirmedPlan.IsConfirmedByUser)
        {
            lock (_stateLock)
            {
                _lastErrorMessage = "Explicit user confirmation is required before cleanup can execute.";
            }

            NotifyStateChanged();
            return null;
        }

        if (!await _operationGate.WaitAsync(0, externalCancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);

        try
        {
            lock (_stateLock)
            {
                _activeCts = linkedCts;
                _isExecuting = true;
                _lastErrorMessage = null;
                _currentProgress = null;
            }

            NotifyStateChanged();

            long? freeBytesBefore = await TryMeasureAffectedFreeBytesAsync(
                confirmedPlan.SelectedDriveIds,
                driveScopeOptions).ConfigureAwait(false);

            var progressBridge = new SynchronousProgress<CleanupProgress>(p =>
            {
                lock (_stateLock)
                {
                    _currentProgress = p;
                }

                ProgressUpdated?.Invoke(this, p);
            });

            CleanupResult result = await _executor
                .ExecuteAsync(confirmedPlan, progressBridge, linkedCts.Token)
                .ConfigureAwait(false);

            long? freeBytesAfter = await TryMeasureAffectedFreeBytesAsync(
                confirmedPlan.SelectedDriveIds,
                driveScopeOptions).ConfigureAwait(false);

            if (freeBytesBefore.HasValue && freeBytesAfter.HasValue)
            {
                result = result.WithObservedFreeSpaceChange(freeBytesAfter.Value - freeBytesBefore.Value);
            }

            lock (_stateLock)
            {
                _lastResult = result;
                _currentPlan = null; // Consume executed plan so it cannot be re-executed.
            }

            return result;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Cleanup execution error: {ex.GetType().Name} - {ex.Message}");
            lock (_stateLock)
            {
                _lastErrorMessage = ex is InvalidOperationException
                    ? ex.Message
                    : "Cleanup execution encountered an unexpected error. No additional files were processed.";
            }

            return null;
        }
        finally
        {
            lock (_stateLock)
            {
                _isExecuting = false;
                _activeCts = null;
            }

            linkedCts.Dispose();
            _operationGate.Release();
            NotifyStateChanged();
        }
    }

    public void CancelActiveCleanup()
    {
        CancellationTokenSource? cts;
        lock (_stateLock)
        {
            cts = _activeCts;
        }

        try
        {
            cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Execution already finished.
        }
    }

    public void ClearCurrentPlan()
    {
        bool changed;
        lock (_stateLock)
        {
            changed = _currentPlan is not null;
            _currentPlan = null;
        }

        if (changed)
        {
            NotifyStateChanged();
        }
    }

    private async Task<long?> TryMeasureAffectedFreeBytesAsync(
        IReadOnlyList<string> affectedDriveIds,
        DriveScopeOptions scopeOptions)
    {
        if (affectedDriveIds.Count == 0)
        {
            return null;
        }

        try
        {
            var affectedSet = new HashSet<string>(
                affectedDriveIds.Select(DriveSnapshot.NormalizeRootPath),
                StringComparer.OrdinalIgnoreCase);

            IReadOnlyList<DriveSnapshot> drives = await _driveDiscoveryService
                .GetDrivesAsync(scopeOptions, CancellationToken.None)
                .ConfigureAwait(false);

            long totalFree = 0L;
            bool matchedAny = false;
            foreach (DriveSnapshot drive in drives)
            {
                if (affectedSet.Contains(drive.DriveId))
                {
                    totalFree = checked(totalFree + drive.TotalFreeSpaceBytes);
                    matchedAny = true;
                }
            }

            return matchedAny ? totalFree : null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Could not measure free-space delta: {ex.Message}");
            return null;
        }
    }

    private void NotifyStateChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
