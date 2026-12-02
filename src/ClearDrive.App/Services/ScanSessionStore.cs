using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using ClearDrive.Infrastructure.Cleanup.Scanning;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Singleton WinUI 3 store wrapping <see cref="ScanSessionCoordinator"/> and marshaling
/// progress and session updates onto the UI thread via <see cref="DispatcherQueue"/>.
/// Never initiates scanning automatically on startup.
/// </summary>
public sealed class ScanSessionStore : IScanSessionStore
{
    private readonly ScanSessionCoordinator _coordinator;
    private DispatcherQueue? _dispatcherQueue;

    public ScanSessionStore(ScanSessionCoordinator coordinator)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _coordinator.SessionChanged += OnCoordinatorSessionChanged;
        _coordinator.ProgressUpdated += OnCoordinatorProgressUpdated;
    }

    public bool IsScanning => _coordinator.IsScanning;

    public ScanProgress? CurrentProgress => _coordinator.CurrentProgress;

    public ScanResult? LastResult => _coordinator.LastResult;

    public string? LastErrorMessage => _coordinator.LastErrorMessage;

    public IReadOnlySet<string> SelectedCandidateIds => _coordinator.SelectedCandidateIds;

    public event EventHandler? SessionChanged;

    public event EventHandler<ScanProgress>? ProgressUpdated;

    public void AttachDispatcher(DispatcherQueue dispatcherQueue)
    {
        _dispatcherQueue = dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
    }

    public Task<ScanResult?> StartScanAsync(ScanRequest request, CancellationToken cancellationToken = default) =>
        _coordinator.StartScanAsync(request, cancellationToken);

    public void CancelActiveScan() => _coordinator.CancelActiveScan();

    public bool IsCandidateSelected(string candidateId) => _coordinator.IsCandidateSelected(candidateId);

    public void SetCandidateSelected(string candidateId, bool isSelected) =>
        _coordinator.SetCandidateSelected(candidateId, isSelected);

    public void SelectCandidates(IEnumerable<string> candidateIds) =>
        _coordinator.SelectCandidates(candidateIds);

    public void DeselectAllCandidates() => _coordinator.DeselectAllCandidates();

    public void SelectByCategory(CleanupCategory category, bool isSelected) =>
        _coordinator.SelectByCategory(category, isSelected);

    public (int SelectedCount, long SelectedBytes) CalculateSelectionSummary() =>
        _coordinator.CalculateSelectionSummary();

    private void OnCoordinatorSessionChanged(object? sender, EventArgs e)
    {
        DispatchToUi(() => SessionChanged?.Invoke(this, EventArgs.Empty));
    }

    private void OnCoordinatorProgressUpdated(object? sender, ScanProgress progress)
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
