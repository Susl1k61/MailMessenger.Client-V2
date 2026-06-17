# MailMessenger.Client

Кроссплатформенный мессенджер на **.NET MAUI**, который использует почту Яндекса (SMTP/IMAP) как транспорт для обмена сообщениями. Приложение реализует протокол **Mailgram** — JSON-сообщения в теле письма с служебными заголовками `X-Mailgram-*`.

## Возможности

- Вход по email и **паролю приложения** Яндекс ID
- Отправка и приём сообщений через `smtp.yandex.ru` / `imap.yandex.ru`
- Локальное хранение контактов, истории чатов и вложений (SQLite)
- Список контактов с непрочитанными, закреплением и аватарами
- Настройка обоев чата и внешнего вида
- Поддержка платформ: **Windows**, **Android**, **iOS**, **macOS (Mac Catalyst)**

## Требования

| Компонент | Версия |
|-----------|--------|
| .NET SDK | 10.0+ |
| .NET MAUI workload | `maui`, `maui-windows` (для Windows) |
| Аккаунт | Яндекс.Почта с [паролем приложения](https://id.yandex.ru/security/app-passwords) |

Установка MAUI workload:

```bash
dotnet workload install maui
dotnet workload install maui-windows   # только для сборки под Windows
```

## Быстрый старт

### Windows (скрипт)

```bat
build_windows.bat
```

Скрипт восстанавливает пакеты, публикует self-contained сборку в `publish\windows\` и создаёт `Launch_MailMessenger.bat`.

### Ручной запуск (разработка)

```bash
dotnet restore MailMessenger.Client.sln
dotnet build MailMessenger.Client.csproj -f net10.0-windows10.0.19041.0
dotnet run --project MailMessenger.Client.csproj -f net10.0-windows10.0.19041.0
```

Для Android / iOS / Mac Catalyst укажите соответствующий target framework из `.csproj`.

## Структура проекта

```
MailMessenger.Client/
├── Models/              # Contact, ChatMessage, MailgramPayload и др.
├── Services/
│   ├── MailService.cs       # SMTP/IMAP, отправка и приём Mailgram
│   ├── MailgramParser.cs    # Разбор входящих писем
│   ├── LocalDb.cs           # SQLite-хранилище
│   └── SecureCredentialStore.cs
├── ViewModels/          # Login, Contacts, Chat (MVVM + CommunityToolkit)
├── Views/               # XAML-страницы
├── Converters/          # Конвертеры для UI
└── Platforms/           # Платформенный код

MailMessenger.Client.Tests/
├── Services/            # Тесты парсера, ошибок, БД
└── Converters/          # Тесты конвертеров
```

## Протокол Mailgram

Исходящие и входящие сообщения — обычные email с темой `mg` и заголовками:

| Заголовок | Значение |
|-----------|----------|
| `X-Mailgram-Protocol` | `1` |
| `X-Mailgram-Id` | UUID сообщения |
| `X-Mailgram-Type` | `message` |

Тело письма (plain text) — JSON:

```json
{
  "type": "message",
  "id": "uuid",
  "text": "Текст сообщения",
  "timestamp": "2025-06-17T12:30:00Z"
}
```

Парсинг выполняет `MailgramParser.TryParseIncoming`.

## Конфигурация серверов

Параметры заданы в `Constants.cs`:

- **SMTP:** `smtp.yandex.ru:465` (SSL)
- **IMAP:** `imap.yandex.ru:993` (SSL)

## Тестирование

Юнит-тесты покрывают ключевую бизнес-логику без сетевых вызовов:

- `MailgramParser` — распознавание и разбор Mailgram-писем
- `MailErrorMessages` — пользовательские сообщения об ошибках
- `LocalDb` — CRUD контактов, сообщений, вложений, UID
- `Converters` — форматирование UI (время, непрочитанные, строки)

Тестовый проект `MailMessenger.Client.Tests` собирается на **.NET 9** и компилирует тестируемые исходники напрямую, поэтому для запуска тестов достаточно .NET 9 SDK. Сборка основного MAUI-приложения по-прежнему требует **.NET 10 SDK**.

Запуск:

```bash
dotnet test MailMessenger.Client.Tests/MailMessenger.Client.Tests.csproj
```

## Зависимости

- [MailKit](https://github.com/jstedfast/MailKit) — SMTP/IMAP
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) — MVVM
- [sqlite-net-pcl](https://github.com/praeclarum/sqlite-net) — локальная БД

## Безопасность

- Пароль приложения сохраняется через `SecureCredentialStore` (SecureStorage на поддерживаемых платформах)
- Для входа требуется пароль приложения, а не основной пароль от аккаунта
- Не коммитьте учётные данные и файлы `.env`

## Лицензия

См. репозиторий проекта.
