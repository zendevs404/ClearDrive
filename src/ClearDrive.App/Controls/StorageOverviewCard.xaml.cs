using System.Globalization;
using ClearDrive.Core.Enums;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public sealed partial class StorageOverviewCard : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("Storage Overview"));

    public static readonly DependencyProperty ScopeDescriptionProperty =
        DependencyProperty.Register(nameof(ScopeDescription), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("Combined storage across detected volumes"));

    public static readonly DependencyProperty StatusLabelProperty =
        DependencyProperty.Register(nameof(StatusLabel), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("Discovering..."));

    public static readonly DependencyProperty StatusToneProperty =
        DependencyProperty.Register(nameof(StatusTone), typeof(StatusBadgeTone), typeof(StorageOverviewCard), new PropertyMetadata(StatusBadgeTone.Neutral));

    public static readonly DependencyProperty TotalStorageTextProperty =
        DependencyProperty.Register(nameof(TotalStorageText), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty UsedStorageTextProperty =
        DependencyProperty.Register(nameof(UsedStorageText), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty FreeStorageTextProperty =
        DependencyProperty.Register(nameof(FreeStorageText), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty AvailableStorageTextProperty =
        DependencyProperty.Register(nameof(AvailableStorageText), typeof(string), typeof(StorageOverviewCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty UtilizationPercentageProperty =
        DependencyProperty.Register(nameof(UtilizationPercentage), typeof(double), typeof(StorageOverviewCard), new PropertyMetadata(0d, OnDataChanged));

    public static readonly DependencyProperty HasScanDataProperty =
        DependencyProperty.Register(nameof(HasScanData), typeof(bool), typeof(StorageOverviewCard), new PropertyMetadata(false, OnDataChanged));

    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(StorageOverviewCard), new PropertyMetadata(false, OnDataChanged));

    public static readonly DependencyProperty HealthStateProperty =
        DependencyProperty.Register(nameof(HealthState), typeof(StorageHealthState), typeof(StorageOverviewCard), new PropertyMetadata(StorageHealthState.Normal, OnHealthStateChanged));

    public static readonly DependencyProperty EmptyStateMessageProperty =
        DependencyProperty.Register(
            nameof(EmptyStateMessage),
            typeof(string),
            typeof(StorageOverviewCard),
            new PropertyMetadata("No eligible storage volumes found."));

    public StorageOverviewCard()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyHealthVisualState();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string ScopeDescription
    {
        get => (string)GetValue(ScopeDescriptionProperty);
        set => SetValue(ScopeDescriptionProperty, value);
    }

    public string StatusLabel
    {
        get => (string)GetValue(StatusLabelProperty);
        set => SetValue(StatusLabelProperty, value);
    }

    public StatusBadgeTone StatusTone
    {
        get => (StatusBadgeTone)GetValue(StatusToneProperty);
        set => SetValue(StatusToneProperty, value);
    }

    public string TotalStorageText
    {
        get => (string)GetValue(TotalStorageTextProperty);
        set => SetValue(TotalStorageTextProperty, value);
    }

    public string UsedStorageText
    {
        get => (string)GetValue(UsedStorageTextProperty);
        set => SetValue(UsedStorageTextProperty, value);
    }

    public string FreeStorageText
    {
        get => (string)GetValue(FreeStorageTextProperty);
        set => SetValue(FreeStorageTextProperty, value);
    }

    public string AvailableStorageText
    {
        get => (string)GetValue(AvailableStorageTextProperty);
        set => SetValue(AvailableStorageTextProperty, value);
    }

    public double UtilizationPercentage
    {
        get => (double)GetValue(UtilizationPercentageProperty);
        set => SetValue(UtilizationPercentageProperty, value);
    }

    public bool HasScanData
    {
        get => (bool)GetValue(HasScanDataProperty);
        set => SetValue(HasScanDataProperty, value);
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public StorageHealthState HealthState
    {
        get => (StorageHealthState)GetValue(HealthStateProperty);
        set => SetValue(HealthStateProperty, value);
    }

    public string EmptyStateMessage
    {
        get => (string)GetValue(EmptyStateMessageProperty);
        set => SetValue(EmptyStateMessageProperty, value);
    }

    public double EffectiveRingValue => HasScanData ? Math.Clamp(UtilizationPercentage, 0d, 100d) : 0d;

    public string UtilizationDisplayText =>
        IsLoading && !HasScanData
            ? "…"
            : HasScanData
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}%", Math.Clamp(UtilizationPercentage, 0d, 100d))
                : "—";

    public string RingCaptionText => IsLoading ? "SCANNING" : "USED";

    public Visibility LoadingVisibility => IsLoading ? Visibility.Visible : Visibility.Collapsed;

    public Visibility EmptyStateVisibility =>
        !HasScanData && !IsLoading && !string.IsNullOrWhiteSpace(EmptyStateMessage)
            ? Visibility.Visible
            : Visibility.Collapsed;

    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StorageOverviewCard card)
        {
            card.Bindings.Update();
        }
    }

    private static void OnHealthStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StorageOverviewCard card)
        {
            card.ApplyHealthVisualState();
        }
    }

    private void ApplyHealthVisualState()
    {
        VisualStateManager.GoToState(this, HealthState.ToString(), true);
    }
}
