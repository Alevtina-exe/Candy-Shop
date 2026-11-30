# ISSUES

## ISSUE-001. Категории доступны для изменения анонимно
- **Связанное требование:** FR-13.
- **Тип:** дефект безопасности.
- **Приоритет:** высокий.
- **Статус:** открыт.

**Описание.**
Эндпоинты `POST/PUT/DELETE /api/categories` в `CategoriesController` не защищены политикой `admin`. Любой пользователь может изменить справочник категорий.

**Шаги воспроизведения:**
1. Отправить `curl -X DELETE https://localhost:7002/api/categories/1` без заголовка `Authorization`.
2. Сервер отвечает `204 No Content` — категория удалена.

**Ожидаемое поведение:** без токена — `401`, без роли `POWER-USER` — `403`.

**Рекомендация:** добавить `[Authorize(Policy = "admin")]` на класс `CategoriesController` (или на методы изменения); методы `GET` оставить публичными.

---

## ISSUE-002. Гость не может просматривать каталог (критический дефект)

- **Связанное требование:** FR-1, FR-5, UC-1.
- **Тип:** дефект архитектуры / логики.
- **Приоритет:** критический.
- **Статус:** открыт.

**Описание.**
`ApiGummiCandyService.GetProductListAsync` и `GetProductByIdAsync` при каждом вызове выполняют `ITokenAccessor.SetAuthorizationHeaderAsync(_httpClient, false)`, что требует наличия пользовательского токена в cookie. Для неавторизованного гостя `KeycloakTokenAccessor.GetUserToken()` бросает `AuthenticationFailureException`. В результате обработчик возвращает `ResponseData.Error`, а UI-контроллер отдаёт `NotFound` (см. `GummiCandyController.Index`). Гость вместо каталога видит 404.

**Шаги воспроизведения:**
1. Не выполняя вход, открыть `/Catalog`.
2. В консоли API видно исключение `AuthenticationFailureException("Пользователь неавторизован")`.
3. UI-контроллер возвращает `NotFound(productResponse.ErrorMessage)`.

**Ожидаемое поведение:** гость должен видеть каталог без авторизации (эндпоинты `GET /api/gummicandy` и `GET /api/gummicandy/{id}` в API имеют `.AllowAnonymous()`).

**Рекомендация:** в `ApiGummiCandyService` для read-операций (`GET`) не требовать токен либо вызывать `SetAuthorizationHeaderAsync` только при наличии аутентификации (`User.Identity.IsAuthenticated` / `context.User.Identity.IsAuthenticated`). Либо откатиться к публичному вызову `GET`.

---

## ISSUE-003. Кэш каталога не инвалидируется при изменении товаров

- **Связанное требование:** FR-7, NFR-1, NFR-6.
- **Тип:** дефект кэширования / консистентности.
- **Приоритет:** высокий.
- **Статус:** открыт.

**Описание.**
`GetAllGummiCandies.Handler` кэширует результаты на 1 минуту через `HybridCache` с ключом `gummicandy_{category}_{pageNo}_{pageSize}`. При этом `AddNewGummiCandy`, `UpdateGummiCandy` и `DeleteGummiCandy` не вызывают инвалидацию кэша. Созданный/обновлённый/удалённый товар не появляется (или не исчезает) в каталоге в течение 60 секунд.

**Шаги воспроизведения:**
1. Открыть каталог (`/Catalog`) — результат закэширован.
2. Под ролью `POWER-USER` создать новый товар через админку.
3. Обновить каталог — новый товар не отображается до истечения TTL.

**Ожидаемое поведение:** изменения каталога должны быть видны сразу после операции.

**Рекомендация:** в каждом handler модификации (`AddProduct`, `UpdateProduct`, `DeleteGummiCandy`) вызывать `cache.RemoveAsync(...)` для затронутых ключей; либо перейти на `IChangeToken`/`CancellationChangeToken`; либо снизить TTL, пока не реализована инвалидация.

---

## ISSUE-004. `UpdateGummiCandy` не удаляет старый файл картинки

- **Связанное требование:** FR-10, NFR-6.
- **Тип:** дефект ресурсов (утечка файлов).
- **Приоритет:** средний.
- **Статус:** открыт.

**Описание.**
`UpdateProduct.Handle` присваивает `candy.Image = request.NewImagePath`, но старый файл в `wwwroot/Images` не удаляется. При каждой замене изображения в файловой системе остаётся «мёртвый» файл. Аналогично, `DeleteGummiCandy` уже удаляет файл, но `Update` — нет (асимметрия).

**Шаги воспроизведения:**
1. Через админку заменить картинку у товара с `Id = 1`.
2. Посчитать файлы в `wwwroot/Images/` до и после. Количество увеличивается на 1.
3. Старое имя файла в БД больше не встречается, но файл остаётся на диске.

**Ожидаемое поведение:** при успешном обновлении старый файл удаляется.

**Рекомендация:** в `UpdateProduct.Handle` перед присвоением `NewImagePath` сохранить старый `candy.Image`, а после `SaveChangesAsync` удалить соответствующий файл (по аналогии с `DeleteGummiCandy`).

---

## ISSUE-005. `Program.cs` UI падает при отсутствии строки подключения `TempDbContext`

- **Связанное требование:** NFR-5, NFR-6.
- **Тип:** дефект конфигурации.
- **Приоритет:** высокий.
- **Статус:** открыт.

**Описание.**
В `WEB_453502_OGIENKO.UI/Program.cs` есть строка:
```csharp
var connectionString = builder.Configuration.GetConnectionString("TempDbContext") ?? throw new InvalidOperationException(...);
```
Переменная `connectionString` далее **нигде не используется** (UI работает с API, а не с БД напрямую). При отсутствии ключа `TempDbContext` в `appsettings.json` приложение бросает исключение на старте.

**Шаги воспроизведения:**
1. Убрать `TempDbContext` из `WEB_453502_OGIENKO.UI/appsettings.json`.
2. Запустить UI — получаем `InvalidOperationException("Connection string 'TempDbContext' not found.")`.

**Ожидаемое поведение:** UI не требует строки подключения к БД.

**Рекомендация:** удалить неиспользуемую переменную `connectionString` (и соответствующую строку) из `Program.cs`.

---

## ISSUE-006. Несоответствие регулярных выражений маршрутов UI и API

- **Связанное требование:** FR-1, FR-6.
- **Тип:** дефект маршрутизации.
- **Приоритет:** низкий.
- **Статус:** открыт.

**Описание.**
- API: `api/gummicandy/{category:regex(^[a-zA-Z\-]+$)?}` — допускает заглавные и строчные буквы, а также дефис.
- UI: `[Route("{category:regex(^[[a-z\\-]]+$)}")]` — допускает **только строчные** буквы.

В результате категория с `NormalizedName = "Sweet"` (в верхнем регистре) корректно обрабатывается API, но UI-маршрут `/Catalog/Sweet` не находит контроллер — 404.

**Шаги воспроизведения:**
1. Создать в БД категорию с `NormalizedName = "Sweet"`.
2. Открыть `/Catalog/Sweet` — 404.
3. Прямой вызов `GET /api/gummicandy/Sweet` — 200.

**Ожидаемое поведение:** UI и API используют одинаковое правило именования.

**Рекомендация:** привести обе регулярки к `^[a-zA-Z\-]+$` или документировать требование «`NormalizedName` только в нижнем регистре».

---

## ISSUE-007. Тесты фич API не соответствуют текущим сигнатурам хендлеров

- **Связанное требование:** NFR-8.
- **Тип:** дефект тестовой инфраструктуры.
- **Приоритет:** высокий.
- **Статус:** открыт.

**Описание.**
В актуальной кодовой базе хендлеры `AddNewGummiCandy`, `UpdateGummiCandy`, `DeleteGummiCandy`, `GetAllGummiCandies` переведены на **MediatR** и используют **атрибуты `[FromServices]`**. При этом тесты в `WEB_453502_OGIENKO.Tests/Unit/Features/*` вызывают старые сигнатуры:

```csharp
// Тест:
await AddNewGummiCandy.Handler(dto, null, ctx, validator, env);

// Актуальный код:
AddNewGummiCandy.Handler([FromForm] RequestDTO, IFormFile?, [FromServices] IMediator, [FromServices] IValidator<RequestDTO>)
```

Аналогично `GetAllGummiCandies.Handler` (тесты вызывают `Handler(null, ctx, httpContext, pageNo, pageSize)`, а актуально — `Handler(string?, [FromServices] IMediator, [FromServices] HybridCache, int, int)`). Аналогично `GetListOfProductsHandler` — тесты вызывают конструктор с одним аргументом, а актуальный конструктор — `(AppDbContext, IHttpContextAccessor)`.

**Шаги воспроизведения:**
1. Открыть проект `WEB_453502_OGIENKO.Tests` в Visual Studio.
2. Собрать решение — ошибки компиляции из-за несоответствия сигнатур.
3. `dotnet test` — тесты не запускаются.

**Ожидаемое поведение:** тесты компилируются и запускаются.

**Рекомендация:** переписать тесты фич так, чтобы они создавали `Mock<IMediator>`, `Mock<HybridCache>` и `Mock<IHttpContextAccessor>`, а `GetListOfProductsTests` передавали `IHttpContextAccessor` (или `Mock`).

---

## ISSUE-008. Open Redirect через `returnUrl` в `CartController.Add`

- **Связанное требование:** NFR-2, FR-24.
- **Тип:** дефект безопасности.
- **Приоритет:** средний.
- **Статус:** открыт.

**Описание.**
`CartController.Add` после добавления товара делает `Redirect(returnUrl)`. При этом `returnUrl` приходит из скрытого поля формы на клиенте и **не валидируется**. Злоумышленник может передать `returnUrl=https://evil.example.com`, и после добавления в корзину пользователь будет перенаправлен на внешний сайт.

**Шаги воспроизведения:**
1. Открыть каталог под авторизованным пользователем.
2. Через DevTools изменить `input[name="returnUrl"]` на `https://example.com`.
3. Отправить форму — редирект на `https://example.com`.

**Ожидаемое поведение:** `returnUrl` должен быть локальным (`Url.IsLocalUrl(returnUrl)`).

**Рекомендация:** в `CartController.Add` проверять `Url.IsLocalUrl(returnUrl)`; при неудаче редиректить на `/Catalog`.

---

## ISSUE-009. `DbInitializer` записывает абсолютные URL хоста в БД

- **Связанное требование:** FR-5, NFR-5.
- **Тип:** дефект переносимости.
- **Приоритет:** средний.
- **Статус:** открыт.

**Описание.**
`DbInitializer.SeedData` сохраняет в поле `Image` абсолютные URL вида `https://localhost:7002/Images/haribo-goldbears.jpg`. Если приложение развернуть на другом хосте/порту (без изменения файла `appsettings.json`), все демо-картинки перестанут отображаться. Кроме того, это противоречит подходу, при котором URL формируется динамически в `GetListOfProductsHandler` (через `IHttpContextAccessor`).

**Шаги воспроизведения:**
1. Запустить API на порту `7002`, выполнить `SeedData`.
2. Остановить API, изменить порт на `7003` в `launchSettings.json`, запустить снова.
3. Открыть каталог — картинки демо-товаров возвращают 404 (URL с `:7002`).

**Ожидаемое поведение:** в БД хранятся относительные пути (`Images/haribo-goldbears.jpg`), а абсолютные URL формируются при отдаче (`GetListOfProductsHandler` уже это умеет).

**Рекомендация:** в `DbInitializer` убрать префикс `{baseUrl}` и сохранять `Images/<filename>`.

---

## ISSUE-010. `CategoriesController` возвращает голый массив вместо `ResponseData<T>`

- **Связанное требование:** FR-13, FR-4.
- **Тип:** дефект консистентности API.
- **Приоритет:** низкий.
- **Статус:** открыт.

**Описание.**
Все остальные эндпоинты API (`/api/gummicandy`, `/api/gummicandy/{id}`) возвращают `ResponseData<T>` (`{ data, successfull, errorMessage }`). `CategoriesController` возвращает либо голый `IEnumerable<GummiCategory>`, либо `NotFound()` (стандартный `ProblemDetails`). Из-за этого `ApiGummiCategoryService` в UI обрабатывает категории иначе, чем остальные ресурсы (нет проверки `Successfull`, разные форматы ошибок).

**Шаги воспроизведения:**
1. `GET /api/categories` → `[{"id":1,"name":"Sweet",...}]`.
2. `GET /api/gummicandy?pageNo=1` → `{"data":{"items":[...]},"successfull":true,"errorMessage":null}`.

**Ожидаемое поведение:** одинаковый конверт `ResponseData<T>` для всех эндпоинтов.

**Рекомендация:** привести `CategoriesController` к формату `ResponseData<List<GummiCategory>>` и `ResponseData<GummiCategory>`, синхронизировать с `ApiGummiCategoryService`.

---

## ISSUE-011. `DeleteGummiCandy` не обрабатывает ошибки удаления файла

- **Связанное требование:** FR-11, NFR-6.
- **Тип:** дефект обработки ошибок.
- **Приоритет:** низкий.
- **Статус:** открыт.

**Описание.**
В `DeleteGummiCandy.Handler` вызов `System.IO.File.Delete(filePath)` не обёрнут в `try/catch`. Если файл в момент удаления заблокирован другим процессом (антивирус, файловый менеджер, второй экземпляр API), будет выброшено `IOException`, и удаление записи из БД **не произойдёт**. Пользователь увидит 500-ю ошибку, хотя мог бы получить корректное удаление с предупреждением.

**Шаги воспроизведения:**
1. Открыть картинку товара в графическом редакторе (например, Paint), удерживающем файл.
2. Через админку удалить товар.
3. Получить `IOException` (500), товар остаётся в БД.

**Ожидаемое поведение:** запись из БД удаляется в любом случае; ошибка удаления файла логируется, но не блокирует операцию.

**Рекомендация:** обернуть `File.Delete` в `try/catch (IOException)` с логированием.

---

## ISSUE-012. Отсутствие компенсации при неудачной регистрации пользователя
- **Связанное требование:** UC-3, FR-17.
- **Тип:** дефект обработки ошибок.
- **Приоритет:** низкий.
- **Статус:** открыт.

**Описание.**
В `AccountController.Register` сначала сохраняется файл аватара (`IFileService.SaveFileAsync`), затем выполняется создание пользователя в Keycloak. При ошибке Keycloak (`409`, `400`, `503`) файл аватара остаётся в `wwwroot/Images`, компенсирующее удаление не предусмотрено.

**Шаги воспроизведения:**
1. Открыть `/Account/Register`, ввести email существующего пользователя, прикрепить аватар.
2. Отправить форму — Keycloak возвращает `409 Conflict`.
3. Проверить `wwwroot/Images` — файл аватара остался.

**Ожидаемое поведение:** файл аватара не должен сохраняться, если учётная запись не создана.

**Рекомендация:** сначала создавать пользователя в Keycloak, сохранять файл только при успешном ответе; либо обернуть операции в `try/catch` с удалением файла при ошибке.
