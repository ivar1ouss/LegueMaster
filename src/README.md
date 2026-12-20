# Исходный код LeagueMaster

## Требования к учебному ПК

- Windows 10 или новее.
- .NET SDK 10.0 (LTS), версия не ниже 10.0.100. Версия закреплена в `global.json`, допускается более новая сборка SDK 10.0.
- Microsoft SQL Server (подойдёт LocalDB, Express или Developer).

Проверить установленный SDK: `dotnet --list-sdks`.

## Структура решения

| Проект | Назначение |
| --- | --- |
| `LeagueMaster.Core` | Модели, контракты репозиториев, прикладные сервисы и бизнес-правила |
| `LeagueMaster.Data` | Доступ к SQL Server через ADO.NET и Microsoft.Data.SqlClient 7.1.2 |
| `LeagueMaster.App` | WPF-интерфейс (net10.0-windows) |

Зависимости направлены так: `App` → `Core`, `App` → `Data` → `Core`.

## Подключение к базе

Строка подключения читается из переменной окружения `LEAGUEMASTER_CONNECTION`. Пример значения находится в `connection.example.txt`. Пароли и реальные строки подключения в репозиторий не добавляются.

В PowerShell для текущего сеанса:

```powershell
$env:LEAGUEMASTER_CONNECTION = "Server=localhost;Database=LeagueMaster;Integrated Security=True;TrustServerCertificate=True;Encrypt=False"
```

## Сборка и запуск

```powershell
cd src
dotnet build LeagueMaster.slnx
dotnet run --project LeagueMaster.App
```
