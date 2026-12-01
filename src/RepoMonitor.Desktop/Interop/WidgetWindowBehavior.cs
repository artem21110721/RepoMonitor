using System;
using System.Windows;
using System.Windows.Interop;

namespace RepoMonitor.Desktop.Interop;

public sealed class WidgetWindowBehavior : IDisposable
{
    private readonly Window _window;
    private readonly Func<bool> _isPinnedProvider;
    private HwndSource? _hwndSource;
    private bool _disposed;

    public WidgetWindowBehavior(Window window, Func<bool> isPinnedProvider)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _isPinnedProvider = isPinnedProvider ?? throw new ArgumentNullException(nameof(isPinnedProvider));
    }

    public void Attach()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        IntPtr handle = new WindowInteropHelper(_window).Handle;
        if (handle != IntPtr.Zero)
        {
            ApplyWin32Settings(handle);
            return;
        }

        _window.SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _window.SourceInitialized -= OnSourceInitialized;
        IntPtr handle = new WindowInteropHelper(_window).Handle;
        if (handle != IntPtr.Zero)
        {
            ApplyWin32Settings(handle);
        }
    }

    private void ApplyWin32Settings(IntPtr hwnd)
    {
        long exStyle = NativeMethods.GetWindowLongPtr(hwnd, NativeMethods.GwlExStyle).ToInt64();
        exStyle |= NativeMethods.WsExToolWindow;
        exStyle &= ~NativeMethods.WsExAppWindow;

        NativeMethods.SetWindowLongPtr(hwnd, NativeMethods.GwlExStyle, new IntPtr(exStyle));
        NativeMethods.SetWindowPos(
            hwnd,
            IntPtr.Zero,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove |
            NativeMethods.SwpNoSize |
            NativeMethods.SwpNoZOrder |
            NativeMethods.SwpNoActivate |
            NativeMethods.SwpFrameChanged);

        _hwndSource = HwndSource.FromHwnd(hwnd);
        _hwndSource?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmSysCommand)
        {
            int command = wParam.ToInt32() & 0xFFF0;
            if (command == NativeMethods.ScSize || command == NativeMethods.ScMaximize)
            {
                handled = true;
                return IntPtr.Zero;
            }

            if (command == NativeMethods.ScMove && _isPinnedProvider())
            {
                handled = true;
                return IntPtr.Zero;
            }
        }
        else if (msg == NativeMethods.WmSizing)
        {
            handled = true;
            return IntPtr.Zero;
        }
        else if (msg == NativeMethods.WmMoving && _isPinnedProvider())
        {
            handled = true;
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _window.SourceInitialized -= OnSourceInitialized;
        _hwndSource?.RemoveHook(WndProc);
        _hwndSource = null;
    }
}