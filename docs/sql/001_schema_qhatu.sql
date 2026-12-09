-- ============================================================================
-- Qhatu — Esquema Inicial Multi-Tenant (PostgreSQL 17)
-- Nomenclatura: 100% Inglés en BD y entidades | UUIDv7 generado en .NET 10
-- Blindaje: FKs compuestas por university_id + RLS + EXCLUDE USING gist
-- ============================================================================

BEGIN;

-- Extensiones obligatorias
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE EXTENSION IF NOT EXISTS btree_gist;

-- ============================================================================
-- 1. Tablas Base (Tenancy, Sedes, Puntos de Encuentro y Categorías)
-- ============================================================================

CREATE TABLE universities (
    id              uuid            NOT NULL,
    name            varchar(150)    NOT NULL,
    acronym         varchar(20)     NOT NULL,
    allowed_domains jsonb           NOT NULL,
    is_active       boolean         NOT NULL DEFAULT false,
    created_at      timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_universities PRIMARY KEY (id),
    CONSTRAINT uq_universities_acronym UNIQUE (acronym)
);

CREATE TABLE campuses (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    name            varchar(120)    NOT NULL,
    address         varchar(250)    NOT NULL,
    is_active       boolean         NOT NULL DEFAULT true,

    CONSTRAINT pk_campuses PRIMARY KEY (id),
    CONSTRAINT fk_campuses_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT uq_campuses_university_id UNIQUE (university_id, id)
);

CREATE TABLE meeting_points (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    campus_id       uuid            NOT NULL,
    code            varchar(30)     NOT NULL,
    name            varchar(120)    NOT NULL,
    reference       varchar(200)    NOT NULL,
    is_active       boolean         NOT NULL DEFAULT true,

    CONSTRAINT pk_meeting_points PRIMARY KEY (id),
    CONSTRAINT fk_meeting_points_campus_tenant FOREIGN KEY (university_id, campus_id)
        REFERENCES campuses (university_id, id),
    CONSTRAINT uq_meeting_points_campus_code UNIQUE (campus_id, code),
    CONSTRAINT uq_meeting_points_tenant_id UNIQUE (university_id, campus_id, id)
);

CREATE TABLE categories (
    id      uuid            NOT NULL,
    name    varchar(80)     NOT NULL,
    slug    varchar(100)    NOT NULL,
    type    varchar(20)     NOT NULL,

    CONSTRAINT pk_categories PRIMARY KEY (id),
    CONSTRAINT uq_categories_slug UNIQUE (slug),
    CONSTRAINT ck_categories_type CHECK (type IN ('Product', 'Academic', 'Service'))
);

-- ============================================================================
-- 2. Usuarios, Perfiles Estudiantiles y Tokens de Verificación
-- ============================================================================

CREATE TABLE users (
    id                  uuid            NOT NULL,
    institutional_email varchar(180)    NOT NULL,
    email_verified      boolean         NOT NULL DEFAULT false,
    password_hash       text            NOT NULL,
    role                varchar(30)     NOT NULL,
    is_active           boolean         NOT NULL DEFAULT true,
    privacy_accepted_at timestamptz     NOT NULL DEFAULT now(),
    terms_version       varchar(20)     NOT NULL DEFAULT '1.0',
    anonymized_at       timestamptz     NULL,
    created_at          timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_users PRIMARY KEY (id),
    CONSTRAINT uq_users_institutional_email UNIQUE (institutional_email),
    CONSTRAINT ck_users_role CHECK (role IN ('Student', 'Admin'))
);

CREATE TABLE student_profiles (
    user_id             uuid            NOT NULL,
    university_id       uuid            NOT NULL,
    student_code        varchar(30)     NOT NULL,
    full_name           varchar(150)    NOT NULL,
    career              varchar(120)    NOT NULL,
    default_campus_id   uuid            NOT NULL,
    reputation_score    numeric(3,2)    NOT NULL DEFAULT 5.00,
    missed_appointments integer         NOT NULL DEFAULT 0,
    blocked_until       timestamptz     NULL,

    CONSTRAINT pk_student_profiles PRIMARY KEY (user_id),
    CONSTRAINT fk_student_profiles_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT fk_student_profiles_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_student_profiles_campus_tenant FOREIGN KEY (university_id, default_campus_id)
        REFERENCES campuses (university_id, id),
    CONSTRAINT uq_student_profiles_univ_code UNIQUE (university_id, student_code),
    CONSTRAINT ck_student_profiles_reputation CHECK (reputation_score BETWEEN 0 AND 5),
    CONSTRAINT ck_student_profiles_missed CHECK (missed_appointments >= 0)
);

CREATE TABLE verification_tokens (
    id          uuid        NOT NULL,
    user_id     uuid        NOT NULL,
    token_type  varchar(30) NOT NULL,
    token_hash  varchar(64) NOT NULL,
    expires_at  timestamptz NOT NULL,
    used_at     timestamptz NULL,
    created_at  timestamptz NOT NULL DEFAULT now(),

    CONSTRAINT pk_verification_tokens PRIMARY KEY (id),
    CONSTRAINT fk_verification_tokens_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT uq_verification_tokens_hash UNIQUE (token_hash),
    CONSTRAINT ck_verification_tokens_type CHECK (token_type IN ('EmailVerification', 'PasswordReset')),
    CONSTRAINT ck_verification_tokens_expiry CHECK (expires_at > created_at)
);

-- ============================================================================
-- 3. Productos, Imágenes y Favoritos
-- ============================================================================

CREATE TABLE products (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    seller_id       uuid            NOT NULL,
    category_id     uuid            NOT NULL,
    campus_id       uuid            NOT NULL,
    title           varchar(160)    NOT NULL,
    description     text            NOT NULL,
    price           numeric(10,2)   NOT NULL,
    stock           integer         NOT NULL,
    status          varchar(20)     NOT NULL,
    created_at      timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_products PRIMARY KEY (id),
    CONSTRAINT fk_products_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_products_seller FOREIGN KEY (seller_id)
        REFERENCES users (id),
    CONSTRAINT fk_products_category FOREIGN KEY (category_id)
        REFERENCES categories (id),
    CONSTRAINT fk_products_campus_tenant FOREIGN KEY (university_id, campus_id)
        REFERENCES campuses (university_id, id),
    CONSTRAINT ck_products_price CHECK (price > 0),
    CONSTRAINT ck_products_stock CHECK (stock >= 0),
    CONSTRAINT ck_products_status CHECK (status IN ('Draft', 'Active', 'Paused', 'OutOfStock', 'Deleted'))
);

CREATE TABLE product_images (
    id              uuid            NOT NULL,
    product_id      uuid            NOT NULL,
    r2_object_key   varchar(300)    NOT NULL,
    public_url      varchar(500)    NOT NULL,
    is_primary      boolean         NOT NULL DEFAULT false,
    sort_order      smallint        NOT NULL DEFAULT 1,

    CONSTRAINT pk_product_images PRIMARY KEY (id),
    CONSTRAINT fk_product_images_product FOREIGN KEY (product_id)
        REFERENCES products (id) ON DELETE CASCADE,
    CONSTRAINT uq_product_images_r2_key UNIQUE (r2_object_key),
    CONSTRAINT uq_product_images_order UNIQUE (product_id, sort_order),
    CONSTRAINT ck_product_images_order CHECK (sort_order BETWEEN 1 AND 5)
);

CREATE TABLE favorites (
    user_id         uuid        NOT NULL,
    product_id      uuid        NOT NULL,
    university_id   uuid        NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),

    CONSTRAINT pk_favorites PRIMARY KEY (user_id, product_id),
    CONSTRAINT fk_favorites_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT fk_favorites_product FOREIGN KEY (product_id)
        REFERENCES products (id) ON DELETE CASCADE,
    CONSTRAINT fk_favorites_university FOREIGN KEY (university_id)
        REFERENCES universities (id)
);

-- ============================================================================
-- 4. Carritos (No reservan stock)
-- ============================================================================

CREATE TABLE carts (
    id          uuid        NOT NULL,
    user_id     uuid        NOT NULL,
    updated_at  timestamptz NOT NULL DEFAULT now(),

    CONSTRAINT pk_carts PRIMARY KEY (id),
    CONSTRAINT uq_carts_user UNIQUE (user_id),
    CONSTRAINT fk_carts_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE
);

CREATE TABLE cart_items (
    id          uuid    NOT NULL,
    cart_id     uuid    NOT NULL,
    product_id  uuid    NOT NULL,
    quantity    integer NOT NULL,

    CONSTRAINT pk_cart_items PRIMARY KEY (id),
    CONSTRAINT fk_cart_items_cart FOREIGN KEY (cart_id)
        REFERENCES carts (id) ON DELETE CASCADE,
    CONSTRAINT fk_cart_items_product FOREIGN KEY (product_id)
        REFERENCES products (id) ON DELETE CASCADE,
    CONSTRAINT uq_cart_items_cart_product UNIQUE (cart_id, product_id),
    CONSTRAINT ck_cart_items_quantity CHECK (quantity > 0)
);

-- ============================================================================
-- 5. Disponibilidad de Vendedor, Pedidos, Citas y Trazabilidad
-- ============================================================================

CREATE TABLE seller_availabilities (
    id              uuid        NOT NULL,
    university_id   uuid        NOT NULL,
    seller_id       uuid        NOT NULL,
    campus_id       uuid        NOT NULL,
    day_of_week     smallint    NOT NULL,
    start_time      time        NOT NULL,
    end_time        time        NOT NULL,
    is_active       boolean     NOT NULL DEFAULT true,

    CONSTRAINT pk_seller_availabilities PRIMARY KEY (id),
    CONSTRAINT fk_seller_availabilities_seller FOREIGN KEY (seller_id)
        REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT fk_seller_availabilities_campus_tenant FOREIGN KEY (university_id, campus_id)
        REFERENCES campuses (university_id, id),
    CONSTRAINT ck_seller_availabilities_day CHECK (day_of_week BETWEEN 1 AND 7),
    CONSTRAINT ck_seller_availabilities_time CHECK (end_time > start_time),
    CONSTRAINT ex_seller_availabilities_no_overlap EXCLUDE USING gist (
        seller_id WITH =,
        campus_id WITH =,
        day_of_week WITH =,
        int4range(
            EXTRACT(EPOCH FROM start_time)::int,
            EXTRACT(EPOCH FROM end_time)::int,
            '[)'
        ) WITH &&
    ) WHERE (is_active = true)
);

CREATE TABLE orders (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    campus_id       uuid            NOT NULL,
    buyer_id        uuid            NOT NULL,
    seller_id       uuid            NOT NULL,
    total           numeric(10,2)   NOT NULL,
    payment_method  varchar(20)     NOT NULL,
    status          varchar(25)     NOT NULL,
    created_at      timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_orders PRIMARY KEY (id),
    CONSTRAINT fk_orders_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_orders_campus_tenant FOREIGN KEY (university_id, campus_id)
        REFERENCES campuses (university_id, id),
    CONSTRAINT fk_orders_buyer FOREIGN KEY (buyer_id)
        REFERENCES users (id),
    CONSTRAINT fk_orders_seller FOREIGN KEY (seller_id)
        REFERENCES users (id),
    CONSTRAINT ck_orders_distinct_participants CHECK (buyer_id <> seller_id),
    CONSTRAINT ck_orders_total CHECK (total > 0),
    CONSTRAINT ck_orders_payment_method CHECK (payment_method IN ('Yape', 'Plin', 'Cash', 'Card')),
    CONSTRAINT ck_orders_status CHECK (status IN ('PendingAppointment', 'Confirmed', 'Delivered', 'Cancelled')),
    CONSTRAINT uq_orders_univ_seller_id UNIQUE (university_id, seller_id, id)
);

CREATE TABLE order_items (
    id          uuid            NOT NULL,
    order_id    uuid            NOT NULL,
    product_id  uuid            NOT NULL,
    quantity    integer         NOT NULL,
    unit_price  numeric(10,2)   NOT NULL,

    CONSTRAINT pk_order_items PRIMARY KEY (id),
    CONSTRAINT fk_order_items_order FOREIGN KEY (order_id)
        REFERENCES orders (id) ON DELETE RESTRICT,
    CONSTRAINT fk_order_items_product FOREIGN KEY (product_id)
        REFERENCES products (id) ON DELETE RESTRICT,
    CONSTRAINT ck_order_items_quantity CHECK (quantity > 0),
    CONSTRAINT ck_order_items_unit_price CHECK (unit_price > 0)
);

CREATE TABLE order_status_history (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    order_id        uuid            NOT NULL,
    previous_status varchar(25)     NULL,
    new_status      varchar(25)     NOT NULL,
    actor_id        uuid            NOT NULL,
    reason          varchar(250)    NULL,
    created_at      timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_order_status_history PRIMARY KEY (id),
    CONSTRAINT fk_order_status_history_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_order_status_history_order FOREIGN KEY (order_id)
        REFERENCES orders (id) ON DELETE RESTRICT,
    CONSTRAINT fk_order_status_history_actor FOREIGN KEY (actor_id)
        REFERENCES users (id),
    CONSTRAINT ck_order_status_history_prev CHECK (
        previous_status IS NULL
        OR previous_status IN ('PendingAppointment', 'Confirmed', 'Delivered', 'Cancelled')
    ),
    CONSTRAINT ck_order_status_history_new CHECK (
        new_status IN ('PendingAppointment', 'Confirmed', 'Delivered', 'Cancelled')
    )
);

CREATE TABLE appointments (
    id                  uuid            NOT NULL,
    order_id            uuid            NOT NULL,
    university_id       uuid            NOT NULL,
    seller_id           uuid            NOT NULL,
    campus_id           uuid            NOT NULL,
    meeting_point_id    uuid            NOT NULL,
    starts_at           timestamptz     NOT NULL,
    ends_at             timestamptz     NOT NULL,
    otp_hash            varchar(64)     NOT NULL,
    otp_ciphertext      text            NOT NULL,
    otp_expires_at      timestamptz     NOT NULL,
    failed_attempts     smallint        NOT NULL DEFAULT 0,
    status              varchar(20)     NOT NULL,

    CONSTRAINT pk_appointments PRIMARY KEY (id),
    CONSTRAINT uq_appointments_order UNIQUE (order_id),
    CONSTRAINT fk_appointments_order_seller_tenant FOREIGN KEY (university_id, seller_id, order_id)
        REFERENCES orders (university_id, seller_id, id) ON DELETE RESTRICT,
    CONSTRAINT fk_appointments_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_appointments_seller FOREIGN KEY (seller_id)
        REFERENCES users (id),
    CONSTRAINT fk_appointments_meeting_point_tenant FOREIGN KEY (university_id, campus_id, meeting_point_id)
        REFERENCES meeting_points (university_id, campus_id, id),
    CONSTRAINT ck_appointments_time_range CHECK (ends_at > starts_at),
    CONSTRAINT ck_appointments_failed_attempts CHECK (failed_attempts BETWEEN 0 AND 5),
    CONSTRAINT ck_appointments_status CHECK (status IN ('Pending', 'Confirmed', 'Completed', 'NoShow')),
    CONSTRAINT ex_appointments_no_seller_overlap EXCLUDE USING gist (
        seller_id WITH =,
        tstzrange(starts_at, ends_at, '[)') WITH &&
    ) WHERE (status = 'Confirmed')
);

CREATE TABLE user_penalties (
    id              uuid            NOT NULL,
    university_id   uuid            NOT NULL,
    user_id         uuid            NOT NULL,
    appointment_id  uuid            NULL,
    reason          varchar(200)    NOT NULL,
    score_delta     numeric(3,2)    NOT NULL,
    blocked_until   timestamptz     NULL,
    created_at      timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_user_penalties PRIMARY KEY (id),
    CONSTRAINT fk_user_penalties_university FOREIGN KEY (university_id)
        REFERENCES universities (id),
    CONSTRAINT fk_user_penalties_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE,
    CONSTRAINT fk_user_penalties_appointment FOREIGN KEY (appointment_id)
        REFERENCES appointments (id) ON DELETE SET NULL,
    CONSTRAINT ck_user_penalties_score_delta CHECK (score_delta BETWEEN -5.00 AND 5.00)
);

-- ============================================================================
-- 6. Entidades Preparadas para Fase 2 (Notificaciones y Reviews)
-- ============================================================================

CREATE TABLE notifications (
    id          uuid            NOT NULL,
    user_id     uuid            NOT NULL,
    type        varchar(40)     NOT NULL,
    title       varchar(140)    NOT NULL,
    message     text            NOT NULL,
    is_read     boolean         NOT NULL DEFAULT false,
    created_at  timestamptz     NOT NULL DEFAULT now(),

    CONSTRAINT pk_notifications PRIMARY KEY (id),
    CONSTRAINT fk_notifications_user FOREIGN KEY (user_id)
        REFERENCES users (id) ON DELETE CASCADE
);

CREATE TABLE reviews (
    id                  uuid        NOT NULL,
    product_id          uuid        NOT NULL,
    author_id           uuid        NOT NULL,
    order_id            uuid        NOT NULL,
    parent_review_id    uuid        NULL,
    rating              smallint    NOT NULL,
    comment             text        NULL,
    created_at          timestamptz NOT NULL DEFAULT now(),

    CONSTRAINT pk_reviews PRIMARY KEY (id),
    CONSTRAINT fk_reviews_product FOREIGN KEY (product_id)
        REFERENCES products (id) ON DELETE CASCADE,
    CONSTRAINT fk_reviews_author FOREIGN KEY (author_id)
        REFERENCES users (id),
    CONSTRAINT fk_reviews_order FOREIGN KEY (order_id)
        REFERENCES orders (id),
    CONSTRAINT fk_reviews_parent FOREIGN KEY (parent_review_id)
        REFERENCES reviews (id),
    CONSTRAINT uq_reviews_order_product_author UNIQUE (order_id, product_id, author_id),
    CONSTRAINT ck_reviews_rating CHECK (rating BETWEEN 1 AND 5)
);

-- ============================================================================
-- 7. Índices de Rendimiento (Picos 12 PM - 2 PM)
-- ============================================================================

CREATE INDEX ix_campuses_university_active
    ON campuses (university_id, is_active);

CREATE INDEX ix_meeting_points_campus_active
    ON meeting_points (university_id, campus_id, is_active);

CREATE INDEX ix_student_profiles_univ_campus
    ON student_profiles (university_id, default_campus_id);

CREATE INDEX ix_verification_tokens_user_type
    ON verification_tokens (user_id, token_type, created_at DESC)
    WHERE used_at IS NULL;

CREATE INDEX ix_products_univ_campus_cat_status
    ON products (university_id, campus_id, category_id, status);

CREATE INDEX ix_products_catalog_active
    ON products (university_id, campus_id, category_id, created_at DESC)
    INCLUDE (title, price, seller_id)
    WHERE status = 'Active' AND stock > 0;

CREATE INDEX ix_products_catalog_campus_recent
    ON products (university_id, campus_id, created_at DESC)
    INCLUDE (title, price, category_id, seller_id)
    WHERE status = 'Active' AND stock > 0;

CREATE INDEX ix_products_catalog_univ_recent
    ON products (university_id, created_at DESC)
    INCLUDE (title, price, category_id, campus_id, seller_id)
    WHERE status = 'Active' AND stock > 0;

CREATE INDEX ix_products_title_trgm
    ON products USING GIN (title gin_trgm_ops)
    WHERE status = 'Active' AND stock > 0;

CREATE INDEX ix_products_seller_status
    ON products (university_id, seller_id, status);

CREATE UNIQUE INDEX uq_product_images_primary
    ON product_images (product_id)
    WHERE is_primary = true;

CREATE INDEX ix_favorites_product_id
    ON favorites (product_id);

CREATE INDEX ix_favorites_user_recent
    ON favorites (university_id, user_id, created_at DESC);

CREATE INDEX ix_cart_items_product_id
    ON cart_items (product_id);

CREATE INDEX ix_seller_availabilities_lookup
    ON seller_availabilities (university_id, seller_id, campus_id, day_of_week)
    WHERE is_active = true;

CREATE INDEX ix_orders_univ_buyer_date
    ON orders (university_id, buyer_id, created_at DESC);

CREATE INDEX ix_orders_univ_seller_date
    ON orders (university_id, seller_id, created_at DESC);

CREATE INDEX ix_orders_univ_campus_status
    ON orders (university_id, campus_id, status);

CREATE INDEX ix_order_items_order_id
    ON order_items (order_id);

CREATE INDEX ix_order_items_product_id
    ON order_items (product_id);

CREATE INDEX ix_order_status_history_order_date
    ON order_status_history (order_id, created_at DESC);

CREATE INDEX ix_order_status_history_actor
    ON order_status_history (actor_id);

CREATE INDEX ix_appointments_campus_time_active
    ON appointments (university_id, campus_id, starts_at, status)
    WHERE status IN ('Pending', 'Confirmed');

CREATE INDEX ix_appointments_seller_time_active
    ON appointments (seller_id, starts_at)
    WHERE status IN ('Pending', 'Confirmed');

CREATE INDEX ix_appointments_meeting_point
    ON appointments (meeting_point_id);

CREATE INDEX ix_user_penalties_user_date
    ON user_penalties (university_id, user_id, created_at DESC);

CREATE INDEX ix_user_penalties_appointment
    ON user_penalties (appointment_id)
    WHERE appointment_id IS NOT NULL;

CREATE INDEX ix_notifications_user_unread
    ON notifications (user_id, created_at DESC)
    WHERE is_read = false;

CREATE INDEX ix_reviews_product_date
    ON reviews (product_id, created_at DESC);

-- ============================================================================
-- 7.1 Auditoría de Seguridad (Append-Only, sin PII cruda)
-- ============================================================================

CREATE TABLE security_audit_logs (
    id              uuid        NOT NULL,
    university_id   uuid        NULL,
    user_id         uuid        NULL,
    event_type      varchar(60) NOT NULL,
    resource_type   varchar(40) NULL,
    resource_id     uuid        NULL,
    outcome         varchar(20) NOT NULL,
    ip_hash         varchar(64) NULL,
    metadata        jsonb       NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),

    CONSTRAINT pk_security_audit_logs PRIMARY KEY (id),
    CONSTRAINT ck_security_audit_outcome CHECK (outcome IN ('Success', 'Denied', 'Blocked', 'Failure'))
);

CREATE INDEX ix_security_audit_logs_created_at
    ON security_audit_logs (created_at DESC);

CREATE INDEX ix_security_audit_logs_user_event
    ON security_audit_logs (user_id, event_type, created_at DESC)
    WHERE user_id IS NOT NULL;

CREATE INDEX ix_security_audit_logs_univ_date
    ON security_audit_logs (university_id, created_at DESC)
    WHERE university_id IS NOT NULL;

-- ============================================================================
-- 8. Row-Level Security (RLS) Multi-Tenant por university_id
-- Nota: Ejecutar siempre dentro de una transacción:
--   SELECT set_config('app.current_university_id', '<uuid>', true);
-- ============================================================================

ALTER TABLE campuses ENABLE ROW LEVEL SECURITY;
ALTER TABLE campuses FORCE ROW LEVEL SECURITY;
ALTER TABLE meeting_points ENABLE ROW LEVEL SECURITY;
ALTER TABLE meeting_points FORCE ROW LEVEL SECURITY;
ALTER TABLE student_profiles ENABLE ROW LEVEL SECURITY;
ALTER TABLE student_profiles FORCE ROW LEVEL SECURITY;
ALTER TABLE products ENABLE ROW LEVEL SECURITY;
ALTER TABLE products FORCE ROW LEVEL SECURITY;
ALTER TABLE favorites ENABLE ROW LEVEL SECURITY;
ALTER TABLE favorites FORCE ROW LEVEL SECURITY;
ALTER TABLE seller_availabilities ENABLE ROW LEVEL SECURITY;
ALTER TABLE seller_availabilities FORCE ROW LEVEL SECURITY;
ALTER TABLE orders ENABLE ROW LEVEL SECURITY;
ALTER TABLE orders FORCE ROW LEVEL SECURITY;
ALTER TABLE order_status_history ENABLE ROW LEVEL SECURITY;
ALTER TABLE order_status_history FORCE ROW LEVEL SECURITY;
ALTER TABLE appointments ENABLE ROW LEVEL SECURITY;
ALTER TABLE appointments FORCE ROW LEVEL SECURITY;
ALTER TABLE user_penalties ENABLE ROW LEVEL SECURITY;
ALTER TABLE user_penalties FORCE ROW LEVEL SECURITY;

CREATE POLICY rls_campuses_tenant ON campuses
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_meeting_points_tenant ON meeting_points
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_student_profiles_tenant ON student_profiles
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_products_tenant ON products
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_favorites_tenant ON favorites
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_seller_availabilities_tenant ON seller_availabilities
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_orders_tenant ON orders
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_order_status_history_tenant ON order_status_history
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_appointments_tenant ON appointments
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

CREATE POLICY rls_user_penalties_tenant ON user_penalties
    FOR ALL
    USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
    WITH CHECK (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid));

-- ============================================================================
-- 9. Principio de Mínimo Privilegio (Rol Runtime qhatu_app)
-- Ejecutar con usuario migrador/admin al aprovisionar la instancia:
--   CREATE ROLE qhatu_app WITH LOGIN PASSWORD '<STRONG_SECRET>' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
--   GRANT USAGE ON SCHEMA public TO qhatu_app;
--   GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO qhatu_app;
--   REVOKE UPDATE, DELETE ON security_audit_logs FROM qhatu_app;
-- ============================================================================

COMMIT;
