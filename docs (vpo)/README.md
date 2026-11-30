# WEB_453502_OGIENKO — Магазин мармелада

## 1. Название, назначение, целевые пользователи

**Название:** WEB_453502_OGIENKO — учебный веб-проект интернет-магазина мармелада.

**Назначение:**
- Предоставление каталога мармелада с фильтрацией по категориям, AJAX-пагинацией и кэшированием.
- Управление каталогом (CRUD) для администратора: создание, редактирование, удаление товаров с загрузкой изображений.
- Корзина покупок (на основе сессий).
- Демонстрация архитектуры «клиент-сервер» с разделением на API и UI.

**Целевые пользователи:**
- **Гость** — просматривает каталог, может добавлять товары в корзину (при авторизации).
- **Администратор (роль `POWER-USER` в Keycloak)** — управляет товарами через админ-панель.
- **Зарегистрированный пользователь** — регистрируется через форму, авторизуется через Keycloak, пользуется корзиной.

---

## 2. Стек технологий

- **Язык:** C# 13 / .NET 10
- **Backend API:** ASP.NET Core Web API (Controllers + Minimal API), MediatR, FluentValidation
- **Frontend UI:** ASP.NET Core MVC + Razor Views, View Components, Tag Helpers, Bootstrap 5, Bootstrap Icons, jQuery, jQuery Validation
- **ORM:** Entity Framework Core 10
- **СУБД:** PostgreSQL (Npgsql provider)
- **Кэширование:** Redis + `HybridCache` (API)
- **Аутентификация:** Keycloak (OpenID Connect / JWT Bearer, OAuth 2.0 Client Credentials + Authorization Code)
- **Валидация:** FluentValidation
- **Паттерны:** CQRS (через MediatR), Repository/Service, Endpoint-модульность (`IEndpoint`)
- **Вспомогательное:** `IHttpContextAccessor`, `IWebHostEnvironment`, статические файлы (`wwwroot`), `ISession` для корзины.

---

## 3. Архитектура: схема основных компонентов и связей

Проект разделён на **три сборки**, связанные строго в одну сторону (`UI → API → Domain`, `UI → Domain`):

┌─────────────────────────────────────────────────────────────┐
│                    WEB_453502_OGIENKO.UI                    │
│   Razor-представления, контроллеры MVC, View Components,    │
│   TagHelpers (Pager), сервисы-обёртки над API (HttpClient), │
│   SessionCart (корзина в сессии), Keycloak-аутентификация   │
└───────────────────────────┬─────────────────────────────────┘
                            │ HTTP/JSON, JWT Bearer
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                   WEB_453502_OGIENKO.API                    │
│   Controllers (CategoriesController), Features (Minimal API │
│   endpoints), Use_Cases (MediatR), DbInitializer,           │
│   AppDbContext, JWT-валидация, HybridCache, Redis           │
└───────────────────────────┬─────────────────────────────────┘
                            │ EF Core
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                 WEB_453502_OGIENKO.Domain                   │
│   Entities (GummiCandy, GummiCategory, Cart, CartItem),     │
│   Models (ListModel<T>, ResponseData<T>)                    │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
                    ┌───────────────┐
                    │  PostgreSQL   │
                    └───────────────┘
                            ▲
                            │ OIDC / OAuth2
                    ┌───────────────┐
                    │   Keycloak    │
                    └───────────────┘

**Схема потоков данных для типичного запроса (AJAX-фильтрация каталога):**

Browser (AJAX) → UI.GummiCandyController.Index
              → IGummiCandyService (ApiGummiCandyService)
              → ITokenAccessor (добавляет Bearer-токен)
              → HttpClient GET api/gummicandy/{category}?pageNo&pageSize
              → API: GetAllGummiCandies.Endpoint
              → HybridCache (проверка кэша) → (при промахе) MediatR → AppDbContext → PostgreSQL
              ← ResponseData<ListModel<GummiCandy>> (JSON)
              ← PartialView _CandyListPartial.cshtml
---

## 4. Перечень модулей с кратким описанием ответственности

### 4.1. `WEB_453502_OGIENKO.Domain`

- **`Entities/GummiCandy.cs`** — сущность товара.
- **`Entities/GummiCategory.cs`** — сущность категории.
- **`Entities/Cart.cs`** — доменная модель корзины (`AddToCart`, `RemoveItems`, `ClearAll`, расчет `TotalPrice`).
- **`Entities/CartItem.cs`** — позиция в корзине (товар + количество).
- **`Models/ListModel.cs`, `Models/ResponseData.cs`** — модели ответов API.

### 4.2. `WEB_453502_OGIENKO.API`

- **`Program.cs`** — конфигурация DI, EF Core (Npgsql), MediatR, FluentValidation, JWT Bearer, **HybridCache + Redis**, политики авторизации, посев данных.
- **`Data/AppDbContext.cs`**, **`Data/DbInitializer.cs`** — БД и сидирование (7 категорий, 7 товаров).
- **`Controllers/CategoriesController.cs`** — CRUD для категорий *(операции изменения всё ещё не защищены)*.
- **`Features/GetAllGummiCandies.cs`** — `GET api/gummicandy/{category:regex(^[a-zA-Z\-]+$)?}` с пагинацией, фильтром и **кэшированием через HybridCache**.
- **`Features/GetGummiCandyById.cs`** — `GET api/gummicandy/{id:int}` **(доступен анонимно)**.
- **`Features/AddNewGummiCandy.cs`** — `POST` (multipart), валидация, MediatR `SaveImage` + `AddProduct`.
- **`Features/UpdateGummiCandy.cs`** — `PUT` (multipart), MediatR `SaveImage` (опционально) + `UpdateProduct`.
- **`Features/DeleteGummiCandy.cs`** — `DELETE` с **физическим удалением файла картинки** из `wwwroot/Images`.
- **`Use_Cases/`** — MediatR-обработчики: `GetListOfProducts`, `AddProduct`, `UpdateProduct`, `SaveImage`.

### 4.3. `WEB_453502_OGIENKO.UI`

- **`Program.cs`** — MVC, Cookie + OIDC (Keycloak), **Session + SessionCart**, `HttpClient` для API.
- **`Controllers/GummiCandyController.cs`** — маршруты `/Catalog`, `/Catalog/{category}`, `/Catalog/page-{pageNo}`. **Поддерживает AJAX-запросы** (возвращает `PartialView`).
- **`Controllers/CartController.cs`** — управление корзиной (`Add`, `Remove`, `Clear`, `Index`). Требует `[Authorize]`.
- **`Controllers/AccountController.cs`** — регистрация (создание в Keycloak), вход, выход.
- **`Services/SessionCart.cs`** — реализация корзины с сохранением в `ISession`.
- **`Services/`** — `ApiGummiCandyService`, `ApiGummiCategoryService`, `KeycloakTokenAccessor`, `LocalFileService`.
- **`TagHelpers/PagerTagHelper.cs`** — кастомный тег `<pager>` для рендеринга пагинации.
- **`Areas/Admin/Pages/GummiCandyPages/`** — Razor Pages админки (Index с пагинацией, Create, Edit, Delete, Details).
- **`ViewComponents/CartViewComponent.cs`** — отображение иконки корзины в шапке.

---

## 5. Точки интеграции

- **PostgreSQL** — `DefaultConnection` в `appsettings.json` API. Миграции + `MigrateAsync()`.
- **Redis** — `Redis` в `appsettings.json` API. Используется как распределенный кэш для `HybridCache`.
- **Keycloak (OIDC)** — JWT Bearer на API; OAuth 2.0 + Cookie на UI. Роль `POWER-USER` → политика `admin`.
- **Keycloak Admin REST API** — UI-контроллер `AccountController.Register` создаёт пользователя.
- **Файловая система** — API: `wwwroot/Images/` для товаров (GUID-имена, удаляются при удалении товара). UI: `wwwroot/Images/` для аватаров.
- **MediatR** — внутрипроцессная шина (`GetListOfProducts`, `AddProduct`, `UpdateProduct`, `SaveImage`).
- **HybridCache** — кэширование результатов `GetAllGummiCandies` (ключ `gummicandy_{category}_{pageNo}_{pageSize}`, срок 1 мин).

---

## 6. Инструкция по сборке/запуску

### 6.1. Требования
- .NET SDK 10.0+
- PostgreSQL 14+
- **Redis** (например, через Docker: `docker run -d -p 6379:6379 redis`)
- Keycloak 22+

### 6.2. Настройка API (`WEB_453502_OGIENKO.API/appsettings.json`)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=gummi_shop;Username=postgres;Password=postgres",
    "Redis": "localhost:6379"
  },
  "AuthServer": {
    "Host": "http://localhost:8080",
    "Realm": "gummi-realm"
  },
  "ApiUrl": "https://localhost:7002"
}
```

### 6.3. Настройка UI (`WEB_453502_OGIENKO.UI/appsettings.json`)
```json
{
  "UriData": { "ApiUri": "https://localhost:7002/api/" },
  "ItemsPerPage": "3",
  "Keycloak": {
    "Host": "http://localhost:8080",
    "Realm": "gummi-realm",
    "ClientId": "gummi-ui",
    "ClientSecret": "<client-secret>"
  }
}
```

### 6.4. Запуск
```bash
dotnet restore WEB_453502_OGIENKO.slnx
dotnet build WEB_453502_OGIENKO.slnx -c Debug

# Запуск API и UI (в разных терминалах или через несколько стартовых проектов)
dotnet run --project WEB_453502_OGIENKO.API
dotnet run --project WEB_453502_OGIENKO.UI
```

### 6.5. Основные маршруты API

**Категории:**
- `GET /api/categories`, `GET /api/categories/{id}`, `POST/PUT/DELETE /api/categories/{id}` *(без авторизации)*.

**Мармелад:**
- `GET /api/gummicandy/{category:regex(^[a-zA-Z\-]+$)?}` — список (Anonymous, кэшируется).
- `GET /api/gummicandy/{id:int}` — товар по id **(Anonymous)**.
- `POST /api/gummicandy` — создать (multipart, `admin`).
- `PUT /api/gummicandy/{id:int}` — обновить (multipart, `admin`).
- `DELETE /api/gummicandy/{id:int}` — удалить (удаляет и картинку, `admin`).

**UI:**
- `/Catalog` — каталог (AJAX-пагинация).
- `/Cart` — корзина.
- `/Admin/GummiCandyPages` — админка.

