# Quote of the Day (QOTD) — клиент-серверное приложение

Курсовой проект: приложение для получения «цитаты дня» на основе протокола **QOTD (RFC 865)**.

## Состав решения

| Проект | Тип | Назначение |
|---|---|---|
| `QotdCommon` | Class Library (.NET 8) | Общая библиотека: модель `Quote`, работа с SQLite (`QuoteRepository`), константы протокола, TCP/UDP-клиент |
| `QotdServer` | Console App (.NET 8) | Сервер QOTD: TCP и UDP слушатели на порту 17, выдача цитат из SQLite |
| `QotdClient` | WinForms (.NET 8, Windows) | GUI-клиент: запрос цитаты по TCP или UDP, отображение результата |

## Протокол (строго по RFC 865)

- Порт: **17** (TCP и UDP).
- **TCP:** клиент устанавливает соединение. Сервер немедленно отправляет одну цитату, завершённую символами CRLF (`\r\n`), после чего закрывает соединение. Клиент ничего не должен отправлять (RFC 865 допускает отправку данных клиентом, но сервер их игнорирует).
- **UDP:** клиент отправляет пустую (или произвольную) датаграмму на порт 17. Сервер отвечает одной датаграммой с цитатой.
- Кодировка ответа: UTF-8.

## Требования

- Windows 10/11
- .NET SDK 8.0
- Visual Studio 2022 (или `dotnet` CLI)

## Сборка и запуск

```bash
# из корня решения
dotnet restore
dotnet build -c Release

# запуск сервера (нужны права администратора на порт 17 или см. ниже)
dotnet run --project QotdServer

# запуск клиента
dotnet run --project QotdClient
```

### Важно про порт 17

Порт 17 — привилегированный (< 1024). На Windows для его прослушивания **не требуются права администратора** (в отличие от Linux), но порт может быть занят службой Windows «QOTD» (Simple TCP/IP Services). Если порт занят — отключите службу:

```
# проверить, кто держит порт
netstat -ano | findstr :17

# отключить службу Simple TCP/IP Services (если включена)
Stop-Service -Name simptcp -ErrorAction SilentlyContinue
Set-Service  -Name simptcp -StartupType Disabled
```

Если менять порт нельзя/не хочется — в `QotdServer/Program.cs` порт задаётся константой `QotdProtocol.Port`; для отладки можно временно поставить 1017 (тогда поменяйте и в клиенте, либо вводите порт в UI).

## База данных

Файл `quotes.db` (SQLite) создаётся автоматически в рабочей директории сервера при первом запуске и заполняется стартовым набором цитат.

Схема:

```
CREATE TABLE quotes (
    id       INTEGER PRIMARY KEY AUTOINCREMENT,
    text     TEXT NOT NULL,
    author   TEXT NOT NULL,
    category TEXT
);
```

Добавить свои цитаты можно любым SQLite-клиентом (DB Browser for SQLite и т.п.).

## Структура ответа клиенту

Сервер возвращает строку в формате:

```
"Текст цитаты" — Автор
```

(завершается `\r\n` для TCP; для UDP — без обязательного CRLF, но сервер его добавляет для единообразия).

## Архитектура

```
┌─────────────────┐        TCP/UDP :17        ┌──────────────────┐
│  QotdClient     │ ────────────────────────► │  QotdServer      │
│  (WinForms)     │ ◄──────────────────────── │  (Console)       │
└─────────────────┘      одна цитата + CRLF    └────────┬─────────┘
                                                         │
                                                         ▼
                                                  ┌──────────────┐
                                                  │  quotes.db   │
                                                  │  (SQLite)    │
                                                  └──────────────┘
```

## Примечания для защиты курсовой

- Протокол реализован строго по RFC 865: одноразовый запрос-ответ, сервер закрывает соединение.
- TCP и UDP реализованы независимо (`TcpListener` / `UdpClient`), работают одновременно.
- Данные хранятся в SQLite, доступ через `Microsoft.Data.Sqlite` (лёгкая ADO.NET-обёртка, без EF).
- Клиент асинхронный (`async/await`), с таймаутом и обработкой ошибок.

</BDS:create_file>

<BDS:create_file fileName="QuoteOfTheDay/QuoteOfTheDay.sln">

Microsoft Visual Studio Solution File, Format Version 12.00

# Visual Studio Version 17

VisualStudioVersion = 17.0.31903.59
MinimumVisualStudioVersion = 10.0.40219.1
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "QotdCommon", "QotdCommon\QotdCommon.csproj", "{A1111111-1111-1111-1111-111111111111}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "QotdServer", "QotdServer\QotdServer.csproj", "{B2222222-2222-2222-2222-222222222222}"
EndProject
Project("{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}") = "QotdClient", "QotdClient\QotdClient.csproj", "{C3333333-3333-3333-3333-333333333333}"
EndProject
Global
GlobalSection(SolutionConfigurationPlatforms) = preSolution
Debug|Any CPU = Debug|Any CPU
Release|Any CPU = Release|Any CPU
EndGlobalSection
GlobalSection(ProjectConfigurationPlatforms) = postSolution
{A1111111-1111-1111-1111-111111111111}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
{A1111111-1111-1111-1111-111111111111}.Debug|Any CPU.Build.0 = Debug|Any CPU
{A1111111-1111-1111-1111-111111111111}.Release|Any CPU.ActiveCfg = Release|Any CPU
{A1111111-1111-1111-1111-111111111111}.Release|Any CPU.Build.0 = Release|Any CPU
{B2222222-2222-2222-2222-222222222222}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
{B2222222-2222-2222-2222-222222222222}.Debug|Any CPU.Build.0 = Debug|Any CPU
{B2222222-2222-2222-2222-222222222222}.Release|Any CPU.ActiveCfg = Release|Any CPU
{B2222222-2222-2222-2222-222222222222}.Release|Any CPU.Build.0 = Release|Any CPU
{C3333333-3333-3333-3333-333333333333}.Debug|Any CPU.ActiveCfg = Debug|Any CPU
{C3333333-3333-3333-3333-333333333333}.Debug|Any CPU.Build.0 = Debug|Any CPU
{C3333333-3333-3333-3333-333333333333}.Release|Any CPU.ActiveCfg = Release|Any CPU
{C3333333-3333-3333-3333-333333333333}.Release|Any CPU.Build.0 = Release|Any CPU
EndGlobalSection
GlobalSection(SolutionProperties) = preSolution
HideSolutionNode = FALSE
EndGlobalSection
EndGlobal

</BDS:create_file>

<BDS:create_file fileName="QuoteOfTheDay/Directory.Build.props">

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>

