using Npgsql;

namespace WEB_453502_OGIENKO.Infrastructure.Data;

public static class DbInitializer
{
    // Schema is managed with SQL scripts; startup applies additive compatibility changes and reference data.
    public static async Task SeedData(WebApplication app)
    {
        var source = app.Services.GetRequiredService<NpgsqlDataSource>();
        await using var connection = await source.OpenConnectionAsync();
        await using var tx = await connection.BeginTransactionAsync();

        var statements = new[]
        {
            "DO $migration$ BEGIN IF EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='app_user' AND column_name='keycloak_subject') AND NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name='app_user' AND column_name='auth_subject') THEN ALTER TABLE app_user RENAME COLUMN keycloak_subject TO auth_subject; END IF; END $migration$",
            "ALTER TABLE app_user ADD COLUMN IF NOT EXISTS password_hash TEXT",
            "ALTER TABLE app_user ADD COLUMN IF NOT EXISTS token_version INTEGER NOT NULL DEFAULT 0",
            "ALTER TABLE app_role ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE app_role ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE category ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE category ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE product ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE product ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP",
            "ALTER TABLE user_role ADD COLUMN IF NOT EXISTS assigned_by BIGINT",
            "ALTER TABLE order_status_history ADD COLUMN IF NOT EXISTS changed_by_name_snapshot VARCHAR(100)",
            "UPDATE order_status_history h SET changed_by_name_snapshot=u.user_name FROM app_user u WHERE h.changed_by_user_id=u.id AND h.changed_by_name_snapshot IS NULL",
            "ALTER TABLE customer_order ADD COLUMN IF NOT EXISTS cart_id BIGINT",
            "UPDATE app_user SET password_hash='!' , is_active=FALSE WHERE password_hash IS NULL",
            "ALTER TABLE app_user ALTER COLUMN password_hash SET NOT NULL",
            "ALTER TABLE app_user DROP CONSTRAINT IF EXISTS app_user_user_name_key",
            "ALTER TABLE app_user DROP CONSTRAINT IF EXISTS app_user_email_key",
            "CREATE UNIQUE INDEX IF NOT EXISTS uq_app_user_normalized_user_name ON app_user(lower(user_name))",
            "CREATE UNIQUE INDEX IF NOT EXISTS uq_app_user_normalized_email ON app_user(lower(email))",
            "CREATE INDEX IF NOT EXISTS ix_cart_user_id ON cart(user_id)",
            "CREATE UNIQUE INDEX IF NOT EXISTS uq_cart_one_active_per_user ON cart(user_id) WHERE status='ACTIVE'",
            "CREATE INDEX IF NOT EXISTS ix_user_role_role_id ON user_role(role_id)",
            "CREATE INDEX IF NOT EXISTS ix_order_item_product_id ON order_item(product_id)",
            "CREATE INDEX IF NOT EXISTS ix_customer_order_status_created ON customer_order(status,created_at DESC)",
            "CREATE INDEX IF NOT EXISTS ix_customer_order_created_at ON customer_order(created_at DESC)",
            "CREATE UNIQUE INDEX IF NOT EXISTS uq_customer_order_cart_id ON customer_order(cart_id)",
            "ALTER TABLE customer_order DROP CONSTRAINT IF EXISTS ck_customer_order_total_nonnegative",
            "ALTER TABLE customer_order DROP CONSTRAINT IF EXISTS customer_order_total_amount_check",
            "DO $migration$ BEGIN IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname='ck_customer_order_total_positive') THEN ALTER TABLE customer_order ADD CONSTRAINT ck_customer_order_total_positive CHECK (total_amount > 0) NOT VALID; END IF; END $migration$",
            "CREATE OR REPLACE FUNCTION set_updated_at() RETURNS TRIGGER LANGUAGE plpgsql AS $$ BEGIN NEW.updated_at := CURRENT_TIMESTAMP; RETURN NEW; END; $$",
            "DROP TRIGGER IF EXISTS trg_app_user_updated_at ON app_user",
            "CREATE TRIGGER trg_app_user_updated_at BEFORE UPDATE ON app_user FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DROP TRIGGER IF EXISTS trg_app_role_updated_at ON app_role",
            "CREATE TRIGGER trg_app_role_updated_at BEFORE UPDATE ON app_role FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DROP TRIGGER IF EXISTS trg_category_updated_at ON category",
            "CREATE TRIGGER trg_category_updated_at BEFORE UPDATE ON category FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DROP TRIGGER IF EXISTS trg_product_updated_at ON product",
            "CREATE TRIGGER trg_product_updated_at BEFORE UPDATE ON product FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DROP TRIGGER IF EXISTS trg_cart_updated_at ON cart",
            "CREATE TRIGGER trg_cart_updated_at BEFORE UPDATE ON cart FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DROP TRIGGER IF EXISTS trg_customer_order_updated_at ON customer_order",
            "CREATE TRIGGER trg_customer_order_updated_at BEFORE UPDATE ON customer_order FOR EACH ROW EXECUTE FUNCTION set_updated_at()",
            "DO $migration$ BEGIN IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname='fk_user_role_assigned_by') THEN ALTER TABLE user_role ADD CONSTRAINT fk_user_role_assigned_by FOREIGN KEY (assigned_by) REFERENCES app_user(id) ON DELETE SET NULL; END IF; END $migration$",
            "DO $migration$ BEGIN IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname='fk_customer_order_cart') THEN ALTER TABLE customer_order ADD CONSTRAINT fk_customer_order_cart FOREIGN KEY (cart_id) REFERENCES cart(id) ON DELETE RESTRICT; END IF; END $migration$"
        };

        foreach (var sql in statements)
        {
            await using var command = new NpgsqlCommand(sql, connection, tx);
            await command.ExecuteNonQueryAsync();
        }

        const string createRefreshTokens = "CREATE TABLE IF NOT EXISTS auth_refresh_token (id BIGINT GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,user_id BIGINT NOT NULL REFERENCES app_user(id) ON DELETE CASCADE,token_hash CHAR(64) NOT NULL UNIQUE,created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,expires_at TIMESTAMPTZ NOT NULL,revoked_at TIMESTAMPTZ,replaced_by_hash CHAR(64),created_ip VARCHAR(45),revoked_ip VARCHAR(45))";
        await using (var refreshTokens = new NpgsqlCommand(createRefreshTokens, connection, tx)) await refreshTokens.ExecuteNonQueryAsync();
        await using (var refreshIndex = new NpgsqlCommand("CREATE INDEX IF NOT EXISTS ix_refresh_token_user ON auth_refresh_token(user_id)", connection, tx)) await refreshIndex.ExecuteNonQueryAsync();
        await using (var expiryIndex = new NpgsqlCommand("CREATE INDEX IF NOT EXISTS ix_refresh_token_expiry ON auth_refresh_token(expires_at)", connection, tx)) await expiryIndex.ExecuteNonQueryAsync();

        const string rolesSql = "INSERT INTO app_role(name,description) VALUES ('Administrator','Администратор приложения'),('Customer','Покупатель') ON CONFLICT(name) DO NOTHING";
        const string categoriesSql = """
            INSERT INTO category(name,normalized_name) VALUES
              ('Сладкий мармелад','sweet'),('Кислый мармелад','sour'),('Мармелад в драже','coated-with-dragee'),
              ('Желейные бобы','jelly-beans'),('Острый мармелад','spicy'),('Мармеладные палочки','stix'),('Мармеладные полоски','stripes')
            ON CONFLICT(normalized_name) DO NOTHING
            """;
        await using (var roles = new NpgsqlCommand(rolesSql, connection, tx)) await roles.ExecuteNonQueryAsync();
        await using (var categories = new NpgsqlCommand(categoriesSql, connection, tx)) await categories.ExecuteNonQueryAsync();
        await tx.CommitAsync();
    }
}
