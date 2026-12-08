# Настройка подключения к PostgreSQL

API читает строку подключения из `ConnectionStrings:DefaultConnection`. Файлы `appsettings.json` игнорируются Git в этом проекте, поэтому локальный конфиг нельзя получить вместе с исходниками. Для локальной разработки храните строку в User Secrets.

Из каталога `WEB_453502_OGIENKO.API` выполните:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=candy_shop;Username=postgres;Password=ВАШ_ПАРОЛЬ"
```

Замените `candy_shop`, пользователя и пароль на значения вашей PostgreSQL установки. Для новой базы выполните PostgreSQL-скрипт `schema.sql` перед запуском API. Для существующей базы, созданной миграциями EF Core, таблицы и данные сохраняются: API подключается к ним напрямую через Npgsql и больше не запускает миграции.

Автоматический перенос структуры базы при изменении моделей не выполняется. Изменения схемы нужно добавлять отдельными SQL-скриптами и применять до запуска новой версии приложения.

Вместо User Secrets можно передать переменную окружения `ConnectionStrings__DefaultConnection` до запуска API. Отсутствующая строка теперь приводит к понятной ошибке при старте.

Redis для разработки необязателен: если `ConnectionStrings:Redis` не задан, API использует кэш в памяти. Если Redis настроен, приложение продолжает использовать его.

## Локальная JWT-аутентификация

UI и API используют локальные учётные записи PostgreSQL. API предоставляет регистрацию, вход, обновление refresh-токена и выход на маршрутах `/api/auth/register`, `/api/auth/login`, `/api/auth/refresh` и `/api/auth/logout`. Ключ подписи JWT хранится в User Secrets или переменной окружения. Из каталога `WEB_453502_OGIENKO.API` создайте случайный ключ совместимым с Windows PowerShell способом:

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 48
$rng.GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
$rng.Dispose()
dotnet user-secrets set "Jwt:SigningKey" $jwtKey
```

Пароль хранится как хеш ASP.NET Core Identity PasswordHasher (PBKDF2), access JWT действует 10 минут, refresh-токен — 30 дней и при обновлении заменяется новым. Refresh-токены хранятся в БД только в виде SHA-256-хеша. Выход отзывает все refresh-токены пользователя и повышает версию токена, из-за чего ранее выданные access JWT больше не проходят проверку.

При старте API добавляет недостающие столбцы `password_hash`, `token_version` и таблицу `auth_refresh_token` без удаления данных. Для новой базы эти объекты также включены в `schema.sql`. Старый внешний идентификатор пользователя переименовывается в `auth_subject`; прежние записи сохраняются. У старых учётных записей пароль не переносится, потому что его не было в PostgreSQL: задайте им локальный пароль через панель администрирования.

Для первого администратора сначала зарегистрируйте обычную учётную запись, затем один раз назначьте ей роль в PostgreSQL, подставив её email:

```sql
BEGIN;
DELETE FROM user_role
WHERE user_id = (SELECT id FROM app_user WHERE lower(email) = lower('admin@example.com'));
INSERT INTO user_role(user_id, role_id)
SELECT u.id, r.id
FROM app_user u CROSS JOIN app_role r
WHERE lower(u.email) = lower('admin@example.com') AND r.name = 'Administrator';
UPDATE app_user SET token_version = token_version + 1
WHERE lower(email) = lower('admin@example.com');
COMMIT;
```
