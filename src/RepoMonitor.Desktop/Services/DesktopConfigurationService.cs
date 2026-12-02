using System;
using System.Collections.Generic;
using System.IO;
using RepoMonitor.Core.Models;
using RepoMonitor.Core.Services;

namespace RepoMonitor.Desktop.Services;

public sealed class DesktopConfigurationService
{
    private readonly ConfigurationRepository _repository;

    public DesktopConfigurationService(ConfigurationRepository? repository = null)
    {
        _repository = repository ?? new ConfigurationRepository(new DpapiSecretProtector());
    }

    public string ConfigFilePath => _repository.FilePath;

    public AppConfig LoadOrCreateDefault()
    {
        if (!File.Exists(_repository.FilePath))
        {
            AppConfig defaultConfig = CreateDefaultConfig();
            Save(defaultConfig);
            return defaultConfig;
        }

        AppConfig loaded = _repository.Load();
        loaded.PollIntervalSeconds = Math.Clamp(loaded.PollIntervalSeconds, 15, 3600);
        loaded.Sources ??= new List<SourceConfig>();
        return loaded;
    }

    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        config.PollIntervalSeconds = Math.Clamp(config.PollIntervalSeconds, 15, 3600);
        config.Sources ??= new List<SourceConfig>();
        _repository.Save(config);
    }

    public static AppConfig CreateDefaultConfig()
    {
        return new AppConfig
        {
            PollIntervalSeconds = 60,
            Sources = new List<SourceConfig>
            {
                new SourceConfig
                {
                    Platform = GitPlatform.GitHub,
                    Mode = MonitoringMode.PublicRepository,
                    BaseUrl = "https://api.github.com",
                    RepositoryPath = "https://github.com/microsoft/calculator",
                    DisplayName = "Calculator"
                },
                new SourceConfig
                {
                    Platform = GitPlatform.GitLab,
                    Mode = MonitoringMode.PublicRepository,
                    BaseUrl = "https://gitlab.com",
                    RepositoryPath = "https://gitlab.com/inkscape/inkscape",
                    DisplayName = "Inkscape"
                },
                new SourceConfig
                {
                    Platform = GitPlatform.Forgejo,
                    Mode = MonitoringMode.PublicRepository,
                    BaseUrl = "https://codeberg.org",
                    RepositoryPath = "https://codeberg.org/forgejo/forgejo",
                    DisplayName = "Forgejo"
                }
            }
        };
    }
}