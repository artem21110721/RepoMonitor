using System.Text;
using RepoMonitor.Core.Abstractions;
using RepoMonitor.Core.Models;
using RepoMonitor.Core.Services;

namespace RepoMonitor.Tests;

public class ConfigurationRepositoryTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _configPath;

    public ConfigurationRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"RepoMonitorTests_{Guid.NewGuid():N}");
        _configPath = Path.Combine(_tempDir, "config.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class FakeSecretProtector : ISecretProtector
    {
        public bool FailOnUnprotect { get; set; }

        public string Protect(string plainText) =>
            $"ENC:{Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText))}";

        public string Unprotect(string protectedText)
        {
            if (FailOnUnprotect)
            {
                throw new InvalidOperationException("Corrupted secret");
            }

            string payload = protectedText.StartsWith("ENC:", StringComparison.Ordinal)
                ? protectedText["ENC:".Length..]
                : protectedText;

            return Encoding.UTF8.GetString(Convert.FromBase64String(payload));
        }
    }

    [Fact]
    public void Load_WhenFileMissing_ReturnsDefaultConfig()
    {
        var repo = new ConfigurationRepository(new FakeSecretProtector(), _configPath);

        var config = repo.Load();

        Assert.Equal(60, config.PollIntervalSeconds);
        Assert.Empty(config.Sources);
    }

    [Fact]
    public void SaveAndLoad_EncryptsTokenOnDiskAndDecryptsOnLoad()
    {
        var protector = new FakeSecretProtector();
        var repo = new ConfigurationRepository(protector, _configPath);

        var config = new AppConfig
        {
            PollIntervalSeconds = 120,
            AlwaysOnTop = true,
            Sources =
            {
                new SourceConfig
                {
                    Platform = GitPlatform.GitHub,
                    Mode = MonitoringMode.PrivateRepository,
                    BaseUrl = "https://api.github.com",
                    RepositoryPath = "artem21110721/RepoMonitor",
                    AccessToken = "ghp_secret_token_123",
                    DisplayName = "RepoMonitor"
                }
            }
        };

        repo.Save(config);

        string rawJson = File.ReadAllText(_configPath);
        Assert.DoesNotContain("ghp_secret_token_123", rawJson);
        Assert.Contains("ENC:", rawJson);

        var loaded = repo.Load();
        Assert.Equal(120, loaded.PollIntervalSeconds);
        Assert.True(loaded.AlwaysOnTop);
        Assert.Single(loaded.Sources);
        Assert.Equal("ghp_secret_token_123", loaded.Sources[0].AccessToken);
    }

    [Fact]
    public void Load_WhenSecretDecryptionFails_ClearsTokenWithoutCrashing()
    {
        var protector = new FakeSecretProtector();
        var repo = new ConfigurationRepository(protector, _configPath);

        repo.Save(new AppConfig
        {
            Sources =
            {
                new SourceConfig
                {
                    Platform = GitPlatform.GitHub,
                    RepositoryPath = "org/repo",
                    AccessToken = "secret"
                }
            }
        });

        protector.FailOnUnprotect = true;

        var loaded = repo.Load();
        Assert.Single(loaded.Sources);
        Assert.Equal(string.Empty, loaded.Sources[0].AccessToken);
    }

    [Fact]
    public void Load_WhenJsonCorrupted_ReturnsDefaultConfig()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_configPath, "{ broken json");

        var repo = new ConfigurationRepository(new FakeSecretProtector(), _configPath);

        var loaded = repo.Load();
        Assert.Equal(60, loaded.PollIntervalSeconds);
        Assert.Empty(loaded.Sources);
    }
}
