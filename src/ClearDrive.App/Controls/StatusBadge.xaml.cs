using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public enum StatusBadgeTone
{
    Neutral,
    Accent,
    Success,
    Warning,
    Error
}

public sealed partial class StatusBadge : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(StatusBadge),
            new PropertyMetadata(string.Empty, OnTextChanged));

    public static readonly DependencyProperty ToneProperty =
        DependencyProperty.Register(
            nameof(Tone),
            typeof(StatusBadgeTone),
            typeof(StatusBadge),
            new PropertyMetadata(StatusBadgeTone.Neutral, OnToneChanged));

    public static readonly DependencyProperty ShowIndicatorDotProperty =
        DependencyProperty.Register(
            nameof(ShowIndicatorDot),
            typeof(bool),
            typeof(StatusBadge),
            new PropertyMetadata(true));

    public StatusBadge()
    {
        InitializeComponent();
        Loaded += (_, _) => ApplyToneVisualState();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public StatusBadgeTone Tone
    {
        get => (StatusBadgeTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public bool ShowIndicatorDot
    {
        get => (bool)GetValue(ShowIndicatorDotProperty);
        set => SetValue(ShowIndicatorDotProperty, value);
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusBadge badge && e.NewValue is string text)
        {
            AutomationProperties.SetName(badge, text);
        }
    }

    private static void OnToneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusBadge badge)
        {
            badge.ApplyToneVisualState();
        }
    }

    private void ApplyToneVisualState()
    {
        VisualStateManager.GoToState(this, Tone.ToString(), false);
    }
}
