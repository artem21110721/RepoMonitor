using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace RepoMonitor.Desktop.Services;

public sealed class WindowPlacementService
{
    private const double DefaultMargin = 24d;
    private const double MinVisibleOverlap = 48d;

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public WindowPlacementService(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RepoMonitor",
                "window-state.json")
            : filePath;
    }

    public WindowPlacementState? Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return null;
            string json = File.ReadAllText(_filePath);
            WindowPlacementState? state = JsonSerializer.Deserialize<WindowPlacementState>(json, SerializerOptions);
            if (state is null || !double.IsFinite(state.Left) || !double.IsFinite(state.Top))
            {
                return null;
            }

            return state;
        }
        catch
        {
            return null;
        }
    }

    public void Save(WindowPlacementState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (!double.IsFinite(state.Left) || !double.IsFinite(state.Top)) return;

        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _filePath + ".tmp";
            string json = JsonSerializer.Serialize(state, SerializerOptions);
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            // Ignore non-critical persistence errors on shutdown.
        }
    }

    public void ApplyOrDefault(Window window, WindowPlacementState? state)
    {
        ArgumentNullException.ThrowIfNull(window);

        double width = GetEffectiveWidth(window);
        double height = GetEffectiveHeight(window);
        window.WindowStartupLocation = WindowStartupLocation.Manual;

        if (state is not null && double.IsFinite(state.Left) && double.IsFinite(state.Top))
        {
            Rect candidate = new(state.Left, state.Top, width, height);
            if (IsVisibleOnAnyScreen(candidate, VisualTreeHelper.GetDpi(window)))
            {
                window.Left = state.Left;
                window.Top = state.Top;
                return;
            }
        }

        ResetToDefaultPosition(window);
    }

    public void ResetToDefaultPosition(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        double width = GetEffectiveWidth(window);
        Rect workArea = SystemParameters.WorkArea;

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Math.Max(workArea.Left + DefaultMargin, workArea.Right - width - DefaultMargin);
        window.Top = workArea.Top + DefaultMargin;
    }

    private static bool IsVisibleOnAnyScreen(Rect windowRect, DpiScale dpi)
    {
        double scaleX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        double scaleY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        foreach (Forms.Screen screen in Forms.Screen.AllScreens)
        {
            Drawing.Rectangle wa = screen.WorkingArea;
            Rect screenRect = new(
                wa.Left / scaleX,
                wa.Top / scaleY,
                wa.Width / scaleX,
                wa.Height / scaleY);

            Rect intersection = Rect.Intersect(windowRect, screenRect);
            if (!intersection.IsEmpty &&
                intersection.Width >= MinVisibleOverlap &&
                intersection.Height >= MinVisibleOverlap)
            {
                return true;
            }
        }

        return false;
    }

    private static double GetEffectiveWidth(Window window)
    {
        if (window.ActualWidth > 0) return window.ActualWidth;
        return !double.IsNaN(window.Width) && window.Width > 0 ? window.Width : 380d;
    }

    private static double GetEffectiveHeight(Window window)
    {
        if (window.ActualHeight > 0) return window.ActualHeight;
        return !double.IsNaN(window.Height) && window.Height > 0 ? window.Height : 420d;
    }
}