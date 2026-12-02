using System.Diagnostics;
using ClearDrive.Core.Interfaces;
using ClearDrive.Core.Models;
using ClearDrive.Core.Options;
using ClearDrive.Core.Services;

namespace ClearDrive.Infrastructure.Storage;

/// <summary>
/// Thread-safe, UI-agnostic shared drive inventory coordinator managing initial discovery,
/// concurrency-guarded manual refresh, error state, selection preservation, and aggregate storage analytics.
/// Wrapped by ClearDrive.App's DriveInventoryStore for WinUI DispatcherQueue marshaling.
/// </summary>
public sealed class DriveInventoryCoordinator
{
    private readonly IDriveDiscoveryService _discoveryService;
    private readonly StorageAnalyticsCalculator _analyticsCalculator;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private readonly object _stateLock = new();

    private IReadOnlyList<DriveSnapshot> _drives = Array.Empty<DriveSnapshot>();
    private IReadOnlyList<SkippedDriveInfo> _skippedDrives = Array.Empty<SkippedDriveInfo>();
    private StorageOverviewSnapshot _overview = StorageOverviewSnapshot.Empty();
    private HashSet<string> _selectedDriveIds = new(StringComparer.OrdinalIgnoreCase);
    private bool _hasCompletedInitialDiscovery;
    private bool _isRefreshing;
    private DateTimeOffset? _lastRefreshedUtc;
    private string? _lastErrorMessage;

    public DriveInventoryCoordinator(
        IDriveDiscoveryService discoveryService,
        StorageAnalyticsCalculator analyticsCalculator)
    {
        _discoveryService = discoveryService ?? throw new ArgumentNullException(nameof(discoveryService));
        _analyticsCalculator = analyticsCalculator ?? throw new ArgumentNullException(nameof(analyticsCalculator));
    }

    public event EventHandler? StateChanged;

    public IReadOnlyList<DriveSnapshot> Drives
    {
        get { lock (_stateLock) { return _drives; } }
    }

    public IReadOnlyList<SkippedDriveInfo> SkippedDrives
    {
        get { lock (_stateLock) { return _skippedDrives; } }
    }

    public StorageOverviewSnapshot Overview
    {
        get { lock (_stateLock) { return _overview; } }
    }

    public IReadOnlySet<string> SelectedDriveIds
    {
        get { lock (_stateLock) { return new HashSet<string>(_selectedDriveIds, StringComparer.OrdinalIgnoreCase); } }
    }

    public bool IsRefreshing
    {
        get { lock (_stateLock) { return _isRefreshing; } }
    }

    public bool HasCompletedInitialDiscovery
    {
        get { lock (_stateLock) { return _hasCompletedInitialDiscovery; } }
    }

    public DateTimeOffset? LastRefreshedUtc
    {
        get { lock (_stateLock) { return _lastRefreshedUtc; } }
    }

    public string? LastErrorMessage
    {
        get { lock (_stateLock) { return _lastErrorMessage; } }
    }

    public async Task<bool> RefreshAsync(
        DriveScopeOptions scopeOptions,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scopeOptions);

        // Prevent simultaneous duplicate drive scans.
        if (!await _refreshGate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        try
        {
            lock (_stateLock)
            {
                _isRefreshing = true;
                _lastErrorMessage = null;
            }

            NotifyStateChanged();

            DriveDiscoveryResult result = await _discoveryService
                .DiscoverAsync(scopeOptions, cancellationToken)
                .ConfigureAwait(false);

            StorageOverviewSnapshot overview = _analyticsCalculator.CalculateOverview(
                result.Drives,
                result.CompletedAtUtc);

            lock (_stateLock)
            {
                HashSet<string> previousIds = new(
                    _drives.Select(d => d.DriveId),
                    StringComparer.OrdinalIgnoreCase);

                var nextSelected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (!_hasCompletedInitialDiscovery)
                {
                    // Select all eligible discovered drives by default on first successful load.
                    foreach (DriveSnapshot drive in result.Drives)
                    {
                        nextSelected.Add(drive.DriveId);
                    }
                }
                else
                {
                    foreach (DriveSnapshot drive in result.Drives)
                    {
                        // Preserve user selection for continuing drives; select newly connected drives by default.
                        if (_selectedDriveIds.Contains(drive.DriveId) || !previousIds.Contains(drive.DriveId))
                        {
                            nextSelected.Add(drive.DriveId);
                        }
                    }
                }

                _drives = result.Drives;
                _skippedDrives = result.SkippedDrives;
                _overview = overview;
                _selectedDriveIds = nextSelected;
                _lastRefreshedUtc = result.CompletedAtUtc;
                _hasCompletedInitialDiscovery = true;
                _lastErrorMessage = null;
            }

            return true;
        }
        catch (OperationCanceledException)
        {
            Debug.WriteLine("[ClearDrive] Drive discovery refresh was cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Drive discovery failed: {ex.GetType().Name} - {ex.Message}");
            lock (_stateLock)
            {
                _lastErrorMessage = "Unable to refresh storage volumes right now. Please verify drive availability and try again.";
                _hasCompletedInitialDiscovery = true;
            }

            return false;
        }
        finally
        {
            lock (_stateLock)
            {
                _isRefreshing = false;
            }

            _refreshGate.Release();
            NotifyStateChanged();
        }
    }

    public bool IsDriveSelected(string driveId)
    {
        if (string.IsNullOrWhiteSpace(driveId))
        {
            return false;
        }

        string normalized = DriveSnapshot.NormalizeRootPath(driveId);
        lock (_stateLock)
        {
            return _selectedDriveIds.Contains(normalized);
        }
    }

    public void SetDriveSelected(string driveId, bool isSelected)
    {
        if (string.IsNullOrWhiteSpace(driveId))
        {
            return;
        }

        string normalized = DriveSnapshot.NormalizeRootPath(driveId);
        bool changed = false;

        lock (_stateLock)
        {
            bool existsInInventory = _drives.Any(d =>
                d.DriveId.Equals(normalized, StringComparison.OrdinalIgnoreCase));

            if (!existsInInventory)
            {
                return;
            }

            changed = isSelected
                ? _selectedDriveIds.Add(normalized)
                : _selectedDriveIds.Remove(normalized);
        }

        if (changed)
        {
            NotifyStateChanged();
        }
    }

    public void SelectAll()
    {
        bool changed = false;
        lock (_stateLock)
        {
            foreach (DriveSnapshot drive in _drives)
            {
                if (_selectedDriveIds.Add(drive.DriveId))
                {
                    changed = true;
                }
            }
        }

        if (changed)
        {
            NotifyStateChanged();
        }
    }

    public void DeselectAll()
    {
        bool changed;
        lock (_stateLock)
        {
            changed = _selectedDriveIds.Count > 0;
            _selectedDriveIds.Clear();
        }

        if (changed)
        {
            NotifyStateChanged();
        }
    }

    public StorageOverviewSnapshot CalculateSelectedOverview()
    {
        IReadOnlyList<DriveSnapshot> selectedDrives;
        DateTimeOffset? refreshedAt;
        lock (_stateLock)
        {
            selectedDrives = _drives
                .Where(d => _selectedDriveIds.Contains(d.DriveId))
                .ToArray();
            refreshedAt = _lastRefreshedUtc;
        }

        return _analyticsCalculator.CalculateOverview(selectedDrives, refreshedAt);
    }

    private void NotifyStateChanged()
    {
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
