# 04 — Dominio y Modelo de Datos (PostgreSQL 17)

> Documento de referencia técnica (Diátaxis: *Reference*). Define el modelo relacional de **Qhatu** para **PostgreSQL 17** (local y Neon/Supabase), estandarizado **100% en inglés** (`snake_case` en BD, PascalCase en C#), con soporte **Multi-Tenant por Universidad** (`university_id`) blindado mediante **FKs compuestas** y **Row-Level Security (RLS)**.

---

## 1. Convenciones Globales de Base de Datos

- **Idioma de Esquema y Código:** 100% Inglés en tablas, columnas, índices, constraints y entidades C# (elimina inconsistencias híbridas).
- **Claves Primarias (`id`):** `uuid` generados desde la aplicación con **UUIDv7** (`Guid.CreateVersion7()` en .NET 10) para ordenamiento cronológico nativo sin fragmentación de índices B-tree.
- **Fechas y Horas:** Siempre `timestamptz` en PostgreSQL (`DateTimeOffset` en C#). Horarios recurrentes de disponibilidad en `time`.
- **Montos Monetarios:** Siempre `numeric(10,2)` (`decimal` en C#). Prohibido `float` o `double`.
- **Concurrencia Optimista:** Columna de sistema `xmin` (`xid`) mapeada en EF Core con `.IsRowVersion()` en `products` y `appointments`.
- **Script DDL Ejecutable:** [001_schema_qhatu.sql](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/sql/001_schema_qhatu.sql).

---

## 2. Diagrama Entidad-Relación (ER)

```mermaid
erDiagram
    UNIVERSITY ||--o{ CAMPUS : "has"
    UNIVERSITY ||--o{ STUDENT_PROFILE : "belongs to"
    CAMPUS ||--o{ MEETING_POINT : "defines"
    CAMPUS ||--o{ STUDENT_PROFILE : "default campus"
    CAMPUS ||--o{ PRODUCT : "located at"
    CAMPUS ||--o{ SELLER_AVAILABILITY : "available at"
    CAMPUS ||--o{ ORDER : "delivered at"

    USER ||--|| STUDENT_PROFILE : "owns"
    USER ||--o{ VERIFICATION_TOKEN : "verifies"
    USER ||--o{ PRODUCT : "sells"
    USER ||--o{ FAVORITE : "saves"
    USER ||--o| CART : "owns"
    USER ||--o{ SELLER_AVAILABILITY : "publishes"
    USER ||--o{ ORDER : "buys"
    USER ||--o{ ORDER : "sells"
    USER ||--o{ USER_PENALTY : "receives"
    USER ||--o{ NOTIFICATION : "receives"
    USER ||--o{ REVIEW : "writes"

    CATEGORY ||--o{ PRODUCT : "classifies"
    PRODUCT ||--o{ PRODUCT_IMAGE : "has"
    PRODUCT ||--o{ FAVORITE : "saved in"
    PRODUCT ||--o{ CART_ITEM : "referenced in"
    PRODUCT ||--o{ ORDER_ITEM : "sold in"
    PRODUCT ||--o{ REVIEW : "receives"

    CART ||--o{ CART_ITEM : "contains"
    ORDER ||--|{ ORDER_ITEM : "contains"
    ORDER ||--o{ ORDER_STATUS_HISTORY : "tracks"
    ORDER ||--|| APPOINTMENT : "schedules"
    MEETING_POINT ||--o{ APPOINTMENT : "hosts"
    APPOINTMENT ||--o{ USER_PENALTY : "triggers"
```

---

## 3. Especificación Detallada de Entidades

### 3.1 `universities`, `campuses`, `meeting_points` y `categories`

#### `universities` (Tenancy Multi-Universidad)
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `name` | `varchar(150)` | `NOT NULL` (ej. `"Universidad Tecnológica del Perú"`) |
| `acronym` | `varchar(20)` | `NOT NULL`, `UNIQUE` (ej. `"UTP"`) |
| `allowed_domains` | `jsonb` | `NOT NULL` (ej. `["utp.edu.pe"]`) |
| `is_active` | `boolean` | `NOT NULL DEFAULT false` (`true` solo para UTP en MVP) |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `campuses`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `name` | `varchar(120)` | `NOT NULL` (ej. `"Lima Centro"`, `"Lima Norte"`, `"Arequipa"`) |
| `address` | `varchar(250)` | `NOT NULL` |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` |

- **Restricción única compuesta:** `UNIQUE (university_id, id)` (habilita FKs compuestas anti-fugas multi-tenant).

#### `meeting_points` *(Normalizado desde `jsonb` para integridad referencial en citas)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL` |
| `campus_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, campus_id)` -> `campuses(university_id, id)` |
| `code` | `varchar(30)` | `NOT NULL` (ej. `"CAF-P1"`) |
| `name` | `varchar(120)` | `NOT NULL` (ej. `"Cafetería Pabellón A"`) |
| `reference` | `varchar(200)` | `NOT NULL` (ej. `"Junto a cajas"`) |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` |

- **Restricciones únicas:** `UNIQUE (campus_id, code)` y `UNIQUE (university_id, campus_id, id)`.

#### `categories`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `name` | `varchar(80)` | `NOT NULL` |
| `slug` | `varchar(100)` | `NOT NULL`, `UNIQUE` |
| `type` | `varchar(20)` | `NOT NULL`, `CHECK (type IN ('Product', 'Academic', 'Service'))` |

---

### 3.2 `users`, `student_profiles` y `verification_tokens`

#### `users`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `institutional_email` | `varchar(180)` | `NOT NULL`, `UNIQUE` (validado contra `universities.allowed_domains`) |
| `email_verified` | `boolean` | `NOT NULL DEFAULT false` (obligatorio `true` para publicar o reservar) |
| `password_hash` | `text` | `NOT NULL` (Argon2id / PBKDF2-SHA256) |
| `role` | `varchar(30)` | `NOT NULL`, `CHECK (role IN ('Student', 'Admin'))` |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `student_profiles`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `user_id` | `uuid` | PK, FK -> `users.id` (`ON DELETE CASCADE`) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `student_code` | `varchar(30)` | `NOT NULL` |
| `full_name` | `varchar(150)` | `NOT NULL` |
| `career` | `varchar(120)` | `NOT NULL` |
| `default_campus_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, default_campus_id)` -> `campuses(university_id, id)` |
| `reputation_score` | `numeric(3,2)` | `NOT NULL DEFAULT 5.00`, `CHECK (reputation_score BETWEEN 0 AND 5)` |
| `missed_appointments` | `integer` | `NOT NULL DEFAULT 0`, `CHECK (missed_appointments >= 0)` |
| `blocked_until` | `timestamptz` | `NULL` (suspensión temporal automática tras 2 *No-Shows*) |

- **Restricción única:** `UNIQUE (university_id, student_code)`.

#### `verification_tokens` *(Auditoría y expiración de verificación `@utp.edu.pe` y resets)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `user_id` | `uuid` | `NOT NULL`, FK -> `users.id` (`ON DELETE CASCADE`) |
| `token_type` | `varchar(30)` | `NOT NULL`, `CHECK (token_type IN ('EmailVerification', 'PasswordReset'))` |
| `token_hash` | `varchar(64)` | `NOT NULL`, `UNIQUE` |
| `expires_at` | `timestamptz` | `NOT NULL`, `CHECK (expires_at > created_at)` |
| `used_at` | `timestamptz` | `NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

---

### 3.3 `products`, `product_images` y `favorites`

#### `products`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `seller_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `category_id` | `uuid` | `NOT NULL`, FK -> `categories.id` |
| `campus_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, campus_id)` -> `campuses(university_id, id)` |
| `title` | `varchar(160)` | `NOT NULL` |
| `description` | `text` | `NOT NULL` |
| `price` | `numeric(10,2)` | `NOT NULL`, `CHECK (price > 0)` |
| `stock` | `integer` | `NOT NULL`, `CHECK (stock >= 0)` |
| `status` | `varchar(20)` | `NOT NULL`, `CHECK (status IN ('Draft', 'Active', 'Paused', 'OutOfStock', 'Deleted'))` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |
| `xmin` | `xid` | Columna de sistema PostgreSQL (`IsRowVersion()`) |

#### `product_images`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `product_id` | `uuid` | `NOT NULL`, FK -> `products.id` (`ON DELETE CASCADE`) |
| `r2_object_key` | `varchar(300)` | `NOT NULL`, `UNIQUE` |
| `public_url` | `varchar(500)` | `NOT NULL` |
| `is_primary` | `boolean` | `NOT NULL DEFAULT false` |
| `sort_order` | `smallint` | `NOT NULL DEFAULT 1`, `CHECK (sort_order BETWEEN 1 AND 5)` |

- **Restricciones únicas:** `UNIQUE (product_id, sort_order)` e índice único parcial `uq_product_images_primary ON product_images (product_id) WHERE is_primary = true`.

#### `favorites` *(Tabla intermedia N:M `users` ↔ `products`)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `user_id` | `uuid` | PK compuesta, FK -> `users.id` (`ON DELETE CASCADE`) |
| `product_id` | `uuid` | PK compuesta, FK -> `products.id` (`ON DELETE CASCADE`) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` (RLS) |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

---

### 3.4 `carts` y `cart_items`
> **Regla de Negocio:** El carrito es persistente pero **no reserva stock**.

#### `carts`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `user_id` | `uuid` | `NOT NULL`, `UNIQUE`, FK -> `users.id` (`ON DELETE CASCADE`) |
| `updated_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `cart_items`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `cart_id` | `uuid` | `NOT NULL`, FK -> `carts.id` (`ON DELETE CASCADE`) |
| `product_id` | `uuid` | `NOT NULL`, FK -> `products.id` (`ON DELETE CASCADE`) |
| `quantity` | `integer` | `NOT NULL`, `CHECK (quantity > 0)` |

- **Restricción única:** `UNIQUE (cart_id, product_id)`.

---

### 3.5 `seller_availabilities`, `orders`, `order_items`, `order_status_history`, `appointments` y `user_penalties`

#### `seller_availabilities` *(Bloques horarios del vendedor por sede)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL` |
| `seller_id` | `uuid` | `NOT NULL`, FK -> `users.id` (`ON DELETE CASCADE`) |
| `campus_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, campus_id)` -> `campuses(university_id, id)` |
| `day_of_week` | `smallint` | `NOT NULL`, `CHECK (day_of_week BETWEEN 1 AND 7)` |
| `start_time` | `time` | `NOT NULL` |
| `end_time` | `time` | `NOT NULL`, `CHECK (end_time > start_time)` |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` |

#### `orders`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `campus_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, campus_id)` -> `campuses(university_id, id)` |
| `buyer_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `seller_id` | `uuid` | `NOT NULL`, FK -> `users.id`, `CHECK (buyer_id <> seller_id)` |
| `total` | `numeric(10,2)` | `NOT NULL`, `CHECK (total > 0)` (calculado server-side) |
| `payment_method` | `varchar(20)` | `NOT NULL`, `CHECK (payment_method IN ('Yape', 'Plin', 'Cash', 'Card'))` |
| `status` | `varchar(25)` | `NOT NULL`, `CHECK (status IN ('PendingAppointment', 'Confirmed', 'Delivered', 'Cancelled'))` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `order_items`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `order_id` | `uuid` | `NOT NULL`, FK -> `orders.id` (`ON DELETE CASCADE`) |
| `product_id` | `uuid` | `NOT NULL`, FK -> `products.id` (`ON DELETE RESTRICT`) |
| `quantity` | `integer` | `NOT NULL`, `CHECK (quantity > 0)` |
| `unit_price` | `numeric(10,2)` | `NOT NULL`, `CHECK (unit_price > 0)` (snapshot histórico) |

#### `order_status_history` *(Auditoría de transiciones contraentrega)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `order_id` | `uuid` | `NOT NULL`, FK -> `orders.id` (`ON DELETE CASCADE`) |
| `previous_status` | `varchar(25)` | `NULL` |
| `new_status` | `varchar(25)` | `NOT NULL` |
| `actor_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `reason` | `varchar(250)` | `NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `appointments`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `order_id` | `uuid` | `NOT NULL`, `UNIQUE`, FK -> `orders.id` (`ON DELETE CASCADE`) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `seller_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `campus_id` | `uuid` | `NOT NULL` |
| `meeting_point_id` | `uuid` | `NOT NULL`, FK compuesta `(university_id, campus_id, meeting_point_id)` -> `meeting_points(university_id, campus_id, id)` |
| `starts_at` | `timestamptz` | `NOT NULL` |
| `ends_at` | `timestamptz` | `NOT NULL`, `CHECK (ends_at > starts_at)` |
| `otp_qr_code` | `varchar(64)` | `NOT NULL` |
| `otp_expires_at` | `timestamptz` | `NOT NULL` |
| `failed_attempts` | `smallint` | `NOT NULL DEFAULT 0`, `CHECK (failed_attempts BETWEEN 0 AND 5)` |
| `status` | `varchar(20)` | `NOT NULL`, `CHECK (status IN ('Pending', 'Confirmed', 'Completed', 'NoShow'))` |
| `xmin` | `xid` | Columna de sistema PostgreSQL (`IsRowVersion()`) |

- **Restricción anti-solapamiento (requiere `btree_gist`):** `EXCLUDE USING gist (seller_id WITH =, tstzrange(starts_at, ends_at, '[)') WITH &&) WHERE (status = 'Confirmed')`.

#### `user_penalties` *(Historial de penalizaciones por No-Show o reportes)*
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` |
| `user_id` | `uuid` | `NOT NULL`, FK -> `users.id` (`ON DELETE CASCADE`) |
| `appointment_id` | `uuid` | `NULL`, FK -> `appointments.id` (`ON DELETE SET NULL`) |
| `reason` | `varchar(200)` | `NOT NULL` |
| `score_delta` | `numeric(3,2)` | `NOT NULL` |
| `blocked_until` | `timestamptz` | `NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

---

### 3.6 Entidades Preparadas para Fase 2 (`notifications` y `reviews`)

#### `notifications`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `user_id` | `uuid` | `NOT NULL`, FK -> `users.id` (`ON DELETE CASCADE`) |
| `type` | `varchar(40)` | `NOT NULL` |
| `title` | `varchar(140)` | `NOT NULL` |
| `message` | `text` | `NOT NULL` |
| `is_read` | `boolean` | `NOT NULL DEFAULT false` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

#### `reviews`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `product_id` | `uuid` | `NOT NULL`, FK -> `products.id` (`ON DELETE CASCADE`) |
| `author_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `order_id` | `uuid` | `NOT NULL`, FK -> `orders.id` |
| `parent_review_id` | `uuid` | `NULL`, FK -> `reviews.id` (respuestas anidadas diferidas a Fase 2) |
| `rating` | `smallint` | `NOT NULL`, `CHECK (rating BETWEEN 1 AND 5)` |
| `comment` | `text` | `NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

- **Restricción única:** `UNIQUE (order_id, product_id, author_id)`.

---

## 4. Aislamiento Multi-Tenant con Row-Level Security (RLS)

Todas las tablas con `university_id` (`campuses`, `meeting_points`, `student_profiles`, `products`, `favorites`, `seller_availabilities`, `orders`, `order_status_history`, `appointments`, `user_penalties`) tienen **RLS habilitado** en [001_schema_qhatu.sql](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/sql/001_schema_qhatu.sql):

1. **Contexto por transacción (`is_local = true`) bajo PgBouncer/Supavisor:**
   ```sql
   SELECT set_config('app.current_university_id', @university_id::text, true);
   ```
2. **Evaluación única (*InitPlan*):**
   ```sql
   USING (university_id = (SELECT NULLIF(current_setting('app.current_university_id', true), '')::uuid))
   ```
3. **Rol de aplicación:** Conectar `Qhatu.Api` con un rol sin `SUPERUSER` ni `BYPASSRLS` (y no dueño de las tablas) o reforzar con `FORCE ROW LEVEL SECURITY`.

---

## 5. Máquina de Estados de `Appointment`

```mermaid
stateDiagram-v2
    [*] --> Pending: Pedido creado
    Pending --> Confirmed: Vendedor acepta bloque horario
    Confirmed --> Completed: Validación presencial OTP/QR exitosa
    Confirmed --> NoShow: Inasistencia tras fin de bloque (+ penalización)
    Pending --> NoShow: Expiración sin atención
```
