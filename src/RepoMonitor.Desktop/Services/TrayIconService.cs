using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using RepoMonitor.Desktop.Interop;
using Forms = System.Windows.Forms;

namespace RepoMonitor.Desktop.Services;

public sealed class TrayIconService : IDisposable
{
    private const int MaxTooltipLength = 63;

    private readonly Icon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _toggleVisibilityItem;
    private readonly Forms.ToolStripMenuItem _alwaysOnTopItem;
    private readonly Forms.ToolStripMenuItem _pinnedItem;
    private readonly Forms.NotifyIcon _notifyIcon;
    private bool _disposed;

    public TrayIconService()
    {
        _icon = CreateTrayIcon();
        _menu = new Forms.ContextMenuStrip();

        _toggleVisibilityItem = new Forms.ToolStripMenuItem("Скрыть виджет", null, (_, _) => ToggleVisibilityRequested?.Invoke(this, EventArgs.Empty));
        var refreshItem = new Forms.ToolStripMenuItem("Обновить сейчас", null, (_, _) => RefreshRequested?.Invoke(this, EventArgs.Empty));
        var settingsItem = new Forms.ToolStripMenuItem("Настройки источников...", null, (_, _) => SettingsRequested?.Invoke(this, EventArgs.Empty));
        _alwaysOnTopItem = new Forms.ToolStripMenuItem("Поверх всех окон", null, (_, _) => ToggleAlwaysOnTopRequested?.Invoke(this, EventArgs.Empty));
        _pinnedItem = new Forms.ToolStripMenuItem("Закрепить позицию", null, (_, _) => TogglePinnedRequested?.Invoke(this, EventArgs.Empty));
        var resetPositionItem = new Forms.ToolStripMenuItem("Сбросить позицию окна", null, (_, _) => ResetPositionRequested?.Invoke(this, EventArgs.Empty));
        var exitItem = new Forms.ToolStripMenuItem("Выход", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));

        _menu.Items.Add(_toggleVisibilityItem);
        _menu.Items.Add(refreshItem);
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(_alwaysOnTopItem);
        _menu.Items.Add(_pinnedItem);
        _menu.Items.Add(resetPositionItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _icon,
            Text = "RepoMonitor",
            ContextMenuStrip = _menu,
            Visible = true
        };

        _notifyIcon.MouseDoubleClick += OnMouseDoubleClick;
    }

    public event EventHandler? ToggleVisibilityRequested;
    public event EventHandler? RefreshRequested;
    public event EventHandler? SettingsRequested;
    public event EventHandler? ToggleAlwaysOnTopRequested;
    public event EventHandler? TogglePinnedRequested;
    public event EventHandler? ResetPositionRequested;
    public event EventHandler? ExitRequested;

    public void UpdateState(bool isVisible, bool isAlwaysOnTop, bool isPinned, string? tooltip = null)
    {
        if (_disposed) return;

        _toggleVisibilityItem.Text = isVisible ? "Скрыть виджет" : "Показать виджет";
        _alwaysOnTopItem.Checked = isAlwaysOnTop;
        _pinnedItem.Checked = isPinned;

        if (!string.IsNullOrWhiteSpace(tooltip))
        {
            string trimmed = tooltip.Trim();
            _notifyIcon.Text = trimmed.Length <= MaxTooltipLength
                ? trimmed
                : trimmed[..(MaxTooltipLength - 1)] + "…";
        }
    }

    private void OnMouseDoubleClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            ToggleVisibilityRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using GraphicsPath roundedBg = CreateRoundedRectangle(new Rectangle(1, 1, 29, 29), 7);
            using var bgBrush = new SolidBrush(Color.FromArgb(255, 22, 27, 34));
            using var borderPen = new Pen(Color.FromArgb(255, 56, 139, 253), 2f);
            g.FillPath(bgBrush, roundedBg);
            g.DrawPath(borderPen, roundedBg);

            using var linePen = new Pen(Color.FromArgb(255, 88, 166, 255), 2.2f);
            g.DrawLine(linePen, 11, 10, 11, 22);
            g.DrawLine(linePen, 11, 17, 21, 12);

            using var nodeBrush = new SolidBrush(Color.FromArgb(255, 63, 185, 80));
            using var accentBrush = new SolidBrush(Color.FromArgb(255, 88, 166, 255));
            g.FillEllipse(accentBrush, 8, 7, 6, 6);
            g.FillEllipse(accentBrush, 8, 19, 6, 6);
            g.FillEllipse(nodeBrush, 18, 9, 6, 6);
        }

        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _notifyIcon.MouseDoubleClick -= OnMouseDoubleClick;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}