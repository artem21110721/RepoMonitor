using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.Mvvm;

namespace RepoMonitor.Desktop.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly AppConfig _originalConfig;
    private SourceConfigItemViewModel? _selectedSource;
    private string _pollIntervalText;
    private string? _validationError;

    public SettingsViewModel(AppConfig currentConfig)
    {
        _originalConfig = currentConfig ?? new AppConfig();
        _pollIntervalText = Math.Clamp(_originalConfig.PollIntervalSeconds, 15, 3600).ToString();

        if (_originalConfig.Sources is not null)
        {
            foreach (SourceConfig src in _originalConfig.Sources)
            {
                Sources.Add(new SourceConfigItemViewModel(src));
            }
        }

        SelectedSource = Sources.FirstOrDefault();
    }

    public ObservableCollection<SourceConfigItemViewModel> Sources { get; } = new();

    public GitPlatform[] Platforms { get; } = Enum.GetValues<GitPlatform>();
    public MonitoringMode[] Modes { get; } = Enum.GetValues<MonitoringMode>();

    public SourceConfigItemViewModel? SelectedSource
    {
        get => _selectedSource;
        set
        {
            if (SetProperty(ref _selectedSource, value))
            {
                OnPropertyChanged(nameof(HasSelectedSource));
                ValidationError = null;
            }
        }
    }

    public bool HasSelectedSource => SelectedSource is not null;

    public string PollIntervalText
    {
        get => _pollIntervalText;
        set
        {
            if (SetProperty(ref _pollIntervalText, value))
            {
                ValidationError = null;
            }
        }
    }

    public string? ValidationError
    {
        get => _validationError;
        private set => SetProperty(ref _validationError, value);
    }

    public void AddSource()
    {
        SourceConfigItemViewModel item = new(new SourceConfig
        {
            Platform = GitPlatform.GitHub,
            Mode = MonitoringMode.PublicRepository,
            BaseUrl = SourceConfigItemViewModel.GetDefaultBaseUrl(GitPlatform.GitHub),
            DisplayName = string.Empty,
            RepositoryPath = string.Empty
        });

        Sources.Add(item);
        SelectedSource = item;
        ValidationError = null;
    }

    public void RemoveSelectedSource()
    {
        if (SelectedSource is null)
        {
            return;
        }

        int index = Sources.IndexOf(SelectedSource);
        Sources.Remove(SelectedSource);

        if (Sources.Count == 0)
        {
            SelectedSource = null;
        }
        else
        {
            SelectedSource = Sources[Math.Min(index, Sources.Count - 1)];
        }

        ValidationError = null;
    }

    public bool TryBuildConfig(out AppConfig? result)
    {
        result = null;
        ValidationError = null;

        if (!int.TryParse(PollIntervalText.Trim(), out int pollSeconds) || pollSeconds < 15 || pollSeconds > 3600)
        {
            ValidationError = "Интервал опроса должен быть числом от 15 до 3600 секунд.";
            return false;
        }

        List<SourceConfig> builtSources = new();
        for (int i = 0; i < Sources.Count; i++)
        {
            SourceConfigItemViewModel item = Sources[i];

            if (item.RequiresRepositoryPath && string.IsNullOrWhiteSpace(item.RepositoryPath))
            {
                SelectedSource = item;
                ValidationError = $"Укажите путь или URL репозитория для источника «{item.ListTitle}».";
                return false;
            }

            if (item.Mode != MonitoringMode.PublicRepository && string.IsNullOrWhiteSpace(item.AccessToken))
            {
                SelectedSource = item;
                ValidationError = $"Для режима {item.Mode} необходимо указать токен доступа.";
                return false;
            }

            builtSources.Add(item.ToSourceConfig());
        }

        result = new AppConfig
        {
            PollIntervalSeconds = pollSeconds,
            AlwaysOnTop = _originalConfig.AlwaysOnTop,
            IsPinned = _originalConfig.IsPinned,
            WindowLeft = _originalConfig.WindowLeft,
            WindowTop = _originalConfig.WindowTop,
            WindowWidth = _originalConfig.WindowWidth,
            WindowHeight = _originalConfig.WindowHeight,
            Sources = builtSources
        };

        return true;
    }
}