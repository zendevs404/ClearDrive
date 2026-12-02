using ClearDrive.Core.Models;
using Microsoft.UI.Dispatching;

namespace ClearDrive.App.Services;

/// <summary>
/// Shared application-level drive inventory store used by Dashboard, Drives, and Cleanup pages.
/// Coordinates startup discovery, manual refresh, selection preservation, and UI-thread event dispatch.
/// </summary>
public interface IDriveInventoryStore
{
    IReadOnlyList<DriveSnapshot> Drives { get; }

    IReadOnlyList<SkippedDriveInfo> SkippedDrives { get; }

    StorageOverviewSnapshot Overview { get; }

    IReadOnlySet<string> SelectedDriveIds { get; }

    bool IsRefreshing { get; }

    bool HasCompletedInitialDiscovery { get; }

    DateTimeOffset? LastRefreshedUtc { get; }

    string? LastErrorMessage { get; }

    event EventHandler? InventoryChanged;

    void AttachDispatcher(DispatcherQueue dispatcherQueue);

    Task EnsureInitializedAsync(CancellationToken cancellationToken = default);

    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);

    bool IsDriveSelected(string driveId);

    void SetDriveSelected(string driveId, bool isSelected);

    void SelectAll();

    void DeselectAll();

    StorageOverviewSnapshot CalculateSelectedOverview();
}
