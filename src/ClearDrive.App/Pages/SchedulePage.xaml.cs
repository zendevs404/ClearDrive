using ClearDrive.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Pages;

public sealed partial class SchedulePage : Page
{
    public SchedulePage()
    {
        ViewModel = App.Services.GetRequiredService<ScheduleViewModel>();
        DataContext = ViewModel;
        InitializeComponent();
    }

    public ScheduleViewModel ViewModel { get; }
}
