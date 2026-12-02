using Microsoft.UI.Xaml.Data;

namespace ClearDrive.App.Converters;

/// <summary>
/// Negates a boolean value for declarative XAML bindings.
/// </summary>
public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is bool b ? !b : true;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        value is bool b ? !b : false;
}
