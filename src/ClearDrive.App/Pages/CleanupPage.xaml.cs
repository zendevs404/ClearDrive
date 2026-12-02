using ClearDrive.App.Controls;
using ClearDrive.App.ViewModels;
using ClearDrive.Core.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Pages;

public sealed partial class CleanupPage : Page
{
    private bool _isConfirmationOpen;

    public CleanupPage()
    {
        ViewModel = App.Services.GetRequiredService<CleanupViewModel>();
        DataContext = ViewModel;
        InitializeComponent();
        Unloaded += (_, _) => ViewModel.Dispose();
    }

    public CleanupViewModel ViewModel { get; }

    private async void OnCleanNowClicked(object sender, RoutedEventArgs e)
    {
        if (_isConfirmationOpen || XamlRoot is null)
        {
            return;
        }

        CleanupPlan? plan = ViewModel.GetExecutablePlan();
        if (plan is null || !plan.CanExecute)
        {
            return;
        }

        _isConfirmationOpen = true;
        try
        {
            var dialog = new CleanupConfirmationDialog(plan, ViewModel.CategoryCatalog)
            {
                XamlRoot = XamlRoot
            };

            ContentDialogResult dialogResult = await dialog.ShowAsync();
            if (dialogResult == ContentDialogResult.Primary)
            {
                plan.MarkConfirmedByUser();
                await ViewModel.ExecuteConfirmedPlanCommand.ExecuteAsync(plan);
            }
        }
        finally
        {
            _isConfirmationOpen = false;
        }
    }
}
