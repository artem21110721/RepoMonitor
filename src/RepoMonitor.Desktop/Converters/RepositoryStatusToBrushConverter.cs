using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using RepoMonitor.Core.Models;

namespace RepoMonitor.Desktop.Converters;

public sealed class RepositoryStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush ActiveBrush = CreateBrush(0x3F, 0xB9, 0x50);
    private static readonly SolidColorBrush SyncingBrush = CreateBrush(0x58, 0xA6, 0xFF);
    private static readonly SolidColorBrush UpdatedBrush = CreateBrush(0xD2, 0x99, 0x22);
    private static readonly SolidColorBrush RateLimitedBrush = CreateBrush(0xF0, 0x88, 0x3E);
    private static readonly SolidColorBrush ErrorBrush = CreateBrush(0xF8, 0x51, 0x49);
    private static readonly SolidColorBrush DefaultBrush = CreateBrush(0x8B, 0x94, 0x9E);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is RepositoryStatus status)
        {
            return status switch
            {
                RepositoryStatus.Active => ActiveBrush,
                RepositoryStatus.Syncing => SyncingBrush,
                RepositoryStatus.Updated => UpdatedBrush,
                RepositoryStatus.RateLimited => RateLimitedBrush,
                RepositoryStatus.Unauthorized => ErrorBrush,
                RepositoryStatus.NotFound => ErrorBrush,
                RepositoryStatus.NetworkError => ErrorBrush,
                _ => DefaultBrush
            };
        }

        return DefaultBrush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static SolidColorBrush CreateBrush(byte r, byte g, byte b)
    {
        SolidColorBrush brush = new(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
