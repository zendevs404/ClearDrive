using ClearDrive.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Pages;

public sealed partial class DrivesPage : Page
{
    public DrivesPage()
    {
        ViewModel = App.Services.GetRequiredService<DrivesViewModel>();
        DataContext = ViewModel;
        InitializeComponent();
        Unloaded += (_, _) => ViewModel.Dispose();
    }

    public DrivesViewModel ViewModel { get; }
}
