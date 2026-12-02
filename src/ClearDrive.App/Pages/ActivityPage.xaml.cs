using ClearDrive.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Pages;

public sealed partial class ActivityPage : Page
{
    public ActivityPage()
    {
        ViewModel = App.Services.GetRequiredService<ActivityViewModel>();
        DataContext = ViewModel;
        InitializeComponent();
    }

    public ActivityViewModel ViewModel { get; }
}
