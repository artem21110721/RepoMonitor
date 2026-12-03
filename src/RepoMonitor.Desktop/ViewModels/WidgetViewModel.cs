using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using RepoMonitor.Core.Models;
using RepoMonitor.Core.Services;
using RepoMonitor.Desktop.Mvvm;
using RepoMonitor.Desktop.Services;

namespace RepoMonitor.Desktop.ViewModels;

public sealed class WidgetViewModel : ObservableObject, IDisposable
{
    private const int MaxVisibleActivities = 60;

    private readonly DesktopMonitorHost? _monitorHost;
    private readonly Dispatcher? _dispatcher;
    private readonly Func<Task>? _refreshHandler;

    private bool _isSyncing;
    private bool _isAlwaysOnTop;
    private bool _isPinned;
    private string _statusSummary = "Готов к мониторингу";
    private string? _lastErrorMessage;
    private string? _lastErrorToolTip;
    private DateTimeOffset? _lastUpdatedAt;
    private bool _disposed;

    public WidgetViewModel(Func<Task>? refreshHandler = null)
        : this(monitorHost: null, dispatcher: Application.Current?.Dispatcher, refreshHandler: refreshHandler)
    {
    }

    public WidgetViewModel(DesktopMonitorHost? monitorHost, Dispatcher? dispatcher = null, Func<Task>? refreshHandler = null)
    {
        _monitorHost = monitorHost;
        _dispatcher = dispatcher ?? Application.Current?.Dispatcher;
        _refreshHandler = refreshHandler;

        RefreshCommand = new AsyncRelayCommand(RefreshAsync, onException: ex =>
        {
            LastErrorMessage = ex.Message;
            LastErrorToolTip = ex.Message;
        });
        ToggleAlwaysOnTopCommand = new RelayCommand(() => IsAlwaysOnTop = !IsAlwaysOnTop);
        TogglePinnedCommand = new RelayCommand(() => IsPinned = !IsPinned);
        OpenSettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        HideToTrayCommand = new RelayCommand(() => HideToTrayRequested?.Invoke(this, EventArgs.Empty));
        OpenActivityCommand = new RelayCommand(OpenActivity, p => p is ActivityItem i && !string.IsNullOrWhiteSpace(i.Url));

        if (_monitorHost is not null)
        {
            _monitorHost.SyncStateChanged += OnHostSyncStateChanged;
            _monitorHost.RepositoryStatusChanged += OnHostRepositoryStatusChanged;
            _monitorHost.ActivitiesAdded += OnHostActivitiesAdded;
            _monitorHost.ConfigurationApplied += OnHostConfigurationApplied;
        }
    }

    public event EventHandler? SettingsRequested;
    public event EventHandler? HideToTrayRequested;

    public ObservableCollection<RepositoryStatusItemViewModel> Repositories { get; } = new();
    public ObservableCollection<ActivityItem> Activities { get; } = new();

    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand ToggleAlwaysOnTopCommand { get; }
    public RelayCommand TogglePinnedCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand HideToTrayCommand { get; }
    public RelayCommand OpenActivityCommand { get; }

    public bool IsSyncing { get => _isSyncing; private set => SetProperty(ref _isSyncing, value); }
    public bool IsAlwaysOnTop { get => _isAlwaysOnTop; set => SetProperty(ref _isAlwaysOnTop, value); }
    public bool IsPinned { get => _isPinned; set => SetProperty(ref _isPinned, value); }
    public string StatusSummary { get => _statusSummary; private set => SetProperty(ref _statusSummary, value); }
    public string? LastErrorMessage { get => _lastErrorMessage; private set => SetProperty(ref _lastErrorMessage, value); }
    public string? LastErrorToolTip { get => _lastErrorToolTip; private set => SetProperty(ref _lastErrorToolTip, value); }

    public void SyncFromHost()
    {
        if (_monitorHost is null)
        {
            return;
        }

        RunOnUiThread(() =>
        {
            IReadOnlyList<TrackedRepository> repos = _monitorHost.GetRepositories();
            IReadOnlyList<ActivityItem> activities = _monitorHost.GetActivities();
            int configuredSourcesCount = _monitorHost.CurrentConfig.Sources?.Count ?? 0;

            ReconcileRepositories(repos);
            ReconcileActivities(activities, repos);
            UpdateStatusText(configuredSourcesCount);
        });
    }

    public void LoadPreviewData()
    {
        Repositories.Clear();
        Activities.Clear();
        DateTimeOffset now = DateTimeOffset.Now;

        Repositories.Add(new RepositoryStatusItemViewModel(new TrackedRepository { Id = "gh:runtime", Platform = GitPlatform.GitHub, FullName = "dotnet/runtime", ShortName = "runtime", Status = RepositoryStatus.Active, LastSyncedAt = now.AddMinutes(-1), RateLimitRemaining = 58 }));
        Repositories.Add(new RepositoryStatusItemViewModel(new TrackedRepository { Id = "gl:gitlab", Platform = GitPlatform.GitLab, FullName = "gitlab-org/gitlab", ShortName = "gitlab", Status = RepositoryStatus.Updated, StatusMessage = "Новые события", LastSyncedAt = now.AddMinutes(-2), HasUnread = true }));
        Repositories.Add(new RepositoryStatusItemViewModel(new TrackedRepository { Id = "fg:forgejo", Platform = GitPlatform.Forgejo, FullName = "forgejo/forgejo", ShortName = "forgejo", Status = RepositoryStatus.RateLimited, StatusMessage = "Превышена квота API", LastSyncedAt = now.AddMinutes(-5), RateLimitRemaining = 0, RateLimitResetAt = now.AddMinutes(14) }));

        Activities.Add(new ActivityItem { Platform = GitPlatform.GitHub, RepositoryFullName = "dotnet/runtime", RepositoryShortName = "runtime", Type = ActivityType.Commit, ExternalId = "a1b2c3d", Author = "stephentoub", Title = "Optimize Span<T> slicing path in HTTP header parser", Timestamp = now.AddMinutes(-4), Url = "https://github.com/dotnet/runtime" });
        Activities.Add(new ActivityItem { Platform = GitPlatform.GitLab, RepositoryFullName = "gitlab-org/gitlab", RepositoryShortName = "gitlab", Type = ActivityType.PullRequest, ExternalId = "mr-4821", Author = "dev-maintainer", Title = "Add ETag conditional caching for project events endpoint", Timestamp = now.AddMinutes(-17), Url = "https://gitlab.com/gitlab-org/gitlab" });
        Activities.Add(new ActivityItem { Platform = GitPlatform.Forgejo, RepositoryFullName = "forgejo/forgejo", RepositoryShortName = "forgejo", Type = ActivityType.Issue, ExternalId = "issue-912", Author = "contributor", Title = "Clarify pull_request field separation in /api/v1/repos/issues", Timestamp = now.AddMinutes(-38), Url = "https://codeberg.org/forgejo/forgejo" });

        StatusSummary = $"Репозиториев: {Repositories.Count} • Событий: {Activities.Count}";
    }

    private async Task RefreshAsync()
    {
        if (_monitorHost is not null)
        {
            LastErrorMessage = null;
            LastErrorToolTip = null;
            try
            {
                await _monitorHost.TriggerRefreshAsync();
                SyncFromHost();
            }
            catch (Exception ex)
            {
                LastErrorMessage = ex.Message;
                LastErrorToolTip = ex.Message;
                StatusSummary = "Ошибка синхронизации";
            }

            return;
        }

        IsSyncing = true;
        LastErrorMessage = null;
        LastErrorToolTip = null;
        StatusSummary = "Синхронизация...";
        try
        {
            if (_refreshHandler is not null) await _refreshHandler();
            else await Task.Delay(350);
            StatusSummary = $"Обновлено в {DateTime.Now:HH:mm:ss} • Событий: {Activities.Count}";
        }
        catch (Exception ex)
        {
            LastErrorMessage = ex.Message;
            LastErrorToolTip = ex.Message;
            StatusSummary = "Ошибка синхронизации";
        }
        finally { IsSyncing = false; }
    }

    private void OnHostSyncStateChanged(object? sender, bool isSyncing)
    {
        RunOnUiThread(() =>
        {
            IsSyncing = isSyncing;
            if (isSyncing)
            {
                StatusSummary = "Синхронизация...";
                return;
            }

            _lastUpdatedAt = DateTimeOffset.Now;
            SyncFromHost();
        });
    }

    private void OnHostRepositoryStatusChanged(object? sender, RepositoryStatusChangedEventArgs e)
        => SyncFromHost();

    private void OnHostActivitiesAdded(object? sender, ActivitiesAddedEventArgs e)
        => SyncFromHost();

    private void OnHostConfigurationApplied(object? sender, EventArgs e)
        => SyncFromHost();

    private void ReconcileRepositories(IReadOnlyList<TrackedRepository> freshRepos)
    {
        HashSet<string> activeIds = freshRepos.Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        for (int i = Repositories.Count - 1; i >= 0; i--)
        {
            if (!activeIds.Contains(Repositories[i].Id))
            {
                Repositories.RemoveAt(i);
            }
        }

        Dictionary<string, RepositoryStatusItemViewModel> existingMap = Repositories
            .ToDictionary(r => r.Id, StringComparer.OrdinalIgnoreCase);

        foreach (TrackedRepository repo in freshRepos.OrderBy(r => r.Platform).ThenBy(r => r.ShortName, StringComparer.OrdinalIgnoreCase))
        {
            if (existingMap.TryGetValue(repo.Id, out RepositoryStatusItemViewModel? vm))
            {
                vm.UpdateFrom(repo);
            }
            else
            {
                Repositories.Add(new RepositoryStatusItemViewModel(repo));
            }
        }
    }

    private void ReconcileActivities(IReadOnlyList<ActivityItem> allActivities, IReadOnlyList<TrackedRepository> activeRepos)
    {
        HashSet<string> activeKeys = activeRepos
            .Select(r => $"{r.Platform}:{r.FullName}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        List<ActivityItem> visible = allActivities
            .Where(a => activeKeys.Contains($"{a.Platform}:{a.RepositoryFullName}"))
            .Take(MaxVisibleActivities)
            .ToList();

        if (Activities.Count == visible.Count && Activities.SequenceEqual(visible))
        {
            return;
        }

        Activities.Clear();
        foreach (ActivityItem item in visible)
        {
            Activities.Add(item);
        }
    }

    private void UpdateStatusText(int configuredSourcesCount)
    {
        List<RepositoryStatusItemViewModel> errorRepos = Repositories
            .Where(r => r.Status is RepositoryStatus.Unauthorized
                or RepositoryStatus.RateLimited
                or RepositoryStatus.NotFound
                or RepositoryStatus.NetworkError)
            .ToList();

        if (errorRepos.Count == 0)
        {
            LastErrorMessage = null;
            LastErrorToolTip = null;
        }
        else
        {
            RepositoryStatusItemViewModel primary = errorRepos[0];
            string extraCount = errorRepos.Count > 1 ? $" (+{errorRepos.Count - 1})" : string.Empty;
            LastErrorMessage = $"{FormatShortError(primary)}{extraCount}";
            LastErrorToolTip = string.Join(
                Environment.NewLine + Environment.NewLine,
                errorRepos.Select(r => string.IsNullOrWhiteSpace(r.DiagnosticToolTip)
                    ? $"{r.ShortName}: {r.StatusMessage ?? r.Status.ToString()}"
                    : r.DiagnosticToolTip));
        }

        if (IsSyncing)
        {
            StatusSummary = "Синхронизация...";
            return;
        }

        if (configuredSourcesCount == 0)
        {
            StatusSummary = "Нет источников — откройте ⚙";
            return;
        }

        string timePart = _lastUpdatedAt.HasValue
            ? $"Обновлено {_lastUpdatedAt.Value.ToLocalTime():HH:mm:ss} • "
            : string.Empty;

        StatusSummary = $"{timePart}Репо: {Repositories.Count} • Событий: {Activities.Count}";
    }

    private static string FormatShortError(RepositoryStatusItemViewModel repo)
    {
        return repo.Status switch
        {
            RepositoryStatus.NetworkError => $"{repo.ShortName}: нет сети / таймаут",
            RepositoryStatus.RateLimited => $"{repo.ShortName}: лимит API (добавьте токен в ⚙)",
            RepositoryStatus.Unauthorized => $"{repo.ShortName}: ошибка токена (проверьте ⚙)",
            RepositoryStatus.NotFound => $"{repo.ShortName}: не найден (404)",
            _ => $"{repo.ShortName}: {repo.StatusMessage ?? repo.Status.ToString()}"
        };
    }

    private void RunOnUiThread(Action action)
    {
        if (_dispatcher is null || _dispatcher.CheckAccess())
        {
            action();
            return;
        }

        _dispatcher.BeginInvoke(action);
    }

    private void OpenActivity(object? parameter)
    {
        if (parameter is not ActivityItem item || !Uri.TryCreate(item.Url, UriKind.Absolute, out Uri? uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex)
        {
            LastErrorMessage = $"Ошибка открытия ссылки: {ex.Message}";
            LastErrorToolTip = ex.Message;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_monitorHost is not null)
        {
            _monitorHost.SyncStateChanged -= OnHostSyncStateChanged;
            _monitorHost.RepositoryStatusChanged -= OnHostRepositoryStatusChanged;
            _monitorHost.ActivitiesAdded -= OnHostActivitiesAdded;
            _monitorHost.ConfigurationApplied -= OnHostConfigurationApplied;
        }
    }
}