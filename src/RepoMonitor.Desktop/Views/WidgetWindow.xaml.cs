using System;
using System.Windows;
using System.Windows.Input;
using RepoMonitor.Desktop.ViewModels;

namespace RepoMonitor.Desktop.Views;

public partial class WidgetWindow : Window
{
    private readonly WidgetViewModel _viewModel;

    public WidgetWindow(WidgetViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = _viewModel;
        _viewModel.HideToTrayRequested += OnHideToTrayRequested;
        Closed += OnWindowClosed;
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && !_viewModel.IsPinned) DragMove();
    }

    private void OnHideToTrayRequested(object? sender, EventArgs e) => WindowState = WindowState.Minimized;

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _viewModel.HideToTrayRequested -= OnHideToTrayRequested;
        Closed -= OnWindowClosed;
    }
}
