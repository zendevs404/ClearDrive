using System.Globalization;

namespace ClearDrive.Core.Models;

/// <summary>
/// Deterministic, locale-safe binary storage size formatter suitable for tabular UI presentation.
/// </summary>
public static class ByteSizeFormatter
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB"];

    public static string Format(long bytes)
    {
        if (bytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bytes), bytes, "Byte count cannot be negative.");
        }

        if (bytes == 0)
        {
            return "0 B";
        }

        double value = bytes;
        int unitIndex = 0;

        while (value >= 1024d && unitIndex < Units.Length - 1)
        {
            value /= 1024d;
            unitIndex++;
        }

        return unitIndex == 0
            ? string.Format(CultureInfo.InvariantCulture, "{0:0} {1}", value, Units[unitIndex])
            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} {1}", value, Units[unitIndex]);
    }
}
