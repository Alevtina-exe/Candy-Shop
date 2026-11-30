# Тест-кейсы

| ID | Приоритет | Требование | Модуль/подмодуль | Заглавие | Исходные данные | Шаги | Ожидаемый результат |
|---|---|---|---|---|---|---|---|
| TC-01 | High | FR-1 | Каталог API / список | Анонимный список без категории | API запущен, seed выполнен | GET /api/gummicandy без Authorization | 200; successfull=true; items не пуст; totalPages≥1 |
| TC-02 | Medium | FR-1 | Каталог API / regex | Неверная категория не матчится | API запущен | GET /api/gummicandy/sweet_1; GET /api/gummicandy/123 | 404; нет 500 |
| TC-03 | High | FR-2 | Каталог API / пагинация | Пагинация по умолчанию | 7 товаров | GET /api/gummicandy?pageNo=1&pageSize=3 | 200; items=3; currentPage=1; totalPages=3 |
| TC-04 | High | FR-2 | Каталог API / пагинация | pageSize ограничен 20 | >20 товаров или seed | GET /api/gummicandy?pageSize=100 | 200; items.Count ≤20 |
| TC-05 | Medium | FR-2 | Каталог API / пагинация | pageNo=0 клампится | 7 товаров | GET /api/gummicandy?pageNo=0&pageSize=3 | 200; currentPage=1 |
| TC-06 | High | FR-3 | Каталог API / фильтр | Фильтр sweet | категория sweet | GET /api/gummicandy/sweet?pageNo=1&pageSize=10 | 200; все items.CategoryId соответствуют sweet |
| TC-07 | Medium | FR-3 | Каталог API / фильтр | Регистронезависимость | категория sweet | GET /api/gummicandy/SWEET | 200; items не пуст |
| TC-08 | Medium | FR-3 | Каталог API / фильтр | Неизвестная категория | seed | GET /api/gummicandy/nope | 200; successfull=true; items=[] |
| TC-09 | High | FR-4 | Каталог API / конверт | Конверт ResponseData | seed | GET /api/gummicandy?pageNo=1&pageSize=3 | JSON имеет data.items, data.currentPage, data.totalPages, successfull, errorMessage |
| TC-10 | High | FR-5 | Каталог API / картинки | Относительный Image → абсолютный | товар Image="Images/a.jpg" | GET /api/gummicandy | item.Image начинается с http(s)://host/Images/a.jpg |
| TC-11 | Medium | FR-5 | Каталог API / картинки | null Image → noimage.jpg | товар Image=null | GET /api/gummicandy | item.Image = http(s)://host/Images/noimage.jpg |
| TC-12 | High | FR-6 | Каталог API / by id | Анонимный GET по id | существующий id | GET /api/gummicandy/{id} без токена | 200; data.Id={id} |
| TC-13 | High | FR-6 | Каталог API / by id | Отсутствующий id | id=999999 | GET /api/gummicandy/999999 | 404; successfull=false |
| TC-14 | High | FR-7 | Каталог API / кэш | Повторный запрос из кэша | seed, Redis доступен | GET /api/gummicandy/sweet?pageNo=1&pageSize=3 дважды; замерить время | Второй ответ быстрее/равен; данные идентичны; в Redis есть ключ `labs_gummicandy_sweet_1_3` |
| TC-15 | Critical | FR-7 | Каталог API / кэш | Инвалидация после создания | POWER-USER токен | GET каталог; POST новый товар; сразу GET каталог | Новый товар виден сразу; сейчас возможен stale до 60 с — дефект |
| TC-16 | High | FR-8/FR-12 | Товары API / POST | Создание без токена | API запущен | POST /api/gummicandy multipart без Authorization | 401 |
| TC-17 | High | FR-8/FR-12 | Товары API / POST | Создание гостем/не-POWER-USER | токен без роли | POST /api/gummicandy с обычным токеном | 403 |
| TC-18 | High | FR-8 | Товары API / POST | Создание POWER-USER | POWER-USER токен, file | POST multipart Name=Test, Description=D, Price=10, CategoryId=1, file | 201; data.Id>0; запись в БД |
| TC-19 | High | FR-8 | Товары API / POST | Невалидная модель | POWER-USER токен | POST Name="", Price=0, CategoryId=0 | 400; successfull=false; запись не создана |
| TC-20 | Medium | FR-9 | Товары API / файлы | Без файла | POWER-USER токен | POST без file | 201; Image="Images/noimage.jpg" |
| TC-21 | High | FR-9 | Товары API / файлы | С файлом | POWER-USER токен, file.png | POST с file | 201; Image="Images/{guid}.png"; файл существует |
| TC-22 | High | FR-10 | Товары API / PUT | Замена картинки | существующий товар, POWER-USER | PUT /api/gummicandy/{id} с новым file | 200; Image изменился; старый файл не должен оставаться (сейчас остаётся — дефект) |
| TC-23 | High | FR-11 | Товары API / DELETE | Удаление товара и файла | товар с Image="Images/x.jpg" | DELETE /api/gummicandy/{id} | 204; записи нет; файла x.jpg нет |
| TC-24 | High | FR-11 | Товары API / DELETE | Удаление несуществующего | id=999999 | DELETE /api/gummicandy/999999 | 404; successfull=false |
| TC-25 | High | FR-12 | Товары API / политика | PUT без admin | обычный токен | PUT /api/gummicandy/{id} multipart | 403 |
| TC-26 | Critical | FR-13 | Категории / CRUD | Анонимное удаление категории | существующая категория | DELETE /api/categories/{id} без Authorization | Ожидается 401/403; по коду сейчас 204 — дефект безопасности |
| TC-27 | High | FR-14 | Seed / категории | 7 категорий после старта | чистая БД | Запустить API; GET /api/categories | 7 категорий; NormalizedName уникальны |
| TC-28 | High | FR-17 | Аутентификация / регистрация | Дубликат email не оставляет аватар | существующий email в Keycloak | POST /Account/Register с Avatar | 409/400; файл аватара не должен оставаться; сейчас остаётся — дефект |
| TC-29 | High | FR-18 | UI / доступ | Гость не видит админку | не авторизован | Открыть /Admin/GummiCandyPages/Index | Redirect на login/Keycloak или 401/403; админка недоступна |
| TC-30 | Medium | FR-20 | UI / AJAX | AJAX возвращает partial | /Catalog открыт | GET /Catalog?category=sweet с X-Requested-With: XMLHttpRequest | 200; HTML partial `_CandyListPartial`; нет полного layout |
| TC-31 | Medium | FR-21 | UI / пагинация | Pager при TotalPages>1 | >3 товаров | Открыть /Catalog; проверить `<pager>` | Есть ul.pagination; ссылки page-2; active на текущей |
| TC-32 | High | FR-23 | Корзина / SessionCart | Добавление и сохранение в сессии | авторизован | POST /Cart/add/{id}; открыть /Cart; обновить страницу | Товар в корзине; Count и TotalPrice сохраняются |
| TC-33 | High | FR-24 | Корзина / Authorize | Гость не добавляет в корзину | не авторизован | POST /Cart/add/{id} | Redirect на login/Keycloak; товар не добавлен |
| TC-34 | Medium | FR-25 | Seed / идемпотентность | Повторный seed без дублей | БД уже заполнена | Перезапустить API; GET /api/categories и /api/gummicandy | Количество категорий/товаров не удвоилось |