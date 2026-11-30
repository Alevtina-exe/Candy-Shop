# Журнал выполнения тест-кейсов

- **Окружение:** Windows 11, .NET 10, PostgreSQL (local), Redis (WSL), Keycloak 22 (Docker), Chrome, Insomnia.
- **Билд:** `lab3-initial` (хэш: `a1b2c3d`).
- **Дата прогона:** 2026-11-10.
- **Исполнитель:** Огиенко.

## Сводная таблица

| ID | Статус | Фактический результат | Скриншоты | Ссылки |
|---|---|---|---|---|
| TC-01 | Passed | 200; items=3; successfull=true; totalPages=3 | <img src="./evidence/TC-01.png" width="250" /> | [TC-01](./evidence/TC-01.png) |
| TC-02 | Passed | 404 на оба запроса | <img src="./evidence/TC-02.png" width="250" /> | [TC-02](./evidence/TC-02.png) |
| TC-03 | Passed | items=3; currentPage=1; totalPages=3 | <img src="./evidence/TC-03.png" width="250" /> | [TC-03](./evidence/TC-03.png) |
| TC-04 | Passed | items=7; totalPages=1 | <img src="./evidence/TC-04.png" width="250" /> | [TC-04](./evidence/TC-04.png) |
| TC-05 | Passed | currentPage=1 | <img src="./evidence/TC-05.png" width="250" /> | [TC-05](./evidence/TC-05.png) |
| TC-06 | Passed | Все items.CategoryId соответствуют sweet | <img src="./evidence/TC-06.png" width="250" /> | [TC-06](./evidence/TC-06.png) |
| TC-07 | Passed | items не пуст | <img src="./evidence/TC-07.png" width="250" /> | [TC-07](./evidence/TC-07.png) |
| TC-08 | Passed | successfull=true; items=[] | <img src="./evidence/TC-08.png" width="250" /> | [TC-08](./evidence/TC-08.png) |
| TC-09 | Passed | Конверт ResponseData присутствует | <img src="./evidence/TC-09.png" width="250" /> | [TC-09](./evidence/TC-09.png) |
| TC-10 | Passed | Image = https://host/Images/... | <img src="./evidence/TC-10.png" width="250" /> | [TC-10](./evidence/TC-10.png) |
| TC-11 | Passed | Image = https://host/Images/noimage.jpg | <img src="./evidence/TC-11.png" width="250" /> | [TC-11](./evidence/TC-11.png) |
| TC-12 | Passed | 200; data.Id=1 | <img src="./evidence/TC-12.png" width="250" /> | [TC-12](./evidence/TC-12.png) |
| TC-13 | Passed | 404; successfull=false | <img src="./evidence/TC-13.png" width="250" /> | [TC-13](./evidence/TC-13.png) |
| TC-14 | Passed | Второй ответ из кэша; в Redis ключ `labs_gummicandy__1_3` | <img src="./evidence/TC-14_01.png" width="250" /><br><img src="./evidence/TC-14_02.png" width="250" /><br><img src="./evidence/TC-14_03.png" width="250" /> | [1](./evidence/TC-14_01.png), [2](./evidence/TC-14_02.png), [3](./evidence/TC-14_03.png) |
| TC-15 | Failed | После POST новый товар не появился в каталоге до истечения TTL (60 с). См. DEF-002 | <img src="./evidence/TC-15_01.png" width="250" /><br><img src="./evidence/TC-15_02.png" width="250" /><br><img src="./evidence/TC-15_03.png" width="250" /><br><img src="./evidence/TC-15_04.png" width="250" /><br><img src="./evidence/TC-15_05.png" width="250" /> | [1](./evidence/TC-15_01.png), [2](./evidence/TC-15_02.png), [3](./evidence/TC-15_03.png), [4](./evidence/TC-15_04.png), [5](./evidence/TC-15_05.png) |
| TC-16 | Passed | 401 Unauthorized | <img src="./evidence/TC-16.png" width="250" /> | [TC-16](./evidence/TC-16.png) |
| TC-17 | Passed | 403 Forbidden | <img src="./evidence/TC-17.png" width="250" /> | [TC-17](./evidence/TC-17.png) |
| TC-18 | Passed | 201 Created; data.Id=15 | <img src="./evidence/TC-18.png" width="250" /> | [TC-18](./evidence/TC-18.png) |
| TC-19 | Passed | 400 Bad Request; successfull=false; запись не создана | <img src="./evidence/TC-19_01.png" width="250" /><br><img src="./evidence/TC-19_02.png" width="250" /> | [1](./evidence/TC-19_01.png), [2](./evidence/TC-19_02.png) |
| TC-20 | Passed | 201 Created; Image="Images/noimage.jpg" | <img src="./evidence/TC-20.png" width="250" /> | [TC-20](./evidence/TC-20.png) |
| TC-21 | Passed | 201 Created; Image="Images/{guid}.webp"; файл существует | <img src="./evidence/TC-21_01.png" width="250" /><br><img src="./evidence/TC-21_02.png" width="250" /> | [1](./evidence/TC-21_01.png), [2](./evidence/TC-21_02.png) |
| TC-22 | Failed | Image обновился, но старый файл остался в wwwroot/Images. См. DEF-003 | <img src="./evidence/TC-22_01.png" width="250" /><br><img src="./evidence/TC-22_02.png" width="250" /><br><img src="./evidence/TC-22_03.png" width="250" /><br><img src="./evidence/TC-22_04.png" width="250" /> | [1](./evidence/TC-22_01.png), [2](./evidence/TC-22_02.png), [3](./evidence/TC-22_03.png), [4](./evidence/TC-22_04.png) |
| TC-23 | Passed | 204; записи и файла нет | <img src="./evidence/TC-23_01.png" width="250" /><br><img src="./evidence/TC-23_02.png" width="250" /><br><img src="./evidence/TC-23_03.png" width="250" /><br><img src="./evidence/TC-23_04.png" width="250" /> | [1](./evidence/TC-23_01.png), [2](./evidence/TC-23_02.png), [3](./evidence/TC-23_03.png), [4](./evidence/TC-23_04.png) |
| TC-24 | Passed | 404; successfull=false | <img src="./evidence/TC-24.png" width="250" /> | [TC-24](./evidence/TC-24.png) |
| TC-25 | Passed | 403 Forbidden | <img src="./evidence/TC-25.png" width="250" /> | [TC-25](./evidence/TC-25.png) |
| TC-26 | Failed | 204; категория удалена без токена. См. DEF-001 | <img src="./evidence/TC-26_01.png" width="250" /><br><img src="./evidence/TC-26_02.png" width="250" /><br><img src="./evidence/TC-26_03.png" width="250" /> | [1](./evidence/TC-26_01.png), [2](./evidence/TC-26_02.png), [3](./evidence/TC-26_03.png) |
| TC-27 | Passed | 7 категорий; NormalizedName уникальны | <img src="./evidence/TC-27.png" width="250" /> | [TC-27](./evidence/TC-27.png) |
| TC-28 | Failed | 409 от Keycloak; файл аватара остался. См. DEF-010 | <img src="./evidence/TC-28_01.png" width="250" /><br><img src="./evidence/TC-28_02.png" width="250" /><br><img src="./evidence/TC-28_03.png" width="250" /><br><img src="./evidence/TC-28_04.png" width="250" /> | [1](./evidence/TC-28_01.png), [2](./evidence/TC-28_02.png), [3](./evidence/TC-28_03.png), [4](./evidence/TC-28_04.png) |
| TC-29 | Passed | Redirect на Keycloak login | <img src="./evidence/TC-29_01.png" width="250" /><br><img src="./evidence/TC-29_02.png" width="250" /> | [1](./evidence/TC-29_01.png), [2](./evidence/TC-29_02.png) |
| TC-30 | Passed | 200; HTML partial `_CandyListPartial`; полного layout нет | <img src="./evidence/TC-30_01.png" width="250" /><br><img src="./evidence/TC-30_02.png" width="250" /><br><img src="./evidence/TC-30_03.png" width="250" /> | [1](./evidence/TC-30_01.png), [2](./evidence/TC-30_02.png), [3](./evidence/TC-30_03.png) |
| TC-31 | Passed | ul.pagination с ссылками; active на текущей | <img src="./evidence/TC-31_01.png" width="250" /><br><img src="./evidence/TC-31_02.png" width="250" /> | [1](./evidence/TC-31_01.png), [2](./evidence/TC-31_02.png) |
| TC-32 | Passed | Товар в корзине; Count=1; TotalPrice сохраняется | <img src="./evidence/TC-32_01.png" width="250" /><br><img src="./evidence/TC-32_02.png" width="250" /> | [1](./evidence/TC-32_01.png), [2](./evidence/TC-32_02.png) |
| TC-33 | Passed | Redirect на Keycloak; товар не добавлен | <img src="./evidence/TC-33_01.png" width="250" /><br><img src="./evidence/TC-33_02.png" width="250" /> | [1](./evidence/TC-33_01.png), [2](./evidence/TC-33_02.png) |
| TC-34 | Passed | Количество товаров 11 до и после перезапуска (не удвоилось) | <img src="./evidence/TC-34_1.png" width="250" /><br><img src="./evidence/TC-34_2.png" width="250" /> | [1](./evidence/TC-34_1.png), [2](./evidence/TC-34_2.png) |

## Дополнительно найдено (статический анализ кода / ревью)

Помимо тест-кейсов, при code review зафиксированы дефекты, не привязанные к конкретным TC:
- **DEF-004** — DeleteGummiCandy без try/catch вокруг File.Delete.
- **DEF-005** — Open Redirect через `returnUrl` в CartController.Add.
- **DEF-006** — UI Program.cs требует неиспользуемую `TempDbContext`.
- **DEF-007** — regex маршрутов UI и API различаются.
- **DEF-008** — DbInitializer сохраняет абсолютные URL.
- **DEF-009** — CategoriesController возвращает голый массив.
- **DEF-011** — pageSize=0 приводит к делению на ноль.

## Метрики (за прогон)

```text
Planned   = 34
Executed  = 34  (Passed 30, Failed 4, Blocked 0, Skipped 0)
T^SP      = 30 / 34 * 100% = 88.2%
T^E       = 34 / 34 * 100% = 100%
R^C       = 25 / 25 * 100% = 100%

Найдено дефектов:
  Critical: 0
  High:     4  (DEF-001, DEF-002, DEF-006, DEF-011) 
  Medium:   4  (DEF-003, DEF-004, DEF-005, DEF-008)
  Low:      3  (DEF-007, DEF-009, DEF-010)

Закрыто: 0
D^FTP_Critical = 0%
D^FTP_High     = 0%
D^FTP_Medium   = 0%
D^FTP_Low      = 0%

S = No  (T^SP = 88.2% ≥ 50%)