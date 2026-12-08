# SQL-запросы интернет-магазина

Запросы предназначены для PostgreSQL и соответствуют таблицам из [schema.sql](schema.sql). Параметры `$1`, `$2` и т. д. — позиционные параметры приложения (например, Npgsql), а не текст, который нужно выполнять буквально в SQL-консоли. Хеш пароля вычисляется в приложении PasswordHasher и не должен формироваться обычным SQL.

## 1. Манипуляция данными (INSERT / UPDATE / DELETE)

### 1.1. Создание локальной учётной записи

Создать профиль. `$1` — случайный локальный subject, `$2` — username, `$3` — email, `$4` — отображаемое имя, `$5` — хеш пароля, вычисленный ASP.NET Core Identity PasswordHasher.

```sql
INSERT INTO app_user (auth_subject, user_name, email, display_name, password_hash)
VALUES ($1, $2, $3, $4, $5)
RETURNING id;
```

### 1.2. Назначить роль

`$1` — ID пользователя, `$2` — имя роли, `$3` — ID администратора, назначившего роль (`NULL` для самостоятельной регистрации). Повторное выполнение не создаёт дубликат.

```sql
INSERT INTO user_role (user_id, role_id, assigned_by)
SELECT $1, r.id, $3
FROM app_role AS r
WHERE r.name = $2
ON CONFLICT (user_id, role_id) DO NOTHING;
```

### 1.3. Снять роль

```sql
DELETE FROM user_role AS ur
USING app_role AS r
WHERE ur.role_id = r.id
  AND ur.user_id = $1
  AND r.name = $2;

INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($3, 'USER_ROLE_REMOVED', 'app_user', $1::text,
        jsonb_build_object('role', $2));
```

### 1.4. Деактивировать профиль удаляемого пользователя

Учётная запись деактивируется, но сохраняется для целостности ссылок из заказов и журнала; текущие токены отзываются повышением `token_version` и отзывом refresh-токенов.

```sql
UPDATE app_user
SET is_active = FALSE,
    token_version = token_version + 1,
    updated_at = CURRENT_TIMESTAMP
WHERE id = $1
RETURNING id, auth_subject, user_name, is_active;

UPDATE auth_refresh_token
SET revoked_at = CURRENT_TIMESTAMP
WHERE user_id = $1 AND revoked_at IS NULL;

INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($2, 'USER_DEACTIVATED', 'app_user', $1::text, '{}'::jsonb);
```

### 1.5. Создать товар и изменить его цену

```sql
INSERT INTO product (name, description, price, weight_grams, image_url, category_id)
VALUES ($1, $2, $3, $4, $5, $6)
RETURNING id;

UPDATE product
SET price = $2
WHERE id = $1
RETURNING id, name, price;

-- Пример записи аудита создания товара в той же транзакции.
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($7, 'PRODUCT_CREATED', 'product', $8::text,
        jsonb_build_object('name', $1, 'price', $3, 'weightGrams', $4));

-- При изменении цены фиксируется отдельное событие PRODUCT_UPDATED.
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($3, 'PRODUCT_UPDATED', 'product', $1::text,
        jsonb_build_object('price', $2));
```

`$3` для цены — денежное значение, передаваемое как `decimal`/`numeric`, а не `double`.

### 1.6. Деактивировать товар

Товар деактивируется, чтобы он исчез из каталога, но исторические позиции заказов сохранились.

```sql
UPDATE product
SET is_active = FALSE
WHERE id = $1
RETURNING id, name, is_active;

INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($2, 'PRODUCT_DEACTIVATED', 'product', $1::text, '{}'::jsonb);
```

### 1.7. Получить или создать активную корзину

Один upsert находит существующую активную корзину или создаёт её. Частичный уникальный индекс защищает от дублирования при параллельных запросах.

```sql
INSERT INTO cart (user_id, status)
SELECT u.id, 'ACTIVE'
FROM app_user AS u
WHERE u.auth_subject = $1 AND u.is_active = TRUE
ON CONFLICT (user_id) WHERE status = 'ACTIVE'
DO UPDATE SET updated_at = cart.updated_at
RETURNING id;
```
### 1.8. Добавить товар в корзину или увеличить количество

Сначала в той же транзакции блокируется строка активной корзины: `SELECT id FROM cart WHERE id = $1 AND status = 'ACTIVE' FOR UPDATE`. Это сериализует изменение корзины с оформлением заказа.

```sql
INSERT INTO cart_item (cart_id, product_id, quantity)
SELECT $1, p.id, $3
FROM product AS p
WHERE p.id = $2 AND p.is_active = TRUE
  AND EXISTS (SELECT 1 FROM cart c WHERE c.id = $1 AND c.status = 'ACTIVE')
ON CONFLICT (cart_id, product_id) DO UPDATE
SET quantity = cart_item.quantity + EXCLUDED.quantity
WHERE cart_item.quantity + EXCLUDED.quantity <= 100
RETURNING id, cart_id, product_id, quantity;
```
### 1.9. Установить количество, удалить позицию или очистить корзину

```sql
UPDATE cart_item
SET quantity = $3
WHERE cart_id = $1 AND product_id = $2 AND $3 > 0
RETURNING id, quantity;

DELETE FROM cart_item
WHERE cart_id = $1 AND product_id = $2;

DELETE FROM cart_item
WHERE cart_id = $1;
```

### 1.10. Оформить заказ

Все команды выполняются в одной транзакции. Сначала приложение блокирует активную корзину (`SELECT ... FOR UPDATE`) и проверяет, что она не пуста и в ней нет деактивированных товаров. SQL также проверяет статус корзины и наличие позиций.

```sql
INSERT INTO customer_order
    (user_id, cart_id, status, total_amount, delivery_address, contact_phone)
SELECT $1, c.id, 'PLACED', SUM(ci.quantity * p.price), $3, $4
FROM cart AS c
JOIN cart_item AS ci ON ci.cart_id = c.id
JOIN product AS p ON p.id = ci.product_id AND p.is_active = TRUE
WHERE c.id = $2 AND c.user_id = $1 AND c.status = 'ACTIVE'
  AND NOT EXISTS (
      SELECT 1 FROM cart_item x JOIN product px ON px.id=x.product_id
      WHERE x.cart_id=c.id AND NOT px.is_active
  )
GROUP BY c.id
HAVING SUM(ci.quantity * p.price) > 0
RETURNING id;
```

Полученный `id` (`$5`) используется для сохранения снимков товаров, истории и аудита:

```sql
INSERT INTO order_item
    (order_id, product_id, product_name_snapshot, unit_price, quantity, line_total)
SELECT $5, p.id, p.name, p.price, ci.quantity, p.price * ci.quantity
FROM cart_item ci JOIN product p ON p.id=ci.product_id
WHERE ci.cart_id=$2 AND p.is_active;

INSERT INTO order_status_history
    (order_id, new_status, changed_by_user_id, changed_by_name_snapshot, comment)
SELECT $5, 'PLACED', u.id, u.user_name, 'Заказ оформлен покупателем'
FROM app_user u WHERE u.id=$1;

UPDATE cart SET status='CHECKED_OUT' WHERE id=$2 AND user_id=$1 AND status='ACTIVE';

INSERT INTO audit_log (user_id, user_name_snapshot, action, entity_type, entity_id, details)
SELECT u.id, u.user_name, 'ORDER_CREATED', 'customer_order', $5::text, '{}'::jsonb
FROM app_user u WHERE u.id=$1;
```

Если вставка заказа не вернула строку, корзина пуста, уже закрыта или содержит недоступный товар — транзакция не продолжается. Уникальность `customer_order.cart_id` не позволяет оформить одну корзину дважды.
### 1.11. Изменить статус заказа

Приложение блокирует заказ и проверяет допустимый переход. Записи истории и аудита создаются только если статус действительно изменился; в аудит попадает только обновлённая строка.

```sql
WITH previous AS (
    SELECT id, status FROM customer_order WHERE id=$1 FOR UPDATE
), changed AS (
    UPDATE customer_order o SET status=$2
    FROM previous p
    WHERE o.id=p.id AND o.status IS DISTINCT FROM $2
    RETURNING o.id, p.status AS old_status, o.status AS new_status
), history AS (
    INSERT INTO order_status_history
        (order_id, old_status, new_status, changed_by_user_id, changed_by_name_snapshot, comment)
    SELECT id, old_status, new_status, $3, $4, $5 FROM changed
    RETURNING order_id
)
INSERT INTO audit_log (user_id, user_name_snapshot, action, entity_type, entity_id, details)
SELECT $3, $4, 'ORDER_STATUS_CHANGED', 'customer_order', c.id::text,
       jsonb_build_object('oldStatus', c.old_status, 'newStatus', c.new_status)
FROM changed c JOIN history h ON h.order_id=c.id;
```
### 1.12. Физическое удаление позиции/профиля

В обычных сценариях товары и пользователи деактивируются, а не удаляются. Физическое удаление пользователя намеренно ограничено внешними ключами; позицию корзины можно удалить приведённым запросом из раздела 1.9. Не удаляйте строки журнала аудита штатными функциями приложения.

## 2. Запросы выборки данных (SELECT)

### 2.1. Активный каталог с категорией

```sql
SELECT p.id, p.name, p.description, p.price, p.image_url,
       c.id AS category_id, c.name AS category_name
FROM product AS p
JOIN category AS c ON c.id = p.category_id
WHERE p.is_active = TRUE
  AND c.is_active = TRUE
ORDER BY c.name, p.name;
```

### 2.2. Товары определённой категории с пагинацией

`$1` — `normalized_name`, `$2` — число пропускаемых строк, `$3` — размер страницы.

```sql
SELECT p.id, p.name, p.description, p.price, p.image_url
FROM product AS p
JOIN category AS c ON c.id = p.category_id
WHERE c.normalized_name = $1
  AND c.is_active = TRUE
  AND p.is_active = TRUE
ORDER BY p.name
LIMIT $3 OFFSET $2;
```

### 2.3. Корзина покупателя с суммами строк и итогом

```sql
SELECT c.id AS cart_id,
       p.id AS product_id,
       p.name,
       p.price,
       ci.quantity,
       p.price * ci.quantity AS line_total,
       SUM(p.price * ci.quantity) OVER (PARTITION BY c.id) AS cart_total
FROM app_user AS u
JOIN cart AS c ON c.user_id = u.id AND c.status = 'ACTIVE'
JOIN cart_item AS ci ON ci.cart_id = c.id
JOIN product AS p ON p.id = ci.product_id
WHERE u.auth_subject = $1
  AND u.is_active = TRUE
ORDER BY p.name;
```

### 2.4. Список заказов конкретного покупателя

```sql
SELECT o.id, o.status, o.created_at, o.total_amount
FROM customer_order AS o
JOIN app_user AS u ON u.id = o.user_id
WHERE u.auth_subject = $1
ORDER BY o.created_at DESC;
```

### 2.5. Состав заказа и снимки товара

```sql
SELECT oi.product_name_snapshot, oi.unit_price, oi.quantity, oi.line_total
FROM order_item AS oi
JOIN customer_order AS o ON o.id = oi.order_id
JOIN app_user AS u ON u.id = o.user_id
WHERE o.id = $1
  AND u.auth_subject = $2
ORDER BY oi.id;
```

Проверка владельца встроена в запрос, поэтому покупатель не получит состав чужого заказа.

### 2.6. История статусов заказа

`$1` — заказ, `$2` — ID текущего пользователя. Проверка владельца находится в самом запросе, а имя инициатора берётся из snapshot, чтобы оно сохранялось после переименования или удаления профиля.

```sql
SELECT h.old_status, h.new_status, h.changed_at,
       h.changed_by_user_id, h.changed_by_name_snapshot, h.comment
FROM order_status_history h
WHERE h.order_id=$1
  AND EXISTS (SELECT 1 FROM customer_order o WHERE o.id=h.order_id AND o.user_id=$2)
ORDER BY h.changed_at, h.id;
```
### 2.7. Очередь заказов для административной панели

Приложение выбирает вариант запроса по наличию фильтра статуса, чтобы не использовать `($1 IS NULL OR ...)` и сохранить возможность индексного поиска.

Без фильтра:
```sql
SELECT o.id, o.status, o.created_at, o.total_amount,
       u.user_name, u.email, o.contact_phone, o.delivery_address
FROM customer_order o JOIN app_user u ON u.id=o.user_id
ORDER BY o.created_at DESC
LIMIT $2 OFFSET $1;
```

С фильтром:
```sql
SELECT o.id, o.status, o.created_at, o.total_amount,
       u.user_name, u.email, o.contact_phone, o.delivery_address
FROM customer_order o JOIN app_user u ON u.id=o.user_id
WHERE o.status=$1
ORDER BY o.created_at DESC
LIMIT $3 OFFSET $2;
```
### 2.8. Список профилей для управления пользователями

`COALESCE` возвращает пустой массив, если у пользователя пока нет назначенных ролей.

```sql
SELECT u.id, u.auth_subject, u.user_name, u.email, u.display_name,
       u.is_active,
       COALESCE(ARRAY_AGG(r.name ORDER BY r.name)
           FILTER (WHERE r.name IS NOT NULL), ARRAY[]::varchar[]) AS roles
FROM app_user u
LEFT JOIN user_role ur ON ur.user_id=u.id
LEFT JOIN app_role r ON r.id=ur.role_id
GROUP BY u.id
ORDER BY u.user_name;
```
### 2.9. Журнал действий с фильтрами

Чтобы условия оставались индексируемыми, приложение добавляет только заданные фильтры в параметризованный `WHERE`. Номера параметров сдвигаются в зависимости от набора фильтров. Пример, когда заданы дата начала и пользователь:

```sql
SELECT a.id, a.occurred_at, a.user_name_snapshot,
       a.action, a.entity_type, a.entity_id, a.success,
       a.details, a.ip_address
FROM audit_log a
WHERE a.occurred_at >= $1 AND a.user_id = $2
ORDER BY a.occurred_at DESC, a.id DESC
LIMIT $4 OFFSET $3;
```
### 2.10. Частота действий для отчёта

```sql
SELECT action, COUNT(*) AS event_count,
       COUNT(*) FILTER (WHERE NOT success) AS failed_count
FROM audit_log
WHERE occurred_at >= $1 AND occurred_at < $2
GROUP BY action
ORDER BY event_count DESC, action;
```

## 3. Журналирование действий

Запись аудита создаётся в той же транзакции, что и изменение данных. В поле `details` следует помещать только безопасные служебные сведения: пароли, access/refresh tokens и секреты в журнал не записываются.

Примеры `action`: `USER_CREATED`, `USER_DEACTIVATED`, `USER_ROLE_CHANGED`, `PRODUCT_CREATED`, `PRODUCT_UPDATED`, `PRODUCT_DEACTIVATED`, `CART_ITEM_ADDED`, `ORDER_CREATED`, `ORDER_STATUS_CHANGED`, `LOGIN_FAILED`.
