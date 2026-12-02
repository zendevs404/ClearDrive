using ClearDrive.Core.Enums;
using ClearDrive.Core.Models;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Shared application-level scan session store used by Cleanup and Dashboard pages.
/// Coordinates user-initiated scans, cancellation, throttled UI-thread progress updates,
/// preserved scan results, and independent candidate selection.
/// </summary>
public interface IScanSessionStore
{
    bool IsScanning { get; }

    ScanProgress? CurrentProgress { get; }

    ScanResult? LastResult { get; }

    string? LastErrorMessage { get; }

    IReadOnlySet<string> SelectedCandidateIds { get; }

    event EventHandler? SessionChanged;

    event EventHandler<ScanProgress>? ProgressUpdated;

    void AttachDispatcher(DispatcherQueue dispatcherQueue);

    Task<ScanResult?> StartScanAsync(ScanRequest request, CancellationToken cancellationToken = default);

    void CancelActiveScan();

    bool IsCandidateSelected(string candidateId);

    void SetCandidateSelected(string candidateId, bool isSelected);

    void SelectCandidates(IEnumerable<string> candidateIds);

    void DeselectAllCandidates();

    void SelectByCategory(CleanupCategory category, bool isSelected);

    (int SelectedCount, long SelectedBytes) CalculateSelectionSummary();
}
