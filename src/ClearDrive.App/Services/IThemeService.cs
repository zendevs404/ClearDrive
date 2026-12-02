using ClearDrive.Core.Enums;
using Microsoft.UI.Xaml;

namespace ClearDrive.App.Services;

/// <summary>
/// Manages Light/Dark/System theme switching, Windows backdrop selection (Mica vs opaque fallback),
/// title bar caption button contrast, and system accessibility awareness.
/// </summary>
public interface IThemeService
{
    AppThemePreference ThemePreference { get; }

    bool IsTransparencyEnabled { get; }

    bool IsSystemTransparencySupported { get; }

    bool AreSystemAnimationsEnabled { get; }

    ElementTheme EffectiveElementTheme { get; }

    event EventHandler? AppearanceChanged;

    void AttachWindow(Window window, FrameworkElement rootElement);

    void SetThemePreference(AppThemePreference preference);

    void SetTransparencyEnabled(bool enabled);
}
