using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace ClearDrive.App.Controls;

public enum GlassButtonVariant
{
    Primary,
    Secondary,
    Subtle
}

public sealed partial class GlassButton : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(GlassButton),
            new PropertyMetadata(string.Empty, OnLabelChanged));

    public static readonly DependencyProperty IconGlyphProperty =
        DependencyProperty.Register(
            nameof(IconGlyph),
            typeof(string),
            typeof(GlassButton),
            new PropertyMetadata(string.Empty, OnIconGlyphChanged));

    public static readonly DependencyProperty VariantProperty =
        DependencyProperty.Register(
            nameof(Variant),
            typeof(GlassButtonVariant),
            typeof(GlassButton),
            new PropertyMetadata(GlassButtonVariant.Primary, OnVariantChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(GlassButton),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(GlassButton),
            new PropertyMetadata(null));

    public static readonly DependencyProperty IsActionEnabledProperty =
        DependencyProperty.Register(
            nameof(IsActionEnabled),
            typeof(bool),
            typeof(GlassButton),
            new PropertyMetadata(true));

    public static readonly DependencyProperty AccessibleNameProperty =
        DependencyProperty.Register(
            nameof(AccessibleName),
            typeof(string),
            typeof(GlassButton),
            new PropertyMetadata(string.Empty, OnLabelChanged));

    public GlassButton()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            ApplyVariantState();
            UpdateAccessibility();
        };
    }

    public event RoutedEventHandler? Click;

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string IconGlyph
    {
        get => (string)GetValue(IconGlyphProperty);
        set => SetValue(IconGlyphProperty, value);
    }

    public Visibility HasIconGlyph =>
        string.IsNullOrWhiteSpace(IconGlyph) ? Visibility.Collapsed : Visibility.Visible;

    public GlassButtonVariant Variant
    {
        get => (GlassButtonVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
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

    public bool IsActionEnabled
    {
        get => (bool)GetValue(IsActionEnabledProperty);
        set => SetValue(IsActionEnabledProperty, value);
    }

    public string AccessibleName
    {
        get => (string)GetValue(AccessibleNameProperty);
        set => SetValue(AccessibleNameProperty, value);
    }

    private static void OnVariantChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassButton button)
        {
            button.ApplyVariantState();
        }
    }

    private static void OnIconGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassButton button)
        {
            button.Bindings.Update();
        }
    }

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassButton button)
        {
            button.UpdateAccessibility();
        }
    }

    private void ApplyVariantState()
    {
        VisualStateManager.GoToState(this, Variant.ToString(), false);
    }

    private void UpdateAccessibility()
    {
        string effectiveName = string.IsNullOrWhiteSpace(AccessibleName) ? Text : AccessibleName;
        if (!string.IsNullOrWhiteSpace(effectiveName))
        {
            AutomationProperties.SetName(ActionButton, effectiveName);
        }
    }

    private void OnButtonClicked(object sender, RoutedEventArgs e)
    {
        Click?.Invoke(this, e);
    }
}
