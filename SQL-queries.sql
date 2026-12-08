--создание новой учетной записи
INSERT INTO app_user (auth_subject, user_name, email, display_name, password_hash)
VALUES ($1, $2, $3, $4, $5)
RETURNING id;

--назначение роли
INSERT INTO user_role (user_id, role_id, assigned_by)
SELECT $1, r.id, $3
FROM app_role AS r
WHERE r.name = $2
ON CONFLICT (user_id, role_id) DO NOTHING;

--снятие роли 
DELETE FROM user_role AS ur
USING app_role AS r
WHERE ur.role_id = r.id
  AND ur.user_id = $1
  AND r.name = $2;

--запись события снятия роли в журнал
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($3, 'USER_ROLE_REMOVED', 'app_user', $1::text,
        jsonb_build_object('role', $2));

--деактивация профиля
UPDATE app_user
SET is_active = FALSE,
    token_version = token_version + 1,
    updated_at = CURRENT_TIMESTAMP
WHERE id = $1
RETURNING id, auth_subject, user_name, is_active;

--отзыв всех действующих refresh-токенов пользователя
UPDATE auth_refresh_token
SET revoked_at = CURRENT_TIMESTAMP
WHERE user_id = $1 AND revoked_at IS NULL;

--запись события деактивации
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($2, 'USER_DEACTIVATED', 'app_user', $1::text, '{}'::jsonb);

--создание нового товара
INSERT INTO product (name, description, price, weight_grams, image_url, category_id)
VALUES ($1, $2, $3, $4, $5, $6)
RETURNING id;

--запись события создания товара
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($7, 'PRODUCT_CREATED', 'product', $8::text,
        jsonb_build_object('name', $1, 'price', $3, 'weightGrams', $4));

--изменение цены сущ товара
UPDATE product
SET price = $2
WHERE id = $1
RETURNING id, name, price;

--запись события изменения цены 
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($3, 'PRODUCT_UPDATED', 'product', $1::text,
        jsonb_build_object('price', $2));

--деактивация товара
UPDATE product
SET is_active = FALSE
WHERE id = $1
RETURNING id, name, is_active;

--запись события деактивации товара 
INSERT INTO audit_log (user_id, action, entity_type, entity_id, details)
VALUES ($2, 'PRODUCT_DEACTIVATED', 'product', $1::text, '{}'::jsonb);

--получение/создание активной корзины пользователя 
INSERT INTO cart (user_id, status)
SELECT u.id, 'ACTIVE'
FROM app_user AS u
WHERE u.auth_subject = $1 AND u.is_active = TRUE
ON CONFLICT (user_id) WHERE status = 'ACTIVE'
DO UPDATE SET updated_at = cart.updated_at
RETURNING id;

--добавление товара в корзину / увеличение его количества
INSERT INTO cart_item (cart_id, product_id, quantity)
SELECT $1, p.id, $3
FROM product AS p
WHERE p.id = $2 AND p.is_active = TRUE
  AND EXISTS (SELECT 1 FROM cart c WHERE c.id = $1 AND c.status = 'ACTIVE')
ON CONFLICT (cart_id, product_id) DO UPDATE
SET quantity = cart_item.quantity + EXCLUDED.quantity
WHERE cart_item.quantity + EXCLUDED.quantity <= 100
RETURNING id, cart_id, product_id, quantity;

--установка конкретного количества для товара в корзине
UPDATE cart_item
SET quantity = $3
WHERE cart_id = $1 AND product_id = $2 AND $3 > 0
RETURNING id, quantity;

--удаление позиции из корзины
DELETE FROM cart_item
WHERE cart_id = $1 AND product_id = $2;

--полная очистка корзины
DELETE FROM cart_item
WHERE cart_id = $1;

--оформление заказа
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

--сохранение снимков позиций заказа
INSERT INTO order_item
    (order_id, product_id, product_name_snapshot, unit_price, quantity, line_total)
SELECT $5, p.id, p.name, p.price, ci.quantity, p.price * ci.quantity
FROM cart_item ci JOIN product p ON p.id=ci.product_id
WHERE ci.cart_id=$2 AND p.is_active;

--запись начального статуса заказа в историю
INSERT INTO order_status_history
    (order_id, new_status, changed_by_user_id, changed_by_name_snapshot, comment)
SELECT $5, 'PLACED', u.id, u.user_name, 'Заказ оформлен покупателем'
FROM app_user u WHERE u.id=$1;

--смена статуса корзины на 'CHECKED_OUT'
UPDATE cart SET status='CHECKED_OUT' WHERE id=$2 AND user_id=$1 AND status='ACTIVE';

--запись события создания заказа 
INSERT INTO audit_log (user_id, user_name_snapshot, action, entity_type, entity_id, details)
SELECT u.id, u.user_name, 'ORDER_CREATED', 'customer_order', $5::text, '{}'::jsonb
FROM app_user u WHERE u.id=$1;

--изменение статуса заказа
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


--выборка активного каталога товаров
SELECT p.id, p.name, p.description, p.price, p.image_url,
       c.id AS category_id, c.name AS category_name
FROM product AS p
JOIN category AS c ON c.id = p.category_id
WHERE p.is_active = TRUE
  AND c.is_active = TRUE
ORDER BY c.name, p.name;

--выборка товаров конкретной категории
SELECT p.id, p.name, p.description, p.price, p.image_url
FROM product AS p
JOIN category AS c ON c.id = p.category_id
WHERE c.normalized_name = $1
  AND c.is_active = TRUE
  AND p.is_active = TRUE
ORDER BY p.name
LIMIT $3 OFFSET $2;

--получение содержимого текущей корзины 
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

--получение списка заказов
SELECT o.id, o.status, o.created_at, o.total_amount
FROM customer_order AS o
JOIN app_user AS u ON u.id = o.user_id
WHERE u.auth_subject = $1
ORDER BY o.created_at DESC;

--получение состава заказа
SELECT oi.product_name_snapshot, oi.unit_price, oi.quantity, oi.line_total
FROM order_item AS oi
JOIN customer_order AS o ON o.id = oi.order_id
JOIN app_user AS u ON u.id = o.user_id
WHERE o.id = $1
  AND u.auth_subject = $2
ORDER BY oi.id;

--получение истории статусов заказа 
SELECT h.old_status, h.new_status, h.changed_at,
       h.changed_by_user_id, h.changed_by_name_snapshot, h.comment
FROM order_status_history h
WHERE h.order_id=$1
  AND EXISTS (SELECT 1 FROM customer_order o WHERE o.id=h.order_id AND o.user_id=$2)
ORDER BY h.changed_at, h.id;

--получение очереди заказов для админ-панели
SELECT o.id, o.status, o.created_at, o.total_amount,
       u.user_name, u.email, o.contact_phone, o.delivery_address
FROM customer_order o JOIN app_user u ON u.id=o.user_id
ORDER BY o.created_at DESC
LIMIT $2 OFFSET $1;

--получение очереди заказов для админ-панели с фильтром по статусу
SELECT o.id, o.status, o.created_at, o.total_amount,
       u.user_name, u.email, o.contact_phone, o.delivery_address
FROM customer_order o JOIN app_user u ON u.id=o.user_id
WHERE o.status=$1
ORDER BY o.created_at DESC
LIMIT $3 OFFSET $2;

--получение списка профилей пользователей 
SELECT u.id, u.auth_subject, u.user_name, u.email, u.display_name,
       u.is_active,
       COALESCE(ARRAY_AGG(r.name ORDER BY r.name)
           FILTER (WHERE r.name IS NOT NULL), ARRAY[]::varchar[]) AS roles
FROM app_user u
LEFT JOIN user_role ur ON ur.user_id=u.id
LEFT JOIN app_role r ON r.id=ur.role_id
GROUP BY u.id
ORDER BY u.user_name;

--выборка из журнала аудита с фильтрами
SELECT a.id, a.occurred_at, a.user_name_snapshot,
       a.action, a.entity_type, a.entity_id, a.success,
       a.details, a.ip_address
FROM audit_log a
WHERE a.occurred_at >= $1 AND a.user_id = $2
ORDER BY a.occurred_at DESC, a.id DESC
LIMIT $4 OFFSET $3;

--аналитический отчет по частоте действий и количеству ошибок в аудите
SELECT action, COUNT(*) AS event_count,
       COUNT(*) FILTER (WHERE NOT success) AS failed_count
FROM audit_log
WHERE occurred_at >= $1 AND occurred_at < $2
GROUP BY action
ORDER BY event_count DESC, action;