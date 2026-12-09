# 03 — Cuellos de Botella y Blindaje Defensivo

> Documento técnico de resiliencia y mitigación de riesgos (Diátaxis: *Reference* + *How-to*). Define los 8 cuellos de botella críticos (técnicos y de negocio) de **Qhatu** junto con sus reglas defensivas **obligatorias** en código e infraestructura.

---

## Matriz de Riesgos y Reglas de Blindaje

| # | Cuello de Botella | Severidad | Regla Defensiva Obligatoria |
| :-: | :--- | :--- | :--- |
| 1 | Cold Starts en Render (Plan Gratuito) | Alta | Plan Starter ($7/mes) en producción o ping externo cada 12 min a `/healthz` + Skeletons UI en Next.js. |
| 2 | Agotamiento de Conexiones PostgreSQL | Crítica | Conectar vía Pooler (PgBouncer/Supavisor) + `Maximum Pool Size=15` en Npgsql. |
| 3 | Race Conditions en Stock y Citas | Crítica | Concurrencia optimista `xmin` (`IsRowVersion()`) + actualización SQL atómica (`WHERE stock >= @qty`). |
| 4 | Saturación RAM/Ancho de Banda por Fotos | Crítica | Prohibido subir binarios al backend; **Presigned URLs de Cloudflare R2** directo desde Next.js. |
| 5 | Consultas Lentas en Catálogo (`N+1` / `LIKE`) | Alta | `.AsNoTracking()` + `.Select()` a DTOs + índice compuesto con `university_id` + índice parcial + GIN (`pg_trgm`). |
| 6 | Incumplimiento de Citas (*No-Shows*) | Alta | Validación presencial con OTP/QR (expiración + límite de intentos) + penalización tras 2 inasistencias. |
| 7 | Liquidez Inicial y Comisiones en Micro-ventas | Alta | 15–20 vendedores semilla (60–80 productos día 1) + contraentrega (Yape/Plin/Efectivo) con QR en MVP. |
| 8 | Costo y Abuso de IA (Fase 2) | Media | `AddRateLimiter` nativo de .NET 10 por usuario autenticado + caché en Upstash Redis por sede. |

---

## 1. Cold Starts en Render (Plan Gratuito)
- **Problema:** En el tier gratuito de Render, el contenedor se suspende tras **15 minutos** de inactividad, provocando arranques en frío de **30 a 50 segundos** en la primera petición del estudiante entre clases.
- **Blindaje Obligatorio:**
  1. En producción real, migrar el servicio web de Render al plan **Starter ($7/mes)** (instancia persistente sin suspensión).
  2. Durante fase piloto/staging, configurar un monitor externo (ej. UptimeRobot / cron) que realice un `GET /healthz` cada **12 minutos** (ligero, sin consultas pesadas a BD salvo verificación rápida de pool).
  3. En **Next.js (`qhatu-web`)**, implementar **Skeletons UI** y estados de carga progresiva en catálogo y detalle para absorber cualquier latencia inicial sin pantallas en blanco.

---

## 2. Agotamiento de Conexiones a PostgreSQL
- **Problema:** Los picos de tráfico universitario ocurren en ventanas muy concentradas (cambios de turno y almuerzo: **12:00 PM – 2:00 PM**). Múltiples peticiones concurrentes abriendo conexiones directas saturan rápidamente el límite de conexiones de Neon/Supabase.
- **Blindaje Obligatorio:**
  1. Conectar **siempre** a través del **Connection Pooler** gestionado (**PgBouncer** en Neon o **Supavisor** en Supabase), nunca al endpoint directo de Postgres en runtime de la API (reservar el endpoint directo únicamente para migraciones SQL-first —p. ej. con **DbUp / `dbup-postgresql`** como runner separado usando el rol dueño/migrador— al pasar de Podman local a Neon DB).
  2. Fijar explícitamente `Maximum Pool Size=15;Max Auto Prepare=0;` en el connection string de `Npgsql` en `Qhatu.Api` (PostgreSQL 17 local y Neon/Supabase en producción) para evitar colisiones de *prepared statements* bajo PgBouncer/Supavisor en *Transaction Mode*.
  3. Usar `CancellationToken ct` en todas las consultas EF Core / Dapper para liberar conexiones inmediatamente si el cliente cancela o cierra la pestaña.
  4. **Contexto RLS y Timeout por Transacción (`DbTransactionInterceptor`):** Un `DbConnectionInterceptor` en modo *autocommit* no retiene variables locales bajo PgBouncer (*Transaction Mode*). Por ello, **toda** operación contra tablas con RLS debe ejecutarse dentro de una transacción explícita donde `TenantDbTransactionInterceptor.TransactionStartedAsync` ejecute:
     ```sql
     SELECT set_config('app.current_university_id', @university_id::text, true);
     SET LOCAL statement_timeout = '5s';
     ```
     *(Nota: En Auth y catálogo público SSR sin JWT, la API resuelve `university_id` desde `universities` —sin RLS— antes de abrir la transacción tenant sobre `student_profiles` o `products`.)*

---

## 3. Condiciones de Carrera (*Race Conditions*) en Stock y Citas
- **Problema:** Dos estudiantes intentan comprar simultáneamente la última unidad de un producto o reservar el mismo bloque horario de entrega con un vendedor.
- **Blindaje Obligatorio:**
  1. **El `Cart` NO reserva ni descuenta stock:** Evita bloqueos fantasma de inventario cuando un usuario abandona el carrito.
  2. **Concurrencia Optimista con `xmin` y `GlobalExceptionHandler` (RFC 9457):** Las entidades `Product` y `Appointment` mapean la columna de sistema `xmin` de PostgreSQL como token de concurrencia en EF Core (`builder.Property(p => p.Version).IsRowVersion()`). `GlobalExceptionHandler` (`IExceptionHandler`) traduce `DbUpdateConcurrencyException`, `23P01` (`exclusion_violation`) y `23505` (`unique_violation`) a `409 Conflict` (`ProblemDetails`), y `57014` (`statement_timeout`) a `504 Gateway Timeout`.
  3. **Descuento Atómico en SQL (Anti-Deadlock) y Checkout Single-Seller:** Cada `Order` procesa los ítems del carrito de un único `(seller_id, campus_id)` (1 `Order` = 1 `Appointment`), validando en Fase 1 únicamente `payment_method IN ('Yape', 'Plin', 'Cash')`. Al confirmar el `Order`, ordenar los ítems determinísticamente por `product_id` (evita *deadlocks* cuando dos pedidos concurrentes comparten productos en distinto orden) y ejecutar la actualización condicional atómica dentro de una transacción ACID:
     ```sql
     UPDATE products AS p
     SET stock = p.stock - @quantity,
         status = CASE WHEN p.stock - @quantity = 0 THEN 'OutOfStock' ELSE p.status END
     WHERE p.id = @product_id
       AND p.university_id = @university_id
       AND p.status = 'Active'
       AND p.stock >= @quantity
     RETURNING p.stock, p.status, p.xmin;
     ```
     Si no retorna filas (`rowsAffected == 0`), revertir la transacción y responder `409 Conflict`.
  4. **Citas sin Solapamiento:** Reforzar en PostgreSQL 17 con `CHECK (ends_at > starts_at)` y la restricción `EXCLUDE USING gist (seller_id WITH =, tstzrange(starts_at, ends_at, '[)') WITH &&) WHERE (status = 'Confirmed')`. Si PostgreSQL lanza `23P01` (`exclusion_violation`), mapear a `409 Conflict` (`ProblemDetails`).

---

## 4. Saturación de RAM y Ancho de Banda por Subida de Fotos
- **Problema:** Las cámaras de smartphones modernos generan fotos de **3 MB a 8 MB**. Subir 3–5 fotos por producto a través de Render (`multipart/form-data`) saturaría la RAM del contenedor y multiplicaría la latencia desde Lima.
- **Blindaje Obligatorio:**
  1. **Prohibido recibir binarios de imagen en `Qhatu.Api`.**
  2. Flujo obligatorio con **Presigned URLs de Cloudflare R2**:
     - El cliente solicita un permiso de subida (`POST /api/products/{id:guid}/presigned-upload`) enviando `ContentType` y `FileSizeBytes`.
     - El backend valida estrictamente: máximo **5 imágenes por producto**, tamaño máximo **5 MB**, y MIME permitido (`image/jpeg`, `image/png`, `image/webp`).
     - El backend firma una URL `PUT` temporal (TTL 5 minutos) con la clave `products/{universityId}/{productId}/{uuidv7}.{ext}` y la devuelve al cliente.
     - Next.js sube el archivo **directamente a Cloudflare R2** (sin pasar por el proxy BFF `/api/[...path]`, evitando el límite de 4.5 MB de Vercel) y luego confirma el registro en `ProductImage` (`product_images`), donde el backend ejecuta `HeadObject` en R2 para verificar que el objeto realmente exista antes de persistir.

---

## 5. Consultas Lentas en Catálogo (`N+1` y `LIKE`)
- **Problema:** Cargar relaciones completas (`Include`) sin proyección o buscar texto con `LIKE '%cuaderno%'` provoca *full table scans* y latencia degradada conforme crece el catálogo.
- **Blindaje Obligatorio:**
  1. **Lecturas sin Tracking + Proyección:** Todo endpoint de lectura usa `.AsNoTracking()` y proyecta directamente con `.Select(p => new ProductListItemResponse(...))` (jamás cargar entidades completas para luego mapear en memoria).
  2. **Índices Compuestos y Parciales:**
     - Índice compuesto incluyendo `university_id`: `(university_id, campus_id, category_id, status)`.
     - **Índice parcial activo:** `CREATE INDEX ix_products_catalog_active ON products (university_id, campus_id, category_id, created_at DESC) INCLUDE (title, price, seller_id) WHERE status = 'Active' AND stock > 0;` (mantiene el índice pequeño y ultrarrápido para el catálogo público).
  3. **Búsqueda Textual con Índice GIN Parcial:** Usar extensión `pg_trgm` (`gin_trgm_ops`) con filtro parcial `WHERE status = 'Active' AND stock > 0` sobre `title`, evitando `LIKE` secuenciales y reduciendo el tamaño del índice.
  4. **Consulta Plana de Catálogo (Dapper / EF Core `.Select()`):** Evitar `SELECT *`, mantener sargabilidad en `timestamptz` (rangos `>=` y `<`, nunca `DATE(col)`), y usar alias claros (`p`, `pi`, `sp`, `c`):
     ```sql
     WITH catalog_base AS (
         SELECT
             p.id,
             p.title,
             p.price,
             p.stock,
             p.seller_id,
             p.campus_id,
             p.created_at
         FROM products AS p
         WHERE p.university_id = @university_id
           AND p.campus_id = @campus_id
           AND p.status = 'Active'
           AND p.stock > 0
           AND (@category_id IS NULL OR p.category_id = @category_id)
           AND (@search IS NULL OR p.title ILIKE '%' || @search || '%')
         ORDER BY p.created_at DESC
         LIMIT @limit OFFSET @offset
     )
     SELECT
         cb.id,
         cb.title,
         cb.price,
         cb.stock,
         cb.created_at,
         c.name AS campus_name,
         sp.full_name AS seller_name,
         sp.reputation_score AS seller_reputation,
         pi.public_url AS primary_image_url
     FROM catalog_base AS cb
     INNER JOIN campuses AS c
         ON c.university_id = @university_id AND c.id = cb.campus_id
     INNER JOIN student_profiles AS sp
         ON sp.user_id = cb.seller_id
     LEFT JOIN product_images AS pi
         ON pi.product_id = cb.id AND pi.is_primary = true
     ORDER BY cb.created_at DESC;
     ```
  5. **Caché en Upstash Redis:** Cachear las primeras páginas del catálogo público por `(university_id, campus_id, category_id)` con TTL de **60 s** e invalidación explícita (tanto de la categoría afectada como de `all`) al ejecutar `CreateProduct`, `UpdateProduct`, `DeleteProduct` o cuando `CreateOrder` deje `stock == 0`.

---

## 6. Incumplimiento de Citas (*"No-Shows"*) y Seguridad OTP
- **Problema:** Compradores que reservan productos y no acuden al punto de encuentro dentro del campus, haciendo perder tiempo entre clases al vendedor.
- **Blindaje Obligatorio:**
  1. **Validación Presencial con OTP/QR:** Cada `Appointment` genera un `otp_qr_code` único con ventana de expiración (`otp_expires_at`) y contador de intentos fallidos (`failed_attempts`, bloqueo tras 5 intentos erróneos).
  2. **Escaneo / Confirmación en Entrega:** El vendedor valida el código/QR en el `MeetingPoint` para transicionar el `Appointment` a `Completed` y el `Order` a `Delivered` (registrando el cambio en `OrderStatusHistory`).
  3. **Sistema de Penalización Automática (`UserPenalty`):** `ReportNoShow` exige validación server-side `DateTimeOffset.UtcNow > appointment.EndsAt` para evitar abuso del vendedor; al confirmarse el `NoShow`, transiciona la cita a `NoShow`, cancela la orden (`Cancelled`), **restaura atómicamente `products.stock += oi.quantity`** (reactivando `OutOfStock` → `Active` si corresponde), registra en `user_penalties` (`score_delta = -0.50`), incrementa `missed_appointments` y reduce `reputation_score` en `StudentProfile`. Al alcanzar **2 inasistencias (`missed_appointments >= 2`)**, se fija `blocked_until = now() + interval '7 days'` restringiendo temporalmente nuevas reservas contraentrega.

---

## 7. Liquidez Inicial ("Huevo y Gallina") y Comisiones en Micro-transacciones
- **Problema:**
  - Un marketplace vacío el día 1 pierde usuarios inmediatamente.
  - Cobrar con tarjeta en tickets de **S/ 5 a S/ 25** mediante pasarelas tradicionales (~3.5% + comisión fija + IGV) destruye el margen del estudiante vendedor.
- **Blindaje Obligatorio:**
  1. **Estrategia de Lanzamiento Semilla (UTP):** Antes de abrir registro masivo, realizar onboarding asistido de **15–20 vendedores semilla** en UTP (emprendimientos estudiantiles, venta de guías, componentes electrónicos) asegurando **60–80 productos activos en el día 1**.
  2. **Pago Contraentrega sin Comisiones en MVP:** Priorizar **Yape / Plin / Efectivo** (`Yape`, `Plin`, `Cash`) mano a mano en el punto de encuentro, respaldado por la validación OTP/QR de `Appointment`. La pasarela con tarjeta (Culqi/Stripe) se difiere a Fase 2 para tickets mayores o reservas anticipadas.

---

## 8. Costo y Abuso de IA (Fase 2) y Seguridad de Autenticación (MVP)
- **Problema (Fase 2 — IA):** Un usuario o bot enviando prompts repetitivos al asistente basado en Gemini AI puede agotar la cuota gratuita o disparar costos de API.
- **Blindaje Obligatorio (Fase 2):**
  1. **Rate Limiting Nativo de .NET 10:** Configurar `builder.Services.AddRateLimiter(...)` con políticas por `UserId` autenticado (ej. *Fixed Window* o *Token Bucket* estricto para endpoints `/api/ai/*`).
  2. **Caché Semántica / por Sede en Redis:** Cachear en Upstash Redis respuestas frecuentes por `university_id` y `campus_id` (ej. materiales estándar por curso/ciclo).
- **Blindaje Adicional de Autenticación y Correo (MVP):**
  1. **Verificación Real de Correo `@utp.edu.pe` vía Resend HTTP API:** Prohibido confiar solo en regex de email o usar SMTP directo en Render (puertos restringidos); enviar token (almacenado con SHA-256 en `verification_tokens`) mediante **Resend HTTP API** en producción/staging y Mailpit/`ConsoleEmailSender` en desarrollo local (`email_verified = true`).
  2. **Rate Limiting en Fase 1 (`Auth` y `PresignedUpload`):** Configurar `builder.Services.AddRateLimiter(...)` desde el MVP con políticas por IP en `POST /api/auth/login`, `register`, `forgot-password` y por `UserId` en `POST /api/products/{id}/presigned-upload` (`429 Too Many Requests`).
  3. **Cookies `HttpOnly` *Same-Site*:** Evitar bloqueo *cross-site* entre Vercel y Render mediante dominio raíz compartido (`qhatu.pe` + `api.qhatu.pe`) o Route Handler Proxy BFF (`/api/[...path]/route.ts`) en Next.js, combinando rotación de Refresh Tokens y detección de reuso en Upstash Redis.
