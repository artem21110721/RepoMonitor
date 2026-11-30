using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using RepoMonitor.Core.Models;

namespace RepoMonitor.Desktop.Converters;

public sealed class ActivityTypeToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush CommitBrush = CreateBrush(0x3F, 0xB9, 0x50);
    private static readonly SolidColorBrush PullRequestBrush = CreateBrush(0xA3, 0x71, 0xF7);
    private static readonly SolidColorBrush IssueBrush = CreateBrush(0xD2, 0x99, 0x22);
    private static readonly SolidColorBrush DefaultBrush = CreateBrush(0x8B, 0x94, 0x9E);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ActivityType activityType)
        {
            return activityType switch
            {
                ActivityType.Commit => CommitBrush,
                ActivityType.PullRequest => PullRequestBrush,
                ActivityType.Issue => IssueBrush,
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
