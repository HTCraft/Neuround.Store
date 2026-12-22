# HunChess Neuround.Store

Backend-решение для проекта HunChess. Решение содержит API для регистрации и аутентификации пользователей, а также отдельный веб-проект административного интерфейса.

## Состав решения

| Проект | Назначение |
|---|---|
| `Neuround.Store.Api` | ASP.NET Core Web API: регистрация, подтверждение email, аутентификация, токены и операции с собственной учётной записью |
| `Neuround.Store.Tests` | Автоматические интеграционные тесты API |
| `Neuround.Store.Web` | Отдельное ASP.NET Core MVC веб-приложение, взаимодействующее с API по HTTP |

## Технологии

- .NET 10 / C#
- ASP.NET Core Web API и MVC
- Microsoft SQL Server
- Entity Framework Core 10 / Microsoft.EntityFrameworkCore.SqlServer
- JWT Bearer authentication
- Swagger / Swashbuckle
- xUnit
- Bootstrap 5 и AdminLTE 4 в веб-интерфейсе

## Возможности Neuround.Store.Api

- Регистрация пользователя по email.
- Подтверждение email одноразовым кодом.
- Повторная отправка кода подтверждения.
- Вход по email и паролю.
- JWT access token и refresh token.
- Ротация refresh token и обнаружение повторного использования старого токена.
- Поддержка нескольких независимых пользовательских сессий.
- Завершение текущей сессии.
- Получение профиля текущего пользователя.
- Изменение имени пользователя и пароля.
- Проверка доступности API и Microsoft SQL Server.
- Ограничение частоты запросов и временная блокировка входа после серии неверных паролей.

Подробное описание контрактов, правил безопасности и endpoint-ов находится в документе [`Neuround.Store.Api — техническое описание`](Neuround.Store.Api/Neuround.Store.Api.Description.md).

## Структура репозитория

```text
Neuround.Store/
├── Neuround.Store.Api/
│   └── ...
├── Neuround.Store.Tests/
│   └── ...
├── Neuround.Store.Web/
│   └── ...
├── Neuround.Store.slnx
└── README.md
```

Внутренняя структура каталогов проектов может меняться по мере развития решения.

## Требования для разработки

- .NET SDK 10.0 или совместимая более новая версия SDK с поддержкой `net10.0`.
- Microsoft SQL Server.
- Visual Studio 2022 с компонентами ASP.NET и .NET 10 либо другая совместимая среда разработки.

## Настройка локальной среды

1. Клонируйте репозиторий.
2. Установите .NET SDK 10 и Microsoft SQL Server.
3. Создайте локальную базу данных для API и отдельную базу данных для тестов.
4. Настройте строку подключения и остальные секреты через .NET User Secrets или переменные окружения.
5. Примените миграции Entity Framework Core согласно принятому в проекте процессу.
6. Соберите решение и запустите тесты.

Пример инициализации User Secrets для API:

```powershell
dotnet user-secrets init --project Neuround.Store.Api/Neuround.Store.Api.csproj
```

Не помещайте реальные строки подключения, пароли, SMTP-учётные данные или JWT signing key в репозиторий.

## Сборка и тестирование

Все команды выполняются из корневого каталога решения.

Сборка:

```powershell
dotnet build Neuround.Store.slnx
```

Полный запуск тестов:

```powershell
dotnet test Neuround.Store.slnx
```

Только тестовый проект:

```powershell
dotnet test Neuround.Store.Tests/Neuround.Store.Tests.csproj
```

## Запуск API

```powershell
dotnet run --project Neuround.Store.Api/Neuround.Store.Api.csproj
```

В локальной конфигурации разработки API ранее запускался на `http://localhost:5270`. Фактический адрес зависит от профиля запуска.

После запуска Swagger UI обычно доступен по адресу:

```text
http://localhost:5270/swagger
```

OpenAPI JSON:

```text
http://localhost:5270/swagger/v1/swagger.json
```

Health endpoints:

```text
GET /api/v1/health
GET /api/v1/database/health
```

## Основные маршруты API

| Метод | Маршрут | Описание |
|---|---|---|
| GET | `/api/v1/health` | Состояние API |
| GET | `/api/v1/database/health` | Состояние подключения к БД |
| POST | `/api/v1/auth/register` | Регистрация |
| POST | `/api/v1/auth/verify-email` | Подтверждение email |
| POST | `/api/v1/auth/resend-code` | Повторная отправка кода |
| POST | `/api/v1/auth/login` | Вход |
| POST | `/api/v1/auth/refresh` | Обновление токенов |
| POST | `/api/v1/auth/logout` | Выход |
| GET | `/api/v1/account/me` | Профиль текущего пользователя |
| PUT | `/api/v1/account/username` | Изменение имени пользователя |
| PUT | `/api/v1/account/password` | Изменение пароля |

Защищённые операции требуют JWT access token в заголовке `Authorization: Bearer`.

## Важные замечания

- До подтверждения email вход пользователя запрещён.
- Код подтверждения email действует 30 минут.
- Refresh token действует 7 дней и ротируется при обновлении.
- Logout отзывает текущую сессию; смена пароля отзывает все активные сессии пользователя.
- После пяти последовательных неверных паролей вход блокируется на 15 минут.
- При превышении лимитов запросов API возвращает `429 Too Many Requests` и `Retry-After`.
- Наличие `Neuround.Store.Web` не означает, что API уже предоставляет административные операции над произвольными пользователями. Такие операции требуют отдельного API-контракта и серверной авторизации.

## Документация

- [`Neuround.Store.Api/Neuround.Store.Api.Description.md`](Neuround.Store.Api/Neuround.Store.Api.Description.md) — назначение API, endpoint-ы, правила регистрации и аутентификации, безопасность, БД, тестирование и запуск.

## Статус

Решение находится в разработке. Перед релизом следует выполнять актуальную сборку, полный набор тестов и отдельную проверку production-конфигурации.
