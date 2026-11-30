using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using RepoMonitor.Core.Models;

namespace RepoMonitor.Desktop.Converters;

public sealed class PlatformToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush GitHubBrush = CreateBrush(0x58, 0xA6, 0xFF);
    private static readonly SolidColorBrush GitLabBrush = CreateBrush(0xFC, 0x6D, 0x26);
    private static readonly SolidColorBrush ForgejoBrush = CreateBrush(0x3F, 0xB9, 0x50);
    private static readonly SolidColorBrush DefaultBrush = CreateBrush(0x8B, 0x94, 0x9E);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is GitPlatform platform)
        {
            return platform switch
            {
                GitPlatform.GitHub => GitHubBrush,
                GitPlatform.GitLab => GitLabBrush,
                GitPlatform.Forgejo => ForgejoBrush,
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
