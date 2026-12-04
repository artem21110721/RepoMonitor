# RepoMonitor

Небольшой десктопный виджет для Windows на C# (.NET 8, WPF). Показывает свежие коммиты, Pull/Merge Requests и Issues из репозиториев на GitHub, GitLab и Forgejo.

## Что умеет

- Следит за публичными и приватными репозиториями на GitHub, GitLab и Forgejo (можно добавить как отдельные репозитории, так и весь аккаунт).
- Экономит лимиты API: запоминает `ETag` и не скачивает данные повторно, если ничего не менялось (`304 Not Modified`).
- Держит потребление памяти под контролем: хранит ограниченное число последних событий по каждому репозиторию и убирает дубли.
- Хранит настройки в `%APPDATA%\RepoMonitor\config.json` — токены шифруются через Windows DPAPI, а файл сохраняется через временный `.tmp`, чтобы не побился.
- Сам перезапускает обновление после обрыва и возврата интернета; короткий статус ошибки показывает в интерфейсе, а детали — в подсказке при наведении.
- Выполнен в тёмной теме, умеет закрепляться поверх окон (`AlwaysOnTop`) и запоминает своё положение на экране.

## Структура проекта

Все проекты объединены в корневом файле `RepoMonitor.sln`:

- `src/RepoMonitor.Core` — основная логика: модели, запросы к API, `ETag`-кэш, сборщик событий и конфиг.
- `src/RepoMonitor.Desktop` — WPF-виджет, окно настроек и тёмная тема.
- `src/RepoMonitor.Cli` — консольная утилита для проверки и отладки.
- `src/Sandbox.Memory` — песочница для замеров памяти.
- `tests/RepoMonitor.Tests` — юнит-тесты ядра на xUnit.
- `reports/` — ежедневные отчёты по практике.

## Требования

- Windows 10 / 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Сборка, тесты и запуск

```powershell
git clone https://github.com/artem21110721/RepoMonitor.git
cd RepoMonitor

# Сборка решения в Release
dotnet build RepoMonitor.sln -c Release

# Запуск тестов (17 тестов в RepoMonitor.Tests)
dotnet test RepoMonitor.sln -c Release --no-build --verbosity normal

# Запуск виджета
dotnet run --project src/RepoMonitor.Desktop/RepoMonitor.Desktop.csproj -c Release
```
