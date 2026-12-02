using ClearDrive.Core.Options;

namespace ClearDrive.App.Services;

/// <summary>
/// Holds in-memory Phase 1 volume scope preferences shared across Dashboard, Drives, and Settings.
/// Persistence and live Windows volume enumeration will be wired in Phase 2.
/// </summary>
public interface IDriveScopeStateService
{
    DriveScopeOptions CurrentOptions { get; }

    event EventHandler<DriveScopeOptions>? ScopeChanged;

    void UpdateOptions(DriveScopeOptions updated);
}

public sealed class DriveScopeStateService : IDriveScopeStateService
{
    public DriveScopeOptions CurrentOptions { get; private set; } = DriveScopeOptions.Default;

    public event EventHandler<DriveScopeOptions>? ScopeChanged;

    public void UpdateOptions(DriveScopeOptions updated)
    {
        ArgumentNullException.ThrowIfNull(updated);
        if (CurrentOptions == updated)
        {
            return;
        }

        CurrentOptions = updated;
        ScopeChanged?.Invoke(this, CurrentOptions);
    }
}
