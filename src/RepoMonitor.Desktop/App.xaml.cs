using System;
using System.ComponentModel;
using System.Windows;
using RepoMonitor.Desktop.Services;
using RepoMonitor.Desktop.ViewModels;
using RepoMonitor.Desktop.Views;

namespace RepoMonitor.Desktop;

public partial class App : Application
{
    private WindowPlacementService? _placementService;
    private WidgetViewModel? _viewModel;
    private WidgetWindow? _widgetWindow;
    private TrayIconService? _trayIconService;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _placementService = new WindowPlacementService();
        _viewModel = new WidgetViewModel();
        _viewModel.LoadPreviewData();

        _widgetWindow = new WidgetWindow(_viewModel, _placementService);
        MainWindow = _widgetWindow;

        _trayIconService = new TrayIconService();
        _trayIconService.ToggleVisibilityRequested += OnToggleVisibilityRequested;
        _trayIconService.RefreshRequested += OnRefreshRequested;
        _trayIconService.ToggleAlwaysOnTopRequested += OnToggleAlwaysOnTopRequested;
        _trayIconService.TogglePinnedRequested += OnTogglePinnedRequested;
        _trayIconService.ResetPositionRequested += OnResetPositionRequested;
        _trayIconService.ExitRequested += OnExitRequested;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _widgetWindow.IsVisibleChanged += OnWidgetVisibilityChanged;
        SessionEnding += OnSessionEnding;

        _widgetWindow.Show();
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
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        if (_trayIconService is not null)
        {
            _trayIconService.ToggleVisibilityRequested -= OnToggleVisibilityRequested;
            _trayIconService.RefreshRequested -= OnRefreshRequested;
            _trayIconService.ToggleAlwaysOnTopRequested -= OnToggleAlwaysOnTopRequested;
            _trayIconService.TogglePinnedRequested -= OnTogglePinnedRequested;
            _trayIconService.ResetPositionRequested -= OnResetPositionRequested;
            _trayIconService.ExitRequested -= OnExitRequested;
            _trayIconService.Dispose();
            _trayIconService = null;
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
        if (_widgetWindow is not null)
        {
            _widgetWindow.PrepareForExit();
            _widgetWindow.Close();
        }

        Shutdown();
    }
}