using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.Mvvm;

namespace RepoMonitor.Desktop.ViewModels;

public sealed class WidgetViewModel : ObservableObject
{
    private readonly Func<Task>? _refreshHandler;
    private bool _isSyncing;
    private bool _isAlwaysOnTop;
    private bool _isPinned;
    private string _statusSummary = "Готов к мониторингу";
    private string? _lastErrorMessage;

    public WidgetViewModel(Func<Task>? refreshHandler = null)
    {
        _refreshHandler = refreshHandler;
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, onException: ex => LastErrorMessage = ex.Message);
        ToggleAlwaysOnTopCommand = new RelayCommand(() => IsAlwaysOnTop = !IsAlwaysOnTop);
        TogglePinnedCommand = new RelayCommand(() => IsPinned = !IsPinned);
        OpenSettingsCommand = new RelayCommand(() => SettingsRequested?.Invoke(this, EventArgs.Empty));
        HideToTrayCommand = new RelayCommand(() => HideToTrayRequested?.Invoke(this, EventArgs.Empty));
        OpenActivityCommand = new RelayCommand(OpenActivity, p => p is ActivityItem i && !string.IsNullOrWhiteSpace(i.Url));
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
        IsSyncing = true;
        LastErrorMessage = null;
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
            StatusSummary = "Ошибка синхронизации";
        }
        finally { IsSyncing = false; }
    }

    private void OpenActivity(object? parameter)
    {
        if (parameter is not ActivityItem item || !Uri.TryCreate(item.Url, UriKind.Absolute, out Uri? uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception ex) { LastErrorMessage = $"Ошибка открытия ссылки: {ex.Message}"; }
    }
}
