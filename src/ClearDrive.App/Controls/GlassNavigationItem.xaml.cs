using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace ClearDrive.App.Controls;

public sealed partial class GlassNavigationItem : UserControl
{
    private bool _isPointerOver;

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(GlassNavigationItem),
            new PropertyMetadata(string.Empty, OnLabelChanged));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(
            nameof(IconGlyph),
            typeof(string),
            typeof(GlassNavigationItem),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(GlassNavigationItem),
            new PropertyMetadata(string.Empty, OnBadgeTextChanged));

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(GlassNavigationItem),
            new PropertyMetadata(false, OnIsSelectedChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(GlassNavigationItem),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(GlassNavigationItem),
            new PropertyMetadata(null));

    public GlassNavigationItem()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            UpdateVisualState();
            UpdateAccessibility();
        };
    }

    public event RoutedEventHandler? Selected;

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public string BadgeText
    {
        get => (string)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Visibility HasBadgeText =>
        string.IsNullOrWhiteSpace(BadgeText) ? Visibility.Collapsed : Visibility.Visible;

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassNavigationItem item)
        {
            item.UpdateVisualState();
        }
    }

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassNavigationItem item)
        {
            item.UpdateAccessibility();
        }
    }

    private static void OnBadgeTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassNavigationItem item)
        {
            item.Bindings.Update();
        }
    }

    private void UpdateVisualState()
    {
        string state = IsSelected
            ? "Active"
            : _isPointerOver ? "Hovered" : "Inactive";

        VisualStateManager.GoToState(this, state, true);
    }

    private void UpdateAccessibility()
    {
        if (!string.IsNullOrWhiteSpace(Label))
        {
            AutomationProperties.SetName(NavButton, $"Navigate to {Label}");
        }
    }

    private void OnNavButtonClick(object sender, RoutedEventArgs e)
    {
        Selected?.Invoke(this, e);
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _isPointerOver = true;
        UpdateVisualState();
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _isPointerOver = false;
        UpdateVisualState();
    }
}
