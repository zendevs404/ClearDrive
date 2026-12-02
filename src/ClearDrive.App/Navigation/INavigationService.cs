using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Navigation;

/// <summary>
/// Manages frame-based page navigation across ClearDrive's six top-level destinations
/// while keeping sidebar active selection synchronized.
/// </summary>
public interface INavigationService
{
    NavigationDestination CurrentDestination { get; }

    event EventHandler<NavigationDestination>? Navigated;

    void AttachFrame(Frame frame);

    bool NavigateTo(NavigationDestination destination, object? parameter = null);
}
