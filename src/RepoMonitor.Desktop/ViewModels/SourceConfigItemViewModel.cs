using System;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.Mvvm;

namespace RepoMonitor.Desktop.ViewModels;

public sealed class SourceConfigItemViewModel : ObservableObject
{
    private GitPlatform _platform;
    private MonitoringMode _mode;
    private string _baseUrl = string.Empty;
    private string _repositoryPath = string.Empty;
    private string _accessToken = string.Empty;
    private string _displayName = string.Empty;

    public SourceConfigItemViewModel(SourceConfig source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Id = string.IsNullOrWhiteSpace(source.Id) ? Guid.NewGuid().ToString("N") : source.Id;
        _platform = source.Platform;
        _mode = source.Mode;
        _baseUrl = string.IsNullOrWhiteSpace(source.BaseUrl) ? GetDefaultBaseUrl(source.Platform) : source.BaseUrl;
        _repositoryPath = source.RepositoryPath ?? string.Empty;
        _accessToken = source.AccessToken ?? string.Empty;
        _displayName = source.DisplayName ?? string.Empty;
    }

    public string Id { get; }

    public GitPlatform Platform
    {
        get => _platform;
        set
        {
            GitPlatform previous = _platform;
            if (SetProperty(ref _platform, value))
            {
                if (string.IsNullOrWhiteSpace(BaseUrl) || IsDefaultBaseUrl(BaseUrl, previous))
                {
                    BaseUrl = GetDefaultBaseUrl(value);
                }

                OnPropertyChanged(nameof(ListTitle));
                OnPropertyChanged(nameof(ListSubtitle));
            }
        }
    }

    public MonitoringMode Mode
    {
        get => _mode;
        set
        {
            if (SetProperty(ref _mode, value))
            {
                OnPropertyChanged(nameof(RequiresRepositoryPath));
                OnPropertyChanged(nameof(TokenHint));
                OnPropertyChanged(nameof(ListSubtitle));
            }
        }
    }

    public string BaseUrl
    {
        get => _baseUrl;
        set => SetProperty(ref _baseUrl, value);
    }

    public string RepositoryPath
    {
        get => _repositoryPath;
        set
        {
            if (SetProperty(ref _repositoryPath, value))
            {
                OnPropertyChanged(nameof(ListTitle));
            }
        }
    }

    public string AccessToken
    {
        get => _accessToken;
        set => SetProperty(ref _accessToken, value);
    }

    public string DisplayName
    {
        get => _displayName;
        set
        {
            if (SetProperty(ref _displayName, value))
            {
                OnPropertyChanged(nameof(ListTitle));
            }
        }
    }

    public bool RequiresRepositoryPath => Mode != MonitoringMode.AccountRepositories;

    public string TokenHint => Mode == MonitoringMode.PublicRepository
        ? "Необязательно для публичных репо (увеличивает квоту API). Шифруется через Windows DPAPI."
        : "Обязательно для приватных репозиториев и списка аккаунта. Шифруется через Windows DPAPI.";

    public string ListTitle
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(DisplayName)) return DisplayName.Trim();
            if (!string.IsNullOrWhiteSpace(RepositoryPath)) return RepositoryPath.Trim();
            return $"{Platform} (новый)";
        }
    }

    public string ListSubtitle => Mode switch
    {
        MonitoringMode.AccountRepositories => $"{Platform} • Репозитории аккаунта",
        MonitoringMode.PrivateRepository => $"{Platform} • Приватный",
        _ => $"{Platform} • Публичный"
    };

    public SourceConfig ToSourceConfig()
    {
        return new SourceConfig
        {
            Id = Id,
            Platform = Platform,
            Mode = Mode,
            BaseUrl = string.IsNullOrWhiteSpace(BaseUrl) ? GetDefaultBaseUrl(Platform) : BaseUrl.Trim(),
            RepositoryPath = RequiresRepositoryPath ? RepositoryPath.Trim() : string.Empty,
            AccessToken = string.IsNullOrWhiteSpace(AccessToken) ? null : AccessToken.Trim(),
            DisplayName = DisplayName.Trim()
        };
    }

    public static string GetDefaultBaseUrl(GitPlatform platform) => platform switch
    {
        GitPlatform.GitLab => "https://gitlab.com",
        GitPlatform.Forgejo => "https://codeberg.org",
        _ => "https://api.github.com"
    };

    private static bool IsDefaultBaseUrl(string url, GitPlatform platform)
        => string.Equals(url.Trim().TrimEnd('/'), GetDefaultBaseUrl(platform), StringComparison.OrdinalIgnoreCase);
}