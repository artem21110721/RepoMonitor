using System;
using System.Globalization;
using System.Windows.Data;

namespace RepoMonitor.Desktop.Converters;

public sealed class LocalTimestampConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is DateTimeOffset dto)
        {
            return dto.ToLocalTime().ToString("dd.MM HH:mm", culture);
        }

        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
