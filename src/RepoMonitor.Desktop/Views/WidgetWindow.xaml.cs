using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using RepoMonitor.Desktop.Interop;
using RepoMonitor.Desktop.Services;
using RepoMonitor.Desktop.ViewModels;

namespace RepoMonitor.Desktop.Views;

public partial class WidgetWindow : Window
{
    private readonly WidgetViewModel _viewModel;
    private readonly WindowPlacementService _placementService;
    private readonly WidgetWindowBehavior _windowBehavior;
    private bool _allowClose;

    public WidgetWindow(WidgetViewModel viewModel, WindowPlacementService placementService)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _placementService = placementService ?? throw new ArgumentNullException(nameof(placementService));

        InitializeComponent();
        DataContext = _viewModel;

        WindowPlacementState? savedState = _placementService.Load();
        if (savedState is not null)
        {
            _viewModel.IsAlwaysOnTop = savedState.IsAlwaysOnTop;
            _viewModel.IsPinned = savedState.IsPinned;
        }

        _placementService.ApplyOrDefault(this, savedState);

        _windowBehavior = new WidgetWindowBehavior(this, () => _viewModel.IsPinned);
        _windowBehavior.Attach();

        _viewModel.HideToTrayRequested += OnHideToTrayRequested;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Closing += OnWindowClosing;
        Closed += OnWindowClosed;
    }

    public void HideToTray() => Hide();

    public void ShowFromTray()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    public void ToggleVisibility()
    {
        if (IsVisible) HideToTray();
        else ShowFromTray();
    }

    public void ResetPosition()
    {
        _placementService.ResetToDefaultPosition(this);
        SaveCurrentPlacement();
    }

    public void PrepareForExit()
    {
        _allowClose = true;
        SaveCurrentPlacement();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && !_viewModel.IsPinned)
        {
            DragMove();
            SaveCurrentPlacement();
        }
    }

    private void OnHideToTrayRequested(object? sender, EventArgs e) => HideToTray();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WidgetViewModel.IsAlwaysOnTop) or nameof(WidgetViewModel.IsPinned))
        {
            SaveCurrentPlacement();
        }
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        SaveCurrentPlacement();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _viewModel.HideToTrayRequested -= OnHideToTrayRequested;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        Closing -= OnWindowClosing;
        Closed -= OnWindowClosed;
        _windowBehavior.Dispose();
    }

    private void SaveCurrentPlacement()
    {
        if (!IsLoaded || WindowState != WindowState.Normal) return;
        if (!double.IsFinite(Left) || !double.IsFinite(Top)) return;

        _placementService.Save(new WindowPlacementState
        {
            Left = Left,
            Top = Top,
            IsAlwaysOnTop = _viewModel.IsAlwaysOnTop,
            IsPinned = _viewModel.IsPinned
        });
    }
}