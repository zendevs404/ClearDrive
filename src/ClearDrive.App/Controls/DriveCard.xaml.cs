using ClearDrive.Core.Enums;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public sealed partial class DriveCard : UserControl
{
    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(DriveCard), new PropertyMetadata("\uEDA2"));

    public static readonly DependencyProperty VolumeNameProperty =
        DependencyProperty.Register(nameof(VolumeName), typeof(string), typeof(DriveCard), new PropertyMetadata("Local Disk (C:)", OnIdentityChanged));

    public static readonly DependencyProperty DriveLetterProperty =
        DependencyProperty.Register(nameof(DriveLetter), typeof(string), typeof(DriveCard), new PropertyMetadata("C:", OnIdentityChanged));

    public static readonly DependencyProperty DriveTypeTextProperty =
        DependencyProperty.Register(nameof(DriveTypeText), typeof(string), typeof(DriveCard), new PropertyMetadata("Fixed Drive", OnMetadataChanged));

    public static readonly DependencyProperty FileSystemTextProperty =
        DependencyProperty.Register(nameof(FileSystemText), typeof(string), typeof(DriveCard), new PropertyMetadata("NTFS", OnMetadataChanged));

    public static readonly DependencyProperty TotalCapacityTextProperty =
        DependencyProperty.Register(nameof(TotalCapacityText), typeof(string), typeof(DriveCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty UsedCapacityTextProperty =
        DependencyProperty.Register(nameof(UsedCapacityText), typeof(string), typeof(DriveCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty FreeSpaceTextProperty =
        DependencyProperty.Register(nameof(FreeSpaceText), typeof(string), typeof(DriveCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty AvailableSpaceTextProperty =
        DependencyProperty.Register(nameof(AvailableSpaceText), typeof(string), typeof(DriveCard), new PropertyMetadata("—", OnMetadataChanged));

    public static readonly DependencyProperty UtilizationPercentageProperty =
        DependencyProperty.Register(nameof(UtilizationPercentage), typeof(double), typeof(DriveCard), new PropertyMetadata(0d));

    public static readonly DependencyProperty HealthStateProperty =
        DependencyProperty.Register(nameof(HealthState), typeof(StorageHealthState), typeof(DriveCard), new PropertyMetadata(StorageHealthState.Normal, OnMetadataChanged));

    public static readonly DependencyProperty IsReadyProperty =
        DependencyProperty.Register(nameof(IsReady), typeof(bool), typeof(DriveCard), new PropertyMetadata(false, OnMetadataChanged));

    public static readonly DependencyProperty ShowSelectionProperty =
        DependencyProperty.Register(nameof(ShowSelection), typeof(bool), typeof(DriveCard), new PropertyMetadata(true, OnMetadataChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(DriveCard), new PropertyMetadata(false, OnSelectionChanged));

    public DriveCard()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            UpdateAccessibility();
            UpdateSelectionVisualState();
        };
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string VolumeName
    {
        get => (string)GetValue(VolumeNameProperty);
        set => SetValue(VolumeNameProperty, value);
    }

    public string DriveLetter
    {
        get => (string)GetValue(DriveLetterProperty);
        set => SetValue(DriveLetterProperty, value);
    }

    public string DriveTypeText
    {
        get => (string)GetValue(DriveTypeTextProperty);
        set => SetValue(DriveTypeTextProperty, value);
    }

    public string FileSystemText
    {
        get => (string)GetValue(FileSystemTextProperty);
        set => SetValue(FileSystemTextProperty, value);
    }

    public string TotalCapacityText
    {
        get => (string)GetValue(TotalCapacityTextProperty);
        set => SetValue(TotalCapacityTextProperty, value);
    }

    public string UsedCapacityText
    {
        get => (string)GetValue(UsedCapacityTextProperty);
        set => SetValue(UsedCapacityTextProperty, value);
    }

    public string FreeSpaceText
    {
        get => (string)GetValue(FreeSpaceTextProperty);
        set => SetValue(FreeSpaceTextProperty, value);
    }

    public string AvailableSpaceText
    {
        get => (string)GetValue(AvailableSpaceTextProperty);
        set => SetValue(AvailableSpaceTextProperty, value);
    }

    public double UtilizationPercentage
    {
        get => (double)GetValue(UtilizationPercentageProperty);
        set => SetValue(UtilizationPercentageProperty, value);
    }

    public StorageHealthState HealthState
    {
        get => (StorageHealthState)GetValue(HealthStateProperty);
        set => SetValue(HealthStateProperty, value);
    }

    public bool IsReady
    {
        get => (bool)GetValue(IsReadyProperty);
        set => SetValue(IsReadyProperty, value);
    }

    public bool ShowSelection
    {
        get => (bool)GetValue(ShowSelectionProperty);
        set => SetValue(ShowSelectionProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public string MetadataSummary => $"{DriveTypeText} • {FileSystemText}";

    public string UsageBarLabel =>
        string.IsNullOrWhiteSpace(AvailableSpaceText) || AvailableSpaceText == "—"
            ? "Volume Utilization"
            : $"Volume Utilization • {AvailableSpaceText} available to user";

    public string StatusBadgeText =>
        !IsReady
            ? "Unavailable"
            : HealthState switch
            {
                StorageHealthState.Critical => "Critical Space",
                StorageHealthState.Low => "Low Space",
                _ => "Ready"
            };

    public StatusBadgeTone StatusBadgeToneValue =>
        !IsReady
            ? StatusBadgeTone.Warning
            : HealthState switch
            {
                StorageHealthState.Critical => StatusBadgeTone.Error,
                StorageHealthState.Low => StatusBadgeTone.Warning,
                _ => StatusBadgeTone.Success
            };

    public Visibility SelectionCheckBoxVisibility =>
        ShowSelection ? Visibility.Visible : Visibility.Collapsed;

    public Visibility LowSpaceBannerVisibility =>
        IsReady && HealthState != StorageHealthState.Normal
            ? Visibility.Visible
            : Visibility.Collapsed;

    public string LowSpaceBannerText =>
        HealthState == StorageHealthState.Critical
            ? "Critical free space remaining (5% or less) — informational alert only."
            : "Low free space remaining (10% or less) — informational alert only.";

    private static void OnMetadataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DriveCard card)
        {
            card.Bindings.Update();
            card.UpdateSelectionVisualState();
        }
    }

    private static void OnSelectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DriveCard card)
        {
            card.UpdateSelectionVisualState();
        }
    }

    private static void OnIdentityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is DriveCard card)
        {
            card.UpdateAccessibility();
        }
    }

    private void UpdateSelectionVisualState()
    {
        string state = ShowSelection && IsSelected ? "Selected" : "Unselected";
        VisualStateManager.GoToState(this, state, true);
    }

    private void UpdateAccessibility()
    {
        AutomationProperties.SetName(DriveSelectCheckBox, $"Select volume {VolumeName} ({DriveLetter})");
    }
}
