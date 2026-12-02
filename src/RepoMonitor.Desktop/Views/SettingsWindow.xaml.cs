using System;
using System.ComponentModel;
using System.Windows;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.ViewModels;

namespace RepoMonitor.Desktop.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _viewModel;
    private bool _syncingToken;

    public SettingsWindow(AppConfig currentConfig)
    {
        InitializeComponent();
        _viewModel = new SettingsViewModel(currentConfig);
        DataContext = _viewModel;

        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SyncTokenBox();
    }

    public AppConfig? ResultConfig { get; private set; }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        base.OnClosed(e);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.SelectedSource))
        {
            SyncTokenBox();
        }
    }

    private void SyncTokenBox()
    {
        _syncingToken = true;
        try
        {
            TokenBox.Password = _viewModel.SelectedSource?.AccessToken ?? string.Empty;
        }
        finally
        {
            _syncingToken = false;
        }
    }

    private void TokenBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_syncingToken || _viewModel.SelectedSource is null)
        {
            return;
        }

        _viewModel.SelectedSource.AccessToken = TokenBox.Password;
    }

    private void AddSourceButton_Click(object sender, RoutedEventArgs e)
        => _viewModel.AddSource();

    private void RemoveSourceButton_Click(object sender, RoutedEventArgs e)
        => _viewModel.RemoveSelectedSource();

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.TryBuildConfig(out AppConfig? updated) || updated is null)
        {
            return;
        }

        ResultConfig = updated;
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}