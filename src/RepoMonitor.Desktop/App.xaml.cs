using System;
using System.ComponentModel;
using System.Windows;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.Services;
using RepoMonitor.Desktop.ViewModels;
using RepoMonitor.Desktop.Views;

namespace RepoMonitor.Desktop;

public partial class App : Application
{
    private DesktopConfigurationService? _configService;
    private DesktopMonitorHost? _monitorHost;
    private AppConfig _currentConfig = new();
    private WindowPlacementService? _placementService;
    private WidgetViewModel? _viewModel;
    private WidgetWindow? _widgetWindow;
    private SettingsWindow? _settingsWindow;
    private TrayIconService? _trayIconService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _configService = new DesktopConfigurationService();
        _currentConfig = _configService.LoadOrCreateDefault();

        _monitorHost = new DesktopMonitorHost();
        _monitorHost.ApplyConfig(_currentConfig);

        _placementService = new WindowPlacementService();
        _viewModel = new WidgetViewModel(_monitorHost, Dispatcher);
        _viewModel.SettingsRequested += OnSettingsRequested;

        _widgetWindow = new WidgetWindow(_viewModel, _placementService);
        MainWindow = _widgetWindow;

        _trayIconService = new TrayIconService();
        _trayIconService.ToggleVisibilityRequested += OnToggleVisibilityRequested;
        _trayIconService.RefreshRequested += OnRefreshRequested;
        _trayIconService.SettingsRequested += OnSettingsRequested;
        _trayIconService.ToggleAlwaysOnTopRequested += OnToggleAlwaysOnTopRequested;
        _trayIconService.TogglePinnedRequested += OnTogglePinnedRequested;
        _trayIconService.ResetPositionRequested += OnResetPositionRequested;
        _trayIconService.ExitRequested += OnExitRequested;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _widgetWindow.IsVisibleChanged += OnWidgetVisibilityChanged;
        SessionEnding += OnSessionEnding;

        _widgetWindow.Show();
        _viewModel.SyncFromHost();
        _monitorHost.Start();
        SyncTrayState();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SessionEnding -= OnSessionEnding;

        if (_widgetWindow is not null)
        {
            _widgetWindow.IsVisibleChanged -= OnWidgetVisibilityChanged;
        }

        if (_viewModel is not null)
        {
            _viewModel.SettingsRequested -= OnSettingsRequested;
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.Dispose();
            _viewModel = null;
        }

        if (_trayIconService is not null)
        {
            _trayIconService.ToggleVisibilityRequested -= OnToggleVisibilityRequested;
            _trayIconService.RefreshRequested -= OnRefreshRequested;
            _trayIconService.SettingsRequested -= OnSettingsRequested;
            _trayIconService.ToggleAlwaysOnTopRequested -= OnToggleAlwaysOnTopRequested;
            _trayIconService.TogglePinnedRequested -= OnTogglePinnedRequested;
            _trayIconService.ResetPositionRequested -= OnResetPositionRequested;
            _trayIconService.ExitRequested -= OnExitRequested;
            _trayIconService.Dispose();
            _trayIconService = null;
        }

        if (_monitorHost is not null)
        {
            _monitorHost.Stop();
            _monitorHost.Dispose();
            _monitorHost = null;
        }

        base.OnExit(e);
    }

    private void OnToggleVisibilityRequested(object? sender, EventArgs e)
    {
        _widgetWindow?.ToggleVisibility();
        SyncTrayState();
    }

    private void OnRefreshRequested(object? sender, EventArgs e)
    {
        if (_viewModel?.RefreshCommand.CanExecute(null) == true)
        {
            _viewModel.RefreshCommand.Execute(null);
        }
    }

    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        if (_configService is null || _monitorHost is null) return;

        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
            {
                _settingsWindow.WindowState = WindowState.Normal;
            }

            _settingsWindow.Activate();
            return;
        }

        SettingsWindow dialog = new(_currentConfig);
        if (_widgetWindow is { IsVisible: true })
        {
            dialog.Owner = _widgetWindow;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        _settingsWindow = dialog;
        bool? saved;
        try
        {
            saved = dialog.ShowDialog();
        }
        finally
        {
            _settingsWindow = null;
        }

        if (saved == true && dialog.ResultConfig is not null)
        {
            AppConfig updated = dialog.ResultConfig;
            if (_viewModel is not null)
            {
                updated.AlwaysOnTop = _viewModel.IsAlwaysOnTop;
                updated.IsPinned = _viewModel.IsPinned;
            }

            _currentConfig = updated;
            _configService.Save(_currentConfig);
            _monitorHost.ApplyConfig(_currentConfig);
            _ = _monitorHost.TriggerRefreshAsync();
            SyncTrayState();
        }
    }

    private void OnToggleAlwaysOnTopRequested(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.IsAlwaysOnTop = !_viewModel.IsAlwaysOnTop;
        }
    }

    private void OnTogglePinnedRequested(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.IsPinned = !_viewModel.IsPinned;
        }
    }

    private void OnResetPositionRequested(object? sender, EventArgs e)
    {
        _widgetWindow?.ShowFromTray();
        _widgetWindow?.ResetPosition();
        SyncTrayState();
    }

    private void OnExitRequested(object? sender, EventArgs e) => ExitApplication();

    private void OnSessionEnding(object sender, SessionEndingCancelEventArgs e) => ExitApplication();

    private void OnWidgetVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e) => SyncTrayState();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WidgetViewModel.IsAlwaysOnTop)
            or nameof(WidgetViewModel.IsPinned)
            or nameof(WidgetViewModel.StatusSummary))
        {
            SyncTrayState();
        }
    }

    private void SyncTrayState()
    {
        if (_trayIconService is null || _widgetWindow is null || _viewModel is null) return;

        _trayIconService.UpdateState(
            _widgetWindow.IsVisible,
            _viewModel.IsAlwaysOnTop,
            _viewModel.IsPinned,
            $"RepoMonitor — {_viewModel.StatusSummary}");
    }

    private void ExitApplication()
    {
        _settingsWindow?.Close();

        if (_widgetWindow is not null)
        {
            _widgetWindow.PrepareForExit();
            _widgetWindow.Close();
        }

        Shutdown();
    }
}