using System;
using System.Globalization;
using System.Windows.Data;
using RepoMonitor.Core.Models;

namespace RepoMonitor.Desktop.Converters;

public sealed class ActivityTypeToLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ActivityType activityType)
        {
            return activityType switch
            {
                ActivityType.Commit => "COMMIT",
                ActivityType.PullRequest => "PR / MR",
                ActivityType.Issue => "ISSUE",
                _ => activityType.ToString().ToUpperInvariant()
            };
        }

        return string.Empty;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
