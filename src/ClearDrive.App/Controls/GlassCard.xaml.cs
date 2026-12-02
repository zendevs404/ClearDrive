using System.Numerics;
using ClearDrive.App.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.UI.ViewManagement;

namespace ClearDrive.App.Controls;

/// <summary>
/// Reusable macOS-inspired Liquid Glass surface container with translucent Acrylic fill,
/// specular top reflection, crisp rim highlight, and subtle reduced-motion-aware hover elevation.
/// </summary>
[ContentProperty(Name = nameof(CardContent))]
public sealed partial class GlassCard : UserControl
{
    private static readonly UISettings SystemUiSettings = new();
    private IThemeService? _themeService;

    public static readonly DependencyProperty CardContentProperty =
        DependencyProperty.Register(
            nameof(CardContent),
            typeof(object),
            typeof(GlassCard),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CardPaddingProperty =
        DependencyProperty.Register(
            nameof(CardPadding),
            typeof(Thickness),
            typeof(GlassCard),
            new PropertyMetadata(new Thickness(20)));

    public static readonly DependencyProperty CardCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CardCornerRadius),
            typeof(CornerRadius),
            typeof(GlassCard),
            new PropertyMetadata(new CornerRadius(18)));

    public static readonly DependencyProperty IsElevatedProperty =
        DependencyProperty.Register(
            nameof(IsElevated),
            typeof(bool),
            typeof(GlassCard),
            new PropertyMetadata(false, OnSurfaceAppearanceChanged));

    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(
            nameof(IsInteractive),
            typeof(bool),
            typeof(GlassCard),
            new PropertyMetadata(false));

    public static readonly DependencyProperty UseOpaqueFallbackProperty =
        DependencyProperty.Register(
            nameof(UseOpaqueFallback),
            typeof(bool),
            typeof(GlassCard),
            new PropertyMetadata(false, OnSurfaceAppearanceChanged));

    public GlassCard()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public object? CardContent
    {
        get => GetValue(CardContentProperty);
        set => SetValue(CardContentProperty, value);
    }

    public Thickness CardPadding
    {
        get => (Thickness)GetValue(CardPaddingProperty);
        set => SetValue(CardPaddingProperty, value);
    }

    public CornerRadius CardCornerRadius
    {
        get => (CornerRadius)GetValue(CardCornerRadiusProperty);
        set => SetValue(CardCornerRadiusProperty, value);
    }

    public bool IsElevated
    {
        get => (bool)GetValue(IsElevatedProperty);
        set => SetValue(IsElevatedProperty, value);
    }

    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    public bool UseOpaqueFallback
    {
        get => (bool)GetValue(UseOpaqueFallbackProperty);
        set => SetValue(UseOpaqueFallbackProperty, value);
    }

    private static void OnSurfaceAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is GlassCard card)
        {
            card.UpdateSurfaceState();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _themeService ??= App.Services?.GetService<IThemeService>();
        if (_themeService is not null)
        {
            _themeService.AppearanceChanged -= OnThemeAppearanceChanged;
            _themeService.AppearanceChanged += OnThemeAppearanceChanged;
        }

        UpdateSurfaceState();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_themeService is not null)
        {
            _themeService.AppearanceChanged -= OnThemeAppearanceChanged;
        }
    }

    private void OnThemeAppearanceChanged(object? sender, EventArgs e)
    {
        UpdateSurfaceState();
    }

    private void UpdateSurfaceState()
    {
        bool forceOpaque = UseOpaqueFallback
            || (_themeService is not null && !_themeService.IsTransparencyEnabled)
            || !SystemUiSettings.AdvancedEffectsEnabled;

        string state = forceOpaque
            ? "OpaqueFallback"
            : IsElevated ? "Elevated" : "Standard";

        VisualStateManager.GoToState(this, state, false);
    }

    private void OnPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!IsInteractive)
        {
            return;
        }

        VisualStateManager.GoToState(this, "Hovered", true);
        if (SystemUiSettings.AnimationsEnabled)
        {
            CardRoot.Translation = new Vector3(0f, -2f, 0f);
        }
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        VisualStateManager.GoToState(this, "Rest", true);
        CardRoot.Translation = Vector3.Zero;
    }
}
