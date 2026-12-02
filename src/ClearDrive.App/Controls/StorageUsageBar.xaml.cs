using System.Globalization;
using ClearDrive.Core.Enums;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI.ViewManagement;

namespace ClearDrive.App.Controls;

public sealed partial class StorageUsageBar : UserControl
{
    private static readonly UISettings SystemUiSettings = new();
    private Storyboard? _widthStoryboard;

    public static readonly DependencyProperty PercentageProperty =
        DependencyProperty.Register(
            nameof(Percentage),
            typeof(double),
            typeof(StorageUsageBar),
            new PropertyMetadata(0d, OnBarPropertyChanged));

    public static readonly DependencyProperty HasDataProperty =
        DependencyProperty.Register(
            nameof(HasData),
            typeof(bool),
            typeof(StorageUsageBar),
            new PropertyMetadata(false, OnBarPropertyChanged));

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(StorageUsageBar),
            new PropertyMetadata(string.Empty, OnBarPropertyChanged));

    public static readonly DependencyProperty BarHeightProperty =
        DependencyProperty.Register(
            nameof(BarHeight),
            typeof(double),
            typeof(StorageUsageBar),
            new PropertyMetadata(8d));

    public static readonly DependencyProperty ShowHeaderProperty =
        DependencyProperty.Register(
            nameof(ShowHeader),
            typeof(bool),
            typeof(StorageUsageBar),
            new PropertyMetadata(false, OnBarPropertyChanged));

    public static readonly DependencyProperty HealthStateProperty =
        DependencyProperty.Register(
            nameof(HealthState),
            typeof(StorageHealthState),
            typeof(StorageUsageBar),
            new PropertyMetadata(StorageHealthState.Normal, OnHealthStateChanged));

    public StorageUsageBar()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ApplyHealthVisualState();
            UpdateFillWidth(animate: false);
        };
    }

    public double Percentage
    {
        get => (double)GetValue(PercentageProperty);
        set => SetValue(PercentageProperty, value);
    }

    public bool HasData
    {
        get => (bool)GetValue(HasDataProperty);
        set => SetValue(HasDataProperty, value);
    }

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public double BarHeight
    {
        get => (double)GetValue(BarHeightProperty);
        set => SetValue(BarHeightProperty, value);
    }

    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    public StorageHealthState HealthState
    {
        get => (StorageHealthState)GetValue(HealthStateProperty);
        set => SetValue(HealthStateProperty, value);
    }

    public Visibility HeaderVisibility => ShowHeader ? Visibility.Visible : Visibility.Collapsed;

    public string FormattedPercentage =>
        HasData
            ? string.Format(CultureInfo.InvariantCulture, "{0:0.#}% Used", Math.Clamp(Percentage, 0d, 100d))
            : "—";

    private static void OnBarPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StorageUsageBar bar)
        {
            bar.Bindings.Update();
            bar.UpdateAccessibility();
            bar.UpdateFillWidth(animate: true);
        }
    }

    private static void OnHealthStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StorageUsageBar bar)
        {
            bar.ApplyHealthVisualState();
            bar.UpdateAccessibility();
        }
    }

    private void ApplyHealthVisualState()
    {
        VisualStateManager.GoToState(this, HealthState.ToString(), true);
    }

    private void UpdateAccessibility()
    {
        string summary = HasData
            ? $"{Label}: {FormattedPercentage} ({HealthState})"
            : $"{Label}: no storage data";
        AutomationProperties.SetName(this, summary);
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateFillWidth(animate: false);
    }

    private void UpdateFillWidth(bool animate)
    {
        double availableWidth = Math.Max(0d, TrackBorder.ActualWidth - 2d);
        double targetWidth = (!HasData || availableWidth <= 0d)
            ? 0d
            : availableWidth * (Math.Clamp(Percentage, 0d, 100d) / 100d);

        _widthStoryboard?.Stop();

        if (!animate || !SystemUiSettings.AnimationsEnabled || !IsLoaded)
        {
            FillBorder.Width = targetWidth;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = targetWidth,
            Duration = new Duration(TimeSpan.FromMilliseconds(260)),
            EnableDependentAnimation = true,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        Storyboard.SetTarget(animation, FillBorder);
        Storyboard.SetTargetProperty(animation, "Width");

        _widthStoryboard = new Storyboard();
        _widthStoryboard.Children.Add(animation);
        _widthStoryboard.Begin();
    }
}
