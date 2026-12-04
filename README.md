# RepoMonitor

Фоновый десктопный виджет для Windows (C# 12 / .NET 8 / WPF, чистый BCL без сторонних NuGet-пакетов). Отображает статусы репозиториев и единую ленту коммитов, Pull/Merge Requests и Issues из **GitHub**, **GitLab** и **Forgejo**.

## Возможности

- **Три платформы и три сценария мониторинга:** все репозитории аккаунта (с отслеживанием активности всех участников), конкретный закрытый репозиторий с токеном и публичный репозиторий без авторизации.
- **Экономия лимитов API:** условные HTTP-запросы (`ETag` / `If-None-Match`, обработка `304 Not Modified`) через `ConditionalHttpClient` и `ETagCache`.
- **Ограниченная память:** кольцевой буфер `BoundedRingBuffer<T>` (по умолчанию 50 записей на репозиторий, вставка $O(1)$) и дедупликация в `ActivityAggregator`.
- **Безопасность и отказоустойчивость:** шифрование токенов через Windows DPAPI (`ProtectedData`), атомарное сохранение `%APPDATA%\RepoMonitor\config.json` через `.tmp`, файловый логгер с ротацией и автовосстановление опроса по `NetworkChange`.
- **Интеграция с Windows:** системный трей (`NotifyIcon`), скрытие из `Alt + Tab` (`WS_EX_TOOLWINDOW`), режимы «Поверх всех окон» (`AlwaysOnTop`) и «Закрепить» (`Pin / Lock` на уровне WndProc), валидация схемы `http/https` перед открытием ссылок.

## Архитектура и структура решения

Решение объединено в корневом файле `RepoMonitor.sln` (0 внешних `<PackageReference>`):

- `src/RepoMonitor.Core` (`net8.0`) — доменные модели, `BoundedRingBuffer<T>`, `ETagCache`, `ConditionalHttpClient`, клиенты GitHub/GitLab/Forgejo, `ActivityAggregator`, `ConfigurationRepository`, `RepositoryMonitorEngine`.
- `src/RepoMonitor.Desktop` (`net8.0-windows`) — WPF-виджет (`WidgetWindow`, `SettingsWindow`), ручной MVVM (`ObservableObject`, `RelayCommand`, `AsyncRelayCommand`), `DesktopMonitorHost`, `SystemTrayController`, Win32 Interop и `WindowsDpapiSecretProtector`.
- `src/RepoMonitor.Cli` (`net8.0`) — консольная утилита для диагностики и отладки клиентов API.
- `src/Sandbox.Memory` (`net8.0`) — учебный стенд для замеров памяти (`Span<T>`, `ReadOnlySpan<char>`).
- `reports/` — ежедневные технические отчёты по практике (`2026-11-23.md` — `2026-12-04.md`).

## Сборка и публикация из исходного кода

Требования: Windows 10/11 (x64) и [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/artem21110721/RepoMonitor.git
cd RepoMonitor

# Сборка всего решения в Release без обращения к внешним источникам пакетов
dotnet build RepoMonitor.sln -c Release --no-restore

# Публикация автономной релизной сборки под Windows x64
dotnet publish src/RepoMonitor.Desktop/RepoMonitor.Desktop.csproj -c Release -r win-x64

# Запуск собранного приложения
.\src\RepoMonitor.Desktop\bin\Release\net8.0-windows\win-x64\publish\RepoMonitor.Desktop.exe
```

## Минимальные права доступа (Scopes) для токенов

| Платформа | Сценарий 1 (репозитории аккаунта) | Сценарий 2 (закрытый репозиторий) | Сценарий 3 (публичный репозиторий) |
| :--- | :--- | :--- | :--- |
| **GitHub** (Classic PAT / Fine-grained) | `repo` (или Fine-grained: `Contents: Read`, `Pull requests: Read`, `Issues: Read`, `Metadata: Read`) | `repo` (или Fine-grained на выбранный репозиторий с правами `Read`) | Токен не требуется |
| **GitLab** (Personal Access Token) | `read_api` | `read_api` | Токен не требуется |
| **Forgejo / Codeberg** (Access Token) | `read:repository`, `read:issue`, `read:user` | `read:repository`, `read:issue` | Токен не требуется |

## Интерфейс

### Окно виджета
![Окно виджета](docs/screenshots/widget.png)

### Контекстное меню в системном трее
![Контекстное меню трея](docs/screenshots/tray-menu.png)

### Настройка источников мониторинга
![Окно настроек](docs/screenshots/settings.png)
