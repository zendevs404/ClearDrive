using ClearDrive.App.Pages;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace ClearDrive.App.Navigation;

public sealed class NavigationService : INavigationService
{
    private static readonly IReadOnlyDictionary<NavigationDestination, Type> PageMap =
        new Dictionary<NavigationDestination, Type>
        {
            [NavigationDestination.Dashboard] = typeof(DashboardPage),
            [NavigationDestination.Drives] = typeof(DrivesPage),
            [NavigationDestination.Cleanup] = typeof(CleanupPage),
            [NavigationDestination.Schedule] = typeof(SchedulePage),
            [NavigationDestination.Activity] = typeof(ActivityPage),
            [NavigationDestination.Settings] = typeof(SettingsPage)
        };

    private readonly UISettings _uiSettings = new();
    private Frame? _frame;

    public NavigationDestination CurrentDestination { get; private set; } = NavigationDestination.Dashboard;

    public event EventHandler<NavigationDestination>? Navigated;

    public void AttachFrame(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        _frame = frame;
    }

    public bool NavigateTo(NavigationDestination destination, object? parameter = null)
    {
        if (_frame is null || !PageMap.TryGetValue(destination, out Type? targetPageType))
        {
            return false;
        }

        if (_frame.CurrentSourcePageType == targetPageType && parameter is null)
        {
            return false;
        }

        // Respect Windows reduced-motion accessibility settings
        NavigationTransitionInfo transitionInfo = _uiSettings.AnimationsEnabled
            ? new EntranceNavigationTransitionInfo()
            : new SuppressNavigationTransitionInfo();

        bool navigated = _frame.Navigate(targetPageType, parameter, transitionInfo);
        if (navigated)
        {
            CurrentDestination = destination;
            Navigated?.Invoke(this, destination);
        }

        return navigated;
    }
}
