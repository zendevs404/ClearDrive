using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using ClearDrive.Infrastructure.Storage;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Singleton WinUI 3 store wrapping <see cref="DriveInventoryCoordinator"/> and marshaling
/// all change notifications safely onto the UI thread via <see cref="DispatcherQueue"/>.
/// </summary>
public sealed class DriveInventoryStore : IDriveInventoryStore
{
    private readonly DriveInventoryCoordinator _coordinator;
    private readonly IDriveScopeStateService _scopeStateService;
    private DispatcherQueue? _dispatcherQueue;
    private int _initialStartFlag;

    public DriveInventoryStore(
        DriveInventoryCoordinator coordinator,
        IDriveScopeStateService scopeStateService)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _scopeStateService = scopeStateService ?? throw new ArgumentNullException(nameof(scopeStateService));

        _coordinator.StateChanged += OnCoordinatorStateChanged;
        _scopeStateService.ScopeChanged += OnScopeOptionsChanged;
    }

    public IReadOnlyList<DriveSnapshot> Drives => _coordinator.Drives;

    public IReadOnlyList<SkippedDriveInfo> SkippedDrives => _coordinator.SkippedDrives;

    public StorageOverviewSnapshot Overview => _coordinator.Overview;

    public IReadOnlySet<string> SelectedDriveIds => _coordinator.SelectedDriveIds;

    public bool IsRefreshing => _coordinator.IsRefreshing;

    public bool HasCompletedInitialDiscovery => _coordinator.HasCompletedInitialDiscovery;

    public DateTimeOffset? LastRefreshedUtc => _coordinator.LastRefreshedUtc;

    public string? LastErrorMessage => _coordinator.LastErrorMessage;

    public event EventHandler? InventoryChanged;

    public void AttachDispatcher(DispatcherQueue dispatcherQueue)
    {
        _dispatcherQueue = dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
    }

    public Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.CompareExchange(ref _initialStartFlag, 1, 0) != 0)
        {
            return Task.CompletedTask;
        }

        return RefreshAsync(cancellationToken);
    }

    public Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        DriveScopeOptions activeScope = _scopeStateService.CurrentOptions;
        return _coordinator.RefreshAsync(activeScope, cancellationToken);
    }

    public bool IsDriveSelected(string driveId) => _coordinator.IsDriveSelected(driveId);

    public void SetDriveSelected(string driveId, bool isSelected) =>
        _coordinator.SetDriveSelected(driveId, isSelected);

    public void SelectAll() => _coordinator.SelectAll();

    public void DeselectAll() => _coordinator.DeselectAll();

    public StorageOverviewSnapshot CalculateSelectedOverview() =>
        _coordinator.CalculateSelectedOverview();

    private void OnScopeOptionsChanged(object? sender, DriveScopeOptions updatedOptions)
    {
        if (_coordinator.HasCompletedInitialDiscovery)
        {
            _ = _coordinator.RefreshAsync(updatedOptions);
        }
    }

    private void OnCoordinatorStateChanged(object? sender, EventArgs e)
    {
        DispatcherQueue? queue = _dispatcherQueue;
        if (queue is not null && !queue.HasThreadAccess)
        {
            queue.TryEnqueue(() => InventoryChanged?.Invoke(this, EventArgs.Empty));
        }
        else
        {
            InventoryChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
