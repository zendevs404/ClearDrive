using System.Diagnostics;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;

namespace ClearDrive.Infrastructure.Cleanup.Scanning;

/// <summary>
/// Thread-safe, UI-agnostic scan session state engine coordinating user-initiated scans,
/// duplicate-scan prevention, cancellation, throttled progress reporting, result preservation,
/// and independent candidate review selection.
/// </summary>
public sealed class ScanSessionCoordinator
{
    private readonly ICleanupScanner _scanner;
    private readonly SemaphoreSlim _scanGate = new(1, 1);
    private readonly object _stateLock = new();

    private CancellationTokenSource? _activeScanCts;
    private bool _isScanning;
    private ScanProgress? _currentProgress;
    private ScanResult? _lastResult;
    private string? _lastErrorMessage;
    private HashSet<string> _selectedCandidateIds = new(StringComparer.Ordinal);

    public ScanSessionCoordinator(ICleanupScanner scanner)
    {
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
    }

    public event EventHandler? SessionChanged;

    public event EventHandler<ScanProgress>? ProgressUpdated;

    public bool IsScanning
    {
        get { lock (_stateLock) { return _isScanning; } }
    }

    public ScanProgress? CurrentProgress
    {
        get { lock (_stateLock) { return _currentProgress; } }
    }

    public ScanResult? LastResult
    {
        get { lock (_stateLock) { return _lastResult; } }
    }

    public string? LastErrorMessage
    {
        get { lock (_stateLock) { return _lastErrorMessage; } }
    }

    public IReadOnlySet<string> SelectedCandidateIds
    {
        get { lock (_stateLock) { return new HashSet<string>(_selectedCandidateIds, StringComparer.Ordinal); } }
    }

    public async Task<ScanResult?> StartScanAsync(
        ScanRequest request,
        CancellationToken externalCancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        (bool isValid, string? validationError) = request.Validate();
        if (!isValid)
        {
            lock (_stateLock)
            {
                _lastErrorMessage = validationError;
            }

            NotifySessionChanged();
            return null;
        }

        // Prevent overlapping scans cleanly.
        if (!await _scanGate.WaitAsync(0, externalCancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalCancellationToken);

        try
        {
            lock (_stateLock)
            {
                _activeScanCts = linkedCts;
                _isScanning = true;
                _lastErrorMessage = null;
                _currentProgress = null;
            }

            NotifySessionChanged();

            var progressBridge = new SynchronousProgress<ScanProgress>(p =>
            {
                lock (_stateLock)
                {
                    _currentProgress = p;
                }

                ProgressUpdated?.Invoke(this, p);
            });

            ScanResult result = await _scanner
                .ScanAsync(request, progressBridge, linkedCts.Token)
                .ConfigureAwait(false);

            lock (_stateLock)
            {
                _lastResult = result;
                _lastErrorMessage = null;
                _selectedCandidateIds = new HashSet<string>(
                    result.Candidates.Select(c => c.CandidateId),
                    StringComparer.Ordinal);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("[ClearDrive] Scan session cancelled by caller.");
            lock (_stateLock)
            {
                _lastErrorMessage = "Scan was cancelled before completion.";
            }

            return _lastResult;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Scan session failed: {ex.GetType().Name} - {ex.Message}");
            lock (_stateLock)
            {
                _lastErrorMessage = "Scanning could not be completed due to an unexpected filesystem error. Previous scan results remain preserved.";
            }

            return null;
        }
        finally
        {
            lock (_stateLock)
            {
                _isScanning = false;
                _activeScanCts = null;
            }

            linkedCts.Dispose();
            _scanGate.Release();
            NotifySessionChanged();
        }
    }

    public void CancelActiveScan()
    {
        CancellationTokenSource? cts;
        lock (_stateLock)
        {
            cts = _activeScanCts;
        }

        try
        {
            cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Scan already completed cleanly.
        }
    }

    public bool IsCandidateSelected(string candidateId)
    {
        if (string.IsNullOrWhiteSpace(candidateId))
        {
            return false;
        }

        lock (_stateLock)
        {
            return _selectedCandidateIds.Contains(candidateId);
        }
    }

    public void SetCandidateSelected(string candidateId, bool isSelected)
    {
        if (string.IsNullOrWhiteSpace(candidateId))
        {
            return;
        }

        bool changed;
        lock (_stateLock)
        {
            changed = isSelected
                ? _selectedCandidateIds.Add(candidateId)
                : _selectedCandidateIds.Remove(candidateId);
        }

        if (changed)
        {
            NotifySessionChanged();
        }
    }

    public void SelectCandidates(IEnumerable<string> candidateIds)
    {
        ArgumentNullException.ThrowIfNull(candidateIds);
        bool changed = false;

        lock (_stateLock)
        {
            foreach (string id in candidateIds)
            {
                if (!string.IsNullOrWhiteSpace(id) && _selectedCandidateIds.Add(id))
                {
                    changed = true;
                }
            }
        }

        if (changed)
        {
            NotifySessionChanged();
        }
    }

    public void DeselectAllCandidates()
    {
        bool changed;
        lock (_stateLock)
        {
            changed = _selectedCandidateIds.Count > 0;
            _selectedCandidateIds.Clear();
        }

        if (changed)
        {
            NotifySessionChanged();
        }
    }

    public void SelectByCategory(CleanupCategory category, bool isSelected)
    {
        bool changed = false;
        lock (_stateLock)
        {
            if (_lastResult is null)
            {
                return;
            }

            foreach (CleanupCandidate candidate in _lastResult.Candidates.Where(c => c.Category == category))
            {
                bool mutated = isSelected
                    ? _selectedCandidateIds.Add(candidate.CandidateId)
                    : _selectedCandidateIds.Remove(candidate.CandidateId);

                if (mutated)
                {
                    changed = true;
                }
            }
        }

        if (changed)
        {
            NotifySessionChanged();
        }
    }

    public (int SelectedCount, long SelectedBytes) CalculateSelectionSummary()
    {
        lock (_stateLock)
        {
            if (_lastResult is null || _selectedCandidateIds.Count == 0)
            {
                return (0, 0L);
            }

            int count = 0;
            long bytes = 0L;
            foreach (CleanupCandidate candidate in _lastResult.Candidates)
            {
                if (_selectedCandidateIds.Contains(candidate.CandidateId))
                {
                    count++;
                    bytes = checked(bytes + candidate.SizeBytes);
                }
            }

            return (count, bytes);
        }
    }

    private void NotifySessionChanged()
    {
        SessionChanged?.Invoke(this, EventArgs.Empty);
    }

    private sealed class SynchronousProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
