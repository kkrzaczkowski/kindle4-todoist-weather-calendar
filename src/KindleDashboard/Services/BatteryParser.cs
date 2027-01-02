using System.Globalization;

namespace KindleDashboard.Services;

internal static class BatteryParser
{
    public static int? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return null;
        }

        if (value is < 0 or > 100)
        {
            return null;
        }

        return value;
    }

    public static string Format(int? percent)
        => percent is int value ? $"{value}%" : "—";
}
