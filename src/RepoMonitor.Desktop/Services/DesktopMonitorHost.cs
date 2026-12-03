using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using RepoMonitor.Core.Abstractions;
using RepoMonitor.Core.Clients;
using RepoMonitor.Core.Http;
using RepoMonitor.Core.Models;
using RepoMonitor.Core.Services;

namespace RepoMonitor.Desktop.Services;

public sealed class DesktopMonitorHost : IDisposable
{
    private static readonly TimeSpan NetworkRecoveryDelay = TimeSpan.FromSeconds(2);

    private readonly HttpClient _httpClient;
    private readonly RepositoryMonitorEngine _engine;
    private CancellationTokenSource? _networkRecoveryCts;
    private volatile bool _isRunning;
    private bool _disposed;

    public DesktopMonitorHost()
    {
        _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        ETagCache etagCache = new();
        ConditionalHttpClient conditionalHttp = new(_httpClient, etagCache);

        IGitPlatformClient[] clients =
        {
            new GitHubPlatformClient(conditionalHttp),
            new GitLabPlatformClient(conditionalHttp),
            new ForgejoPlatformClient(conditionalHttp)
        };

        ActivityAggregator aggregator = new(50);
        _engine = new RepositoryMonitorEngine(clients, aggregator);
        _engine.SyncStateChanged += OnEngineSyncStateChanged;
        _engine.RepositoryStatusChanged += OnEngineRepositoryStatusChanged;
        _engine.ActivitiesAdded += OnEngineActivitiesAdded;
        NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
    }

    public AppConfig CurrentConfig { get; private set; } = new();

    public event EventHandler<bool>? SyncStateChanged;
    public event EventHandler<RepositoryStatusChangedEventArgs>? RepositoryStatusChanged;
    public event EventHandler<ActivitiesAddedEventArgs>? ActivitiesAdded;
    public event EventHandler? ConfigurationApplied;

    public void ApplyConfig(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        ThrowIfDisposed();

        CurrentConfig = config;
        int interval = Math.Clamp(config.PollIntervalSeconds, 15, 3600);
        _engine.Configure(config.Sources ?? new List<SourceConfig>(), TimeSpan.FromSeconds(interval));
        ConfigurationApplied?.Invoke(this, EventArgs.Empty);
    }

    public void Start()
    {
        ThrowIfDisposed();
        _isRunning = true;
        _engine.Start();
    }

    public void Stop()
    {
        if (_disposed)
        {
            return;
        }

        _isRunning = false;
        CancelPendingNetworkRecovery();
        _engine.Stop();
    }

    public Task TriggerRefreshAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return Task.CompletedTask;
        }

        return _engine.TriggerRefreshAsync(cancellationToken);
    }

    public IReadOnlyList<TrackedRepository> GetRepositories() => _engine.GetRepositories();

    public IReadOnlyList<ActivityItem> GetActivities() => _engine.GetActivities();

    private void OnNetworkAvailabilityChanged(object? sender, NetworkAvailabilityEventArgs e)
    {
        if (_disposed || !_isRunning || !e.IsAvailable)
        {
            return;
        }

        _ = ScheduleNetworkRecoveryRefreshAsync();
    }

    private async Task ScheduleNetworkRecoveryRefreshAsync()
    {
        CancellationTokenSource nextCts = new();
        CancellationTokenSource? previousCts = Interlocked.Exchange(ref _networkRecoveryCts, nextCts);
        if (previousCts is not null)
        {
            try { previousCts.Cancel(); }
            catch (ObjectDisposedException) { }
            previousCts.Dispose();
        }

        CancellationToken token = nextCts.Token;
        try
        {
            await Task.Delay(NetworkRecoveryDelay, token).ConfigureAwait(false);
            if (_disposed || !_isRunning || token.IsCancellationRequested)
            {
                return;
            }

            await _engine.TriggerRefreshAsync(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            // Ошибки повторного опроса уже отражаются через статусы репозиториев в движке.
        }
    }

    private void CancelPendingNetworkRecovery()
    {
        CancellationTokenSource? cts = Interlocked.Exchange(ref _networkRecoveryCts, null);
        if (cts is null)
        {
            return;
        }

        try { cts.Cancel(); }
        catch (ObjectDisposedException) { }
        cts.Dispose();
    }

    private void OnEngineSyncStateChanged(object? sender, bool isSyncing)
        => SyncStateChanged?.Invoke(this, isSyncing);

    private void OnEngineRepositoryStatusChanged(object? sender, RepositoryStatusChangedEventArgs e)
        => RepositoryStatusChanged?.Invoke(this, e);

    private void OnEngineActivitiesAdded(object? sender, ActivitiesAddedEventArgs e)
        => ActivitiesAdded?.Invoke(this, e);

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(DesktopMonitorHost));
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _isRunning = false;
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
        CancelPendingNetworkRecovery();
        _engine.SyncStateChanged -= OnEngineSyncStateChanged;
        _engine.RepositoryStatusChanged -= OnEngineRepositoryStatusChanged;
        _engine.ActivitiesAdded -= OnEngineActivitiesAdded;
        _engine.Dispose();
        _httpClient.Dispose();
    }
}