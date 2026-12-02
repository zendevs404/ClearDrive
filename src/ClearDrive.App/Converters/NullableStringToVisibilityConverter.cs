using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace ClearDrive.App.Converters;

/// <summary>
/// Shows an element only when the bound string is non-empty.
/// </summary>
public sealed class NullableStringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is string s && !string.IsNullOrWhiteSpace(s)
            ? Visibility.Visible
            : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
