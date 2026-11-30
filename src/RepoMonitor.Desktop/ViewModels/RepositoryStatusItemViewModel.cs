using System;
using System.Text;
using RepoMonitor.Core.Models;
using RepoMonitor.Desktop.Mvvm;

namespace RepoMonitor.Desktop.ViewModels;

public sealed class RepositoryStatusItemViewModel : ObservableObject
{
    private RepositoryStatus _status;
    private string? _statusMessage;
    private DateTimeOffset? _lastSyncedAt;
    private int? _rateLimitRemaining;
    private DateTimeOffset? _rateLimitResetAt;
    private bool _hasUnread;

    public RepositoryStatusItemViewModel(TrackedRepository repo)
    {
        ArgumentNullException.ThrowIfNull(repo);
        Id = repo.Id;
        Platform = repo.Platform;
        FullName = repo.FullName;
        ShortName = string.IsNullOrWhiteSpace(repo.ShortName) ? repo.FullName : repo.ShortName;
        UpdateFrom(repo);
    }

    public string Id { get; }
    public GitPlatform Platform { get; }
    public string FullName { get; }
    public string ShortName { get; }

    public RepositoryStatus Status { get => _status; private set { if (SetProperty(ref _status, value)) OnPropertyChanged(nameof(DiagnosticToolTip)); } }
    public string? StatusMessage { get => _statusMessage; private set { if (SetProperty(ref _statusMessage, value)) OnPropertyChanged(nameof(DiagnosticToolTip)); } }
    public DateTimeOffset? LastSyncedAt { get => _lastSyncedAt; private set { if (SetProperty(ref _lastSyncedAt, value)) OnPropertyChanged(nameof(DiagnosticToolTip)); } }
    public int? RateLimitRemaining { get => _rateLimitRemaining; private set { if (SetProperty(ref _rateLimitRemaining, value)) OnPropertyChanged(nameof(DiagnosticToolTip)); } }
    public DateTimeOffset? RateLimitResetAt { get => _rateLimitResetAt; private set { if (SetProperty(ref _rateLimitResetAt, value)) OnPropertyChanged(nameof(DiagnosticToolTip)); } }
    public bool HasUnread { get => _hasUnread; private set => SetProperty(ref _hasUnread, value); }

    public string DiagnosticToolTip
    {
        get
        {
            StringBuilder sb = new();
            sb.Append($"{Platform} • {FullName}\nСтатус: {Status}");
            if (!string.IsNullOrWhiteSpace(StatusMessage)) sb.Append($"\nПричина: {StatusMessage}");
            if (RateLimitRemaining.HasValue) sb.Append($"\nОстаток квоты API: {RateLimitRemaining.Value}");
            if (RateLimitResetAt.HasValue) sb.Append($"\nСброс квоты: {RateLimitResetAt.Value.ToLocalTime():dd.MM HH:mm:ss}");
            if (LastSyncedAt.HasValue) sb.Append($"\nПоследний опрос: {LastSyncedAt.Value.ToLocalTime():HH:mm:ss}");
            return sb.ToString();
        }
    }

    public void UpdateFrom(TrackedRepository repo)
    {
        ArgumentNullException.ThrowIfNull(repo);
        Status = repo.Status;
        StatusMessage = repo.StatusMessage;
        LastSyncedAt = repo.LastSyncedAt;
        RateLimitRemaining = repo.RateLimitRemaining;
        RateLimitResetAt = repo.RateLimitResetAt;
        HasUnread = repo.HasUnread;
    }
}
