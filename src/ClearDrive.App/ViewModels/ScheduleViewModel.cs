using System.Collections.ObjectModel;
using ClearDrive.App.Services;
using ClearDrive.Core.Enums;
using ClearDrive.Core.Interfaces;
using ClearDrive.Infrastructure.Scheduling;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClearDrive.App.ViewModels;

public sealed partial class ScheduleViewModel : ObservableObject
{
    public ScheduleViewModel(
        ICleanupCategoryCatalog categoryCatalog,
        SchedulingCapabilities schedulingCapabilities,
        IDriveScopeStateService driveScopeStateService)
    {
        AvailabilityMessage = schedulingCapabilities.AvailabilityNotice;
        PlannedPhaseLabel = schedulingCapabilities.PlannedPhase;
        IsSchedulingAvailable = schedulingCapabilities.IsTaskSchedulerIntegrationAvailable;
        IsAutomaticCleanupEnabled = false;
        SelectedFrequencyIndex = (int)ScheduleFrequency.Weekly;
        PreferredExecutionTime = new TimeSpan(3, 0, 0);
        SelectedDrivesPolicy = driveScopeStateService.CurrentOptions.ToSummaryText();
        RequireConfirmationBeforeScheduledRun = true;
        NotifyOnCompletion = true;

        FrequencyOptions = new ObservableCollection<string>
        {
            "Daily",
            "Weekly",
            "Custom schedule"
        };

        ScheduledCategories = new ObservableCollection<CleanupCategoryItemViewModel>(
            categoryCatalog.GetAllCategories()
                .Select(descriptor => new CleanupCategoryItemViewModel(descriptor)));
    }

    public ObservableCollection<string> FrequencyOptions { get; }

    public ObservableCollection<CleanupCategoryItemViewModel> ScheduledCategories { get; }

    [ObservableProperty]
    public partial string AvailabilityMessage { get; set; }

    [ObservableProperty]
    public partial string PlannedPhaseLabel { get; set; }

    [ObservableProperty]
    public partial bool IsSchedulingAvailable { get; set; }

    [ObservableProperty]
    public partial bool IsAutomaticCleanupEnabled { get; set; }

    [ObservableProperty]
    public partial int SelectedFrequencyIndex { get; set; }

    [ObservableProperty]
    public partial TimeSpan PreferredExecutionTime { get; set; }

    [ObservableProperty]
    public partial string SelectedDrivesPolicy { get; set; }

    [ObservableProperty]
    public partial bool RequireConfirmationBeforeScheduledRun { get; set; }

    [ObservableProperty]
    public partial bool NotifyOnCompletion { get; set; }
}
