-- Oracle DDL для ERwin Reverse Engineering.
-- Совместимо с Oracle Database 10g/11g. ID генерируются sequence + trigger.
-- Это модель для ER-диаграммы, отдельная от фактической PostgreSQL-БД приложения.

CREATE TABLE app_user (
    id               NUMBER(19) NOT NULL,
    auth_subject     VARCHAR2(200 CHAR) NOT NULL,
    user_name        VARCHAR2(100 CHAR) NOT NULL,
    email            VARCHAR2(320 CHAR) NOT NULL,
    display_name     VARCHAR2(200 CHAR),
    password_hash    VARCHAR2(500 CHAR) NOT NULL,
    token_version    NUMBER(10) DEFAULT 0 NOT NULL,
    is_active        NUMBER(1) DEFAULT 1 NOT NULL,
    created_at       TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at       TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_app_user PRIMARY KEY (id),
    CONSTRAINT uq_user_auth_subject UNIQUE (auth_subject),
    CONSTRAINT ck_user_active CHECK (is_active IN (0, 1))
);

CREATE TABLE app_role (
    id          NUMBER(19) NOT NULL,
    name        VARCHAR2(50 CHAR) NOT NULL,
    description VARCHAR2(300 CHAR),
    created_at  TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at  TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_app_role PRIMARY KEY (id),
    CONSTRAINT uq_app_role_name UNIQUE (name)
);

CREATE TABLE user_role (
    user_id    NUMBER(19) NOT NULL,
    role_id    NUMBER(19) NOT NULL,
    assigned_by NUMBER(19),
    assigned_at TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_user_role PRIMARY KEY (user_id, role_id),
    CONSTRAINT fk_ur_user FOREIGN KEY (user_id) REFERENCES app_user (id) ON DELETE CASCADE,
    CONSTRAINT fk_ur_role FOREIGN KEY (role_id) REFERENCES app_role (id),
    CONSTRAINT fk_ur_assigned_by FOREIGN KEY (assigned_by) REFERENCES app_user (id) ON DELETE SET NULL
);

CREATE TABLE auth_refresh_token (
    id               NUMBER(19) NOT NULL,
    user_id          NUMBER(19) NOT NULL,
    token_hash       CHAR(64 CHAR) NOT NULL,
    created_at       TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    expires_at       TIMESTAMP WITH TIME ZONE NOT NULL,
    revoked_at       TIMESTAMP WITH TIME ZONE,
    replaced_by_hash CHAR(64 CHAR),
    created_ip       VARCHAR2(45 CHAR),
    revoked_ip       VARCHAR2(45 CHAR),
    CONSTRAINT pk_auth_refresh_token PRIMARY KEY (id),
    CONSTRAINT uq_refresh_token_hash UNIQUE (token_hash),
    CONSTRAINT fk_refresh_token_user FOREIGN KEY (user_id) REFERENCES app_user (id) ON DELETE CASCADE
);

CREATE TABLE category (
    id              NUMBER(19) NOT NULL,
    name            VARCHAR2(150 CHAR) NOT NULL,
    normalized_name VARCHAR2(150 CHAR) NOT NULL,
    is_active       NUMBER(1) DEFAULT 1 NOT NULL,
    created_at      TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at      TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_category PRIMARY KEY (id),
    CONSTRAINT uq_category_norm UNIQUE (normalized_name),
    CONSTRAINT ck_category_active CHECK (is_active IN (0, 1))
);

CREATE TABLE product (
    id          NUMBER(19) NOT NULL,
    name        VARCHAR2(250 CHAR) NOT NULL,
    description CLOB NOT NULL,
    price       NUMBER(12, 2) NOT NULL,
    weight_grams NUMBER(8, 2) DEFAULT 100 NOT NULL,
    image_url   VARCHAR2(2000 CHAR),
    category_id NUMBER(19) NOT NULL,
    is_active   NUMBER(1) DEFAULT 1 NOT NULL,
    created_at  TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at  TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_product PRIMARY KEY (id),
    CONSTRAINT ck_product_price CHECK (price >= 0),
    CONSTRAINT ck_product_active CHECK (is_active IN (0, 1)),
    CONSTRAINT fk_product_category FOREIGN KEY (category_id) REFERENCES category (id)
);

CREATE TABLE cart (
    id         NUMBER(19) NOT NULL,
    user_id    NUMBER(19) NOT NULL,
    status     VARCHAR2(20 CHAR) DEFAULT 'ACTIVE' NOT NULL,
    created_at TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_cart PRIMARY KEY (id),
    CONSTRAINT ck_cart_status CHECK (status IN ('ACTIVE', 'CHECKED_OUT', 'ABANDONED')),
    CONSTRAINT fk_cart_user FOREIGN KEY (user_id) REFERENCES app_user (id)
);

CREATE TABLE cart_item (
    id         NUMBER(19) NOT NULL,
    cart_id    NUMBER(19) NOT NULL,
    product_id NUMBER(19) NOT NULL,
    quantity   NUMBER(10) NOT NULL,
    added_at   TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    CONSTRAINT pk_cart_item PRIMARY KEY (id),
    CONSTRAINT uq_cart_item_product UNIQUE (cart_id, product_id),
    CONSTRAINT ck_cart_item_qty CHECK (quantity > 0),
    CONSTRAINT fk_ci_cart FOREIGN KEY (cart_id) REFERENCES cart (id) ON DELETE CASCADE,
    CONSTRAINT fk_ci_product FOREIGN KEY (product_id) REFERENCES product (id)
);

CREATE TABLE customer_order (
    id               NUMBER(19) NOT NULL,
    user_id          NUMBER(19) NOT NULL,
    cart_id          NUMBER(19) NOT NULL,
    status           VARCHAR2(20 CHAR) DEFAULT 'PLACED' NOT NULL,
    created_at       TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    updated_at       TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    total_amount     NUMBER(12, 2) NOT NULL,
    delivery_address CLOB NOT NULL,
    contact_phone    VARCHAR2(40 CHAR) NOT NULL,
    CONSTRAINT pk_customer_order PRIMARY KEY (id),
    CONSTRAINT ck_order_status CHECK (status IN ('PLACED', 'CONFIRMED', 'IN_DELIVERY', 'COMPLETED', 'CANCELLED')),
    CONSTRAINT ck_order_total CHECK (total_amount > 0),
    CONSTRAINT uq_order_cart UNIQUE (cart_id),
    CONSTRAINT fk_order_user FOREIGN KEY (user_id) REFERENCES app_user (id),
    CONSTRAINT fk_order_cart FOREIGN KEY (cart_id) REFERENCES cart (id)
);

CREATE TABLE order_item (
    id                    NUMBER(19) NOT NULL,
    order_id              NUMBER(19) NOT NULL,
    product_id            NUMBER(19),
    product_name_snapshot VARCHAR2(250 CHAR) NOT NULL,
    unit_price            NUMBER(12, 2) NOT NULL,
    quantity              NUMBER(10) NOT NULL,
    line_total            NUMBER(12, 2) NOT NULL,
    CONSTRAINT pk_order_item PRIMARY KEY (id),
    CONSTRAINT ck_oi_unit_price CHECK (unit_price >= 0),
    CONSTRAINT ck_oi_quantity CHECK (quantity > 0),
    CONSTRAINT ck_oi_line_total CHECK (line_total >= 0),
    CONSTRAINT fk_oi_order FOREIGN KEY (order_id) REFERENCES customer_order (id) ON DELETE CASCADE,
    CONSTRAINT fk_oi_product FOREIGN KEY (product_id) REFERENCES product (id) ON DELETE SET NULL
);

CREATE TABLE order_status_history (
    id                 NUMBER(19) NOT NULL,
    order_id           NUMBER(19) NOT NULL,
    old_status         VARCHAR2(20 CHAR),
    new_status         VARCHAR2(20 CHAR) NOT NULL,
    changed_at         TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    changed_by_user_id NUMBER(19),
    changed_by_name_snapshot VARCHAR2(100 CHAR),
    comment_text       CLOB,
    CONSTRAINT pk_order_status_hist PRIMARY KEY (id),
    CONSTRAINT ck_osh_old_status CHECK (old_status IS NULL OR old_status IN ('PLACED', 'CONFIRMED', 'IN_DELIVERY', 'COMPLETED', 'CANCELLED')),
    CONSTRAINT ck_osh_new_status CHECK (new_status IN ('PLACED', 'CONFIRMED', 'IN_DELIVERY', 'COMPLETED', 'CANCELLED')),
    CONSTRAINT fk_osh_order FOREIGN KEY (order_id) REFERENCES customer_order (id) ON DELETE CASCADE,
    CONSTRAINT fk_osh_user FOREIGN KEY (changed_by_user_id) REFERENCES app_user (id) ON DELETE SET NULL
);

CREATE TABLE audit_log (
    id                 NUMBER(19) NOT NULL,
    user_id            NUMBER(19),
    user_name_snapshot VARCHAR2(100 CHAR),
    action             VARCHAR2(100 CHAR) NOT NULL,
    entity_type        VARCHAR2(100 CHAR) NOT NULL,
    entity_id          VARCHAR2(100 CHAR),
    occurred_at        TIMESTAMP WITH TIME ZONE DEFAULT SYSTIMESTAMP NOT NULL,
    success            NUMBER(1) DEFAULT 1 NOT NULL,
    details            CLOB,
    ip_address         VARCHAR2(45 CHAR),
    CONSTRAINT pk_audit_log PRIMARY KEY (id),
    CONSTRAINT ck_audit_success CHECK (success IN (0, 1)),
    CONSTRAINT fk_audit_user FOREIGN KEY (user_id) REFERENCES app_user (id) ON DELETE SET NULL
);

-- Для каждой корзины ACTIVE допускается только одна строка на пользователя.
-- Функциональный уникальный индекс Oracle: для остальных статусов выражение даёт NULL.
CREATE UNIQUE INDEX uq_cart_active_user
    ON cart (CASE WHEN status = 'ACTIVE' THEN user_id ELSE NULL END);

-- Индексы по внешним ключам и часто используемым выборкам.
CREATE INDEX ix_product_category ON product (category_id);
CREATE INDEX ix_cart_user ON cart (user_id);
CREATE INDEX ix_ci_product ON cart_item (product_id);
CREATE INDEX ix_user_role_role ON user_role (role_id);
CREATE INDEX ix_order_user_created ON customer_order (user_id, created_at);
CREATE INDEX ix_order_status_created ON customer_order (status, created_at DESC);
CREATE INDEX ix_order_created ON customer_order (created_at DESC);
CREATE INDEX ix_oi_order ON order_item (order_id);
CREATE INDEX ix_oi_product ON order_item (product_id);
CREATE INDEX ix_osh_order_changed ON order_status_history (order_id, changed_at);
CREATE INDEX ix_audit_occurred ON audit_log (occurred_at);
CREATE INDEX ix_audit_user_time ON audit_log (user_id, occurred_at);
CREATE UNIQUE INDEX uq_user_name_lower ON app_user (LOWER(user_name));
CREATE UNIQUE INDEX uq_user_email_lower ON app_user (LOWER(email));

-- Генерация первичных ключей для Oracle 10g/11g.
CREATE SEQUENCE seq_app_user START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_auth_refresh_token START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_app_role START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_category START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_product START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_cart START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_cart_item START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_customer_order START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_order_item START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_order_status_hist START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;
CREATE SEQUENCE seq_audit_log START WITH 1 INCREMENT BY 1 NOCACHE NOCYCLE;

CREATE OR REPLACE TRIGGER trg_app_user_bi
BEFORE INSERT ON app_user FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_app_user.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_auth_refresh_token_bi
BEFORE INSERT ON auth_refresh_token FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_auth_refresh_token.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_app_role_bi
BEFORE INSERT ON app_role FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_app_role.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_category_bi
BEFORE INSERT ON category FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_category.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_product_bi
BEFORE INSERT ON product FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_product.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_cart_bi
BEFORE INSERT ON cart FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_cart.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_cart_item_bi
BEFORE INSERT ON cart_item FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_cart_item.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_customer_order_bi
BEFORE INSERT ON customer_order FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_customer_order.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_order_item_bi
BEFORE INSERT ON order_item FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_order_item.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_order_status_hist_bi
BEFORE INSERT ON order_status_history FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_order_status_hist.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

CREATE OR REPLACE TRIGGER trg_audit_log_bi
BEFORE INSERT ON audit_log FOR EACH ROW
BEGIN
    IF :NEW.id IS NULL THEN
        SELECT seq_audit_log.NEXTVAL INTO :NEW.id FROM dual;
    END IF;
END;
/

-- Automatically maintain update timestamps in the ER model as well.
CREATE OR REPLACE TRIGGER trg_app_user_bu BEFORE UPDATE ON app_user FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/
CREATE OR REPLACE TRIGGER trg_app_role_bu BEFORE UPDATE ON app_role FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/
CREATE OR REPLACE TRIGGER trg_category_bu BEFORE UPDATE ON category FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/
CREATE OR REPLACE TRIGGER trg_product_bu BEFORE UPDATE ON product FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/
CREATE OR REPLACE TRIGGER trg_cart_bu BEFORE UPDATE ON cart FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/
CREATE OR REPLACE TRIGGER trg_customer_order_bu BEFORE UPDATE ON customer_order FOR EACH ROW
BEGIN :NEW.updated_at := SYSTIMESTAMP; END;
/


-- Начальные роли (не обязательны для reverse-engineering модели).
INSERT INTO app_role (name, description) VALUES ('Administrator', 'Администратор приложения');
INSERT INTO app_role (name, description) VALUES ('Customer', 'Покупатель');
COMMIT;

