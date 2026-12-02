using System.Diagnostics;
using ClearDrive.Core.Enums;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace ClearDrive.App.Services;

/// <summary>
/// Applies Liquid Glass backdrop materials, Light/Dark theme switching, and graceful opaque
/// fallbacks when Windows transparency effects are disabled or unsupported.
/// </summary>
public sealed class ThemeService : IThemeService
{
    private readonly UISettings _uiSettings = new();
    private Window? _window;
    private FrameworkElement? _rootElement;

    public AppThemePreference ThemePreference { get; private set; } = AppThemePreference.System;

    public bool IsTransparencyEnabled { get; private set; } = true;

    public bool IsSystemTransparencySupported
    {
        get
        {
            try
            {
                return MicaController.IsSupported() || DesktopAcrylicController.IsSupported();
            }
            catch
            {
                return false;
            }
        }
    }

    public bool AreSystemAnimationsEnabled => _uiSettings.AnimationsEnabled;

    public ElementTheme EffectiveElementTheme =>
        _rootElement?.ActualTheme ?? ElementTheme.Default;

    public event EventHandler? AppearanceChanged;

    public void AttachWindow(Window window, FrameworkElement rootElement)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(rootElement);

        _window = window;
        _rootElement = rootElement;
        _rootElement.ActualThemeChanged += OnRootActualThemeChanged;

        ApplyTheme();
        ApplyBackdrop();
    }

    public void SetThemePreference(AppThemePreference preference)
    {
        if (ThemePreference == preference)
        {
            return;
        }

        ThemePreference = preference;
        ApplyTheme();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetTransparencyEnabled(bool enabled)
    {
        if (IsTransparencyEnabled == enabled)
        {
            return;
        }

        IsTransparencyEnabled = enabled;
        ApplyBackdrop();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnRootActualThemeChanged(FrameworkElement sender, object args)
    {
        UpdateTitleBarCaptionColors();
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTheme()
    {
        if (_rootElement is null)
        {
            return;
        }

        _rootElement.RequestedTheme = ThemePreference switch
        {
            AppThemePreference.Light => ElementTheme.Light,
            AppThemePreference.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default
        };

        UpdateTitleBarCaptionColors();
    }

    private void ApplyBackdrop()
    {
        if (_window is null)
        {
            return;
        }

        try
        {
            bool useSystemGlass = IsTransparencyEnabled && _uiSettings.AdvancedEffectsEnabled;

            if (!useSystemGlass)
            {
                _window.SystemBackdrop = null;
                return;
            }

            if (MicaController.IsSupported())
            {
                _window.SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt };
            }
            else if (DesktopAcrylicController.IsSupported())
            {
                _window.SystemBackdrop = new DesktopAcrylicBackdrop();
            }
            else
            {
                _window.SystemBackdrop = null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] Falling back to opaque canvas because SystemBackdrop failed: {ex.Message}");
            _window.SystemBackdrop = null;
        }
    }

    private void UpdateTitleBarCaptionColors()
    {
        if (_window is null)
        {
            return;
        }

        try
        {
            if (!AppWindowTitleBar.IsCustomizationSupported() || _window.AppWindow is null)
            {
                return;
            }

            AppWindowTitleBar titleBar = _window.AppWindow.TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

            bool isDark = EffectiveElementTheme == ElementTheme.Dark;
            if (isDark)
            {
                titleBar.ButtonForegroundColor = Color.FromArgb(0xFF, 0xF3, 0xF4, 0xF8);
                titleBar.ButtonHoverForegroundColor = Colors.White;
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF);
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF);
                titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0xFF, 0x8A, 0x91, 0xA0);
            }
            else
            {
                titleBar.ButtonForegroundColor = Color.FromArgb(0xFF, 0x20, 0x23, 0x2B);
                titleBar.ButtonHoverForegroundColor = Color.FromArgb(0xFF, 0x10, 0x12, 0x18);
                titleBar.ButtonHoverBackgroundColor = Color.FromArgb(0x16, 0x20, 0x23, 0x2B);
                titleBar.ButtonPressedBackgroundColor = Color.FromArgb(0x24, 0x20, 0x23, 0x2B);
                titleBar.ButtonInactiveForegroundColor = Color.FromArgb(0xFF, 0x73, 0x79, 0x87);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ClearDrive] TitleBar caption color update skipped: {ex.Message}");
        }
    }
}
