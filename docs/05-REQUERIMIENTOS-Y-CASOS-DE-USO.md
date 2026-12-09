# 05 — Requerimientos y Casos de Uso

> Documento de especificación funcional y no funcional (Diátaxis: *Reference*). Define los actores, requerimientos funcionales (`RF`), requerimientos no funcionales (`RNF`), casos de uso (`CU`) y máquinas de estado de **Qhatu** para la Fase 1 (MVP UTP), trazables 1:1 al esquema [001_schema_qhatu.sql](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/sql/001_schema_qhatu.sql) y a los slices REPR de [02-ARQUITECTURA.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/02-ARQUITECTURA.md).

---

## 1. Actores del Sistema

| Actor | Descripción | Autenticación / Rol |
| :--- | :--- | :--- |
| **Guest** *(Visitante)* | Usuario no autenticado que explora el catálogo público por sede y categoría. | Anónimo (tenant UTP resuelto en servidor). |
| **Buyer** *(Comprador)* | Estudiante verificado (`@utp.edu.pe`, `email_verified = true`) que guarda favoritos, arma su carrito, crea órdenes y asiste a citas. | JWT (`role = Student`). |
| **Seller** *(Vendedor)* | Estudiante verificado que publica productos, configura su disponibilidad semanal (`seller_availabilities`), confirma citas y valida entregas con OTP/QR. | JWT (`role = Student`, `email_verified = true`). |
| **Admin** *(Administrador)* | Operador de soporte y moderación de la plataforma (fuera de flujo público de registro). | JWT (`role = Admin`). |
| **System** *(Procesos Automáticos)* | Reglas transaccionales del backend (expiración OTP, bloqueo tras 2 `NoShow`, recálculo de stock). | Interno (`Qhatu.Api`). |

---

## 2. Requerimientos Funcionales (RF)

### 2.1 Autenticación, Identidad y Tenancy (`Auth`, `Universities`, `Campuses`, `MeetingPoints`)
| ID | Requerimiento | Alcance | Tablas SQL |
| :--- | :--- | :--- | :--- |
| **RF-01** | Registrar cuenta validando que el correo pertenezca a `universities.allowed_domains` (`@utp.edu.pe` en MVP), creando `users` (`email_verified = false`) y `student_profiles` (`student_code`, `full_name`, `career`, `default_campus_id`). | MVP | `users`, `student_profiles`, `universities` |
| **RF-02** | Generar token criptográfico de verificación (SHA-256 en `verification_tokens`, `EmailVerification`, TTL 24h) y activar `email_verified = true` al confirmarlo. | MVP | `verification_tokens`, `users` |
| **RF-03** | Autenticar mediante correo institucional y contraseña (`Login`), emitiendo Access Token JWT (15 min) y Refresh Token en cookie `HttpOnly; Secure; SameSite=Lax` almacenado en Upstash Redis con `family_id`. | MVP | `users`, `student_profiles` |
| **RF-04** | Rotar Refresh Token (`Refresh`) detectando reuso de tokens ya rotados para revocar inmediatamente toda la familia de sesión en Redis (`401 Unauthorized`), y permitir cierre de sesión (`Logout`). | MVP | — (Upstash Redis) |
| **RF-05** | Permitir recuperación de contraseña (`ForgotPassword` / `ResetPassword`) mediante `verification_tokens` (`PasswordReset`, TTL 1h, un solo uso). | MVP | `verification_tokens`, `users` |
| **RF-06** | Listar universidades activas (`UTP` en MVP), sedes (`campuses`) por universidad y puntos de encuentro seguros (`meeting_points`) por sede. | MVP | `universities`, `campuses`, `meeting_points` |

### 2.2 Catálogo, Multimedia y Favoritos (`Products`, `Favorites`)
| ID | Requerimiento | Alcance | Tablas SQL |
| :--- | :--- | :--- | :--- |
| **RF-07** | Listar catálogo público paginado de productos `Active` con `stock > 0`, filtrable por `campus_id`, `category_id` (`Product`/`Academic`/`Service`), búsqueda textual (`pg_trgm`) y ordenamiento cronológico. | MVP | `products`, `product_images`, `campuses`, `categories`, `student_profiles` |
| **RF-08** | Consultar detalle completo de un producto activo, incluyendo galería ordenada (`sort_order` 1..5), sede y reputación del vendedor (`reputation_score`). | MVP | `products`, `product_images`, `student_profiles` |
| **RF-09** | Permitir a un estudiante con `email_verified = true` crear, editar o pausar sus productos (`Draft`, `Active`, `Paused`), validando `price > 0` y `stock >= 0`. | MVP | `products` |
| **RF-10** | Aplicar borrado lógico (`status = 'Deleted'`) al eliminar un producto que posea ítems en `order_items` (prohibido `DELETE` físico). | MVP | `products`, `order_items` |
| **RF-11** | Generar Presigned URL `PUT` de Cloudflare R2 (TTL 5 min) validando propiedad del producto, máximo 5 imágenes (`product_images`), máximo 5 MB y MIME (`image/jpeg`, `image/png`, `image/webp`), y confirmar metadatos (`ConfirmProductImage`) verificando existencia real vía `HeadObject` en R2. | MVP | `product_images`, `products` |
| **RF-12** | Agregar, listar y quitar productos en `favorites` del usuario autenticado dentro de su universidad. | MVP | `favorites`, `products` |

### 2.3 Carrito, Disponibilidad, Órdenes, Citas y Penalizaciones (`Cart`, `SellerAvailabilities`, `Orders`, `Appointments`)
| ID | Requerimiento | Alcance | Tablas SQL |
| :--- | :--- | :--- | :--- |
| **RF-13** | Mantener carrito persistente por usuario (`carts` / `cart_items`) sin reservar ni descontar `products.stock`, exponiendo al consultar (`GET /api/cart`) el estado actual (`isAvailable`, `currentStock`, `currentPrice`) frente a productos pausados o eliminados. | MVP | `carts`, `cart_items` |
| **RF-14** | Permitir al vendedor registrar y actualizar bloques horarios semanales recurrentes por sede (`seller_availabilities`: `day_of_week` 1..7, `start_time`, `end_time`) sin solapamiento (`ex_seller_availabilities_no_overlap`). | MVP | `seller_availabilities` |
| **RF-15** | Crear orden (`CreateOrder`) para un único `(seller_id, campus_id)` a partir de los ítems del carrito, verificando `email_verified = true`, `blocked_until IS NULL OR blocked_until < now()`, `buyer_id <> seller_id`, método de pago (`Yape`, `Plin`, `Cash` en MVP), recalculando `total` server-side y descontando stock atómicamente (`WHERE stock >= @qty`) en orden determinístico por `product_id`. | MVP | `orders`, `order_items`, `order_status_history`, `products`, `cart_items` |
| **RF-16** | Crear simultáneamente la cita (`appointments`) en estado `Pending` vinculada 1:1 al `Order`, validando que `starts_at..ends_at` (en `America/Lima`) caiga dentro de un bloque activo de `seller_availabilities` y en un `meeting_point_id` válido del mismo `(university_id, campus_id)`. | MVP | `appointments`, `seller_availabilities`, `meeting_points` |
| **RF-17** | Permitir al vendedor confirmar la cita (`Pending` → `Confirmed`) y la orden (`PendingAppointment` → `Confirmed`), generando `otp_qr_code` y `otp_expires_at`, protegido por restricción anti-solapamiento `EXCLUDE USING gist` (`23P01`). | MVP | `appointments`, `orders`, `order_status_history` |
| **RF-18** | Validar entrega presencial en campus ingresando/escaneando `otp_qr_code` (`CompleteAppointmentOtp`): máximo 5 intentos (`failed_attempts`), transición a `Completed` / `Delivered` y registro en `order_status_history`. | MVP | `appointments`, `orders`, `order_status_history` |
| **RF-19** | Reportar inasistencia (`ReportNoShow`) validando `DateTimeOffset.UtcNow > ends_at`: transicionar cita a `NoShow`, cancelar orden (`Cancelled`) restaurando atómicamente `products.stock` (reactivando `OutOfStock` → `Active` si aplica), registrar `user_penalties` (`score_delta = -0.50`), incrementar `missed_appointments` y fijar `blocked_until = now() + 7 days` cuando `missed_appointments >= 2`. | MVP | `appointments`, `orders`, `order_status_history`, `products`, `user_penalties`, `student_profiles` |
| **RF-20** | Chatbot recomendador con Gemini AI, notificaciones en tiempo real con SignalR (`OrderCreated`, `AppointmentStatusChanged`, `ProductAvailabilityChanged` vía `/hubs/qhatu`), pasarela con tarjeta (`Card`) y respuestas anidadas en `reviews`. | **Fase 2** | `notifications`, `reviews` |

---

## 3. Requerimientos No Funcionales (RNF)

| ID | Categoría | Requerimiento Cuantificable | Mecanismo de Cumplimiento |
| :--- | :--- | :--- | :--- |
| **RNF-01** | **Rendimiento** | Tiempo de respuesta p95 del catálogo público `< 300 ms` (con caché Redis) y `< 800 ms` en BD durante picos de 12:00 PM – 2:00 PM. | Upstash Redis (TTL 60–120s), `.AsNoTracking().Select()`, índices parciales `ix_products_catalog_active` y GIN `pg_trgm`. |
| **RNF-02** | **Resiliencia BD** | Ninguna consulta HTTP puede retener una conexión más de `5 segundos`. | `SET LOCAL statement_timeout = '5s'` en `TenantDbTransactionInterceptor` + `CancellationToken ct` en todos los endpoints. |
| **RNF-03** | **Eficiencia RAM** | Consumo en reposo de `Qhatu.Api` `<= 120 MB` RAM en contenedor de 512 MB (Render). | .NET 10 JIT estándar (`aspnet:10.0-noble-chiseled`), subida directa a R2 sin pasar binarios por la API. |
| **RNF-04** | **Pool de Conexiones** | Límite estricto de `15` conexiones por instancia hacia PostgreSQL. | `Maximum Pool Size=15` + PgBouncer/Supavisor en *Transaction Mode*. |
| **RNF-05** | **Seguridad Multi-Tenant** | Cero fugas de datos entre universidades (`0%` cross-tenant). | `FORCE ROW LEVEL SECURITY` en las 10 tablas con `university_id` + FKs compuestas + `set_config('app.current_university_id', ..., true)`. |
| **RNF-06** | **Integridad Concurrencia** | Cero sobreventa de inventario y cero citas confirmadas solapadas para un mismo vendedor. | `xmin` (`IsRowVersion()`), `UPDATE ... WHERE stock >= @qty`, `EXCLUDE USING gist` (`23P01` → `409 Conflict`). |
| **RNF-07** | **Seguridad Auth** | Cookies de sesión inaccesibles vía JS (`HttpOnly`), protegidas contra CSRF (`SameSite=Lax; Secure`) y detección de robo de Refresh Token. | Route Handler BFF Proxy (`/api/[...path]/route.ts`), rotación + `family_id` en Upstash Redis, hash SHA-256 en `verification_tokens`. |
| **RNF-08** | **Latencia Regional** | Infraestructura desplegada en región **US-East (Virginia/Ohio)** para minimizar RTT hacia Lima, Perú. | Render, Neon/Supabase y Upstash en US-East. |
| **RNF-09** | **Disponibilidad** | Monitoreo de salud ligero cada 12 min y tolerancia a *cold-starts* en UI. | Endpoint `GET /healthz` + `<Suspense>` Skeletons en `qhatu-web`. |
| **RNF-10** | **Estándar API & Zonas** | Contratos tipados RFC 9457, `DateTimeOffset` (`timestamptz`) y enums como `string`. | `ProblemDetails`, `TypedResults`, `AddValidation()`, `JsonStringEnumConverter`, conversión explícita a `America/Lima` (UTC-5). |

---

## 4. Casos de Uso Detallados (MVP)

### CU-01: Registro y Verificación Institucional (`@utp.edu.pe`)
- **Actor:** `Guest`
- **Precondiciones:** La universidad UTP existe con `is_active = true` y `allowed_domains` contiene `"utp.edu.pe"`.
- **Flujo Principal:**
  1. El usuario envía `POST /api/auth/register` con `institutionalEmail`, `password`, `studentCode`, `fullName`, `career`, `defaultCampusId`.
  2. El sistema valida dominio contra `universities.allowed_domains`, hashea la contraseña y crea `users` (`email_verified = false`) + `student_profiles` dentro de transacción tenant.
  3. El sistema genera token de 32 bytes, guarda su SHA-256 en `verification_tokens` (`EmailVerification`, expira en 24h) y envía enlace/código al correo `@utp.edu.pe`.
  4. El usuario envía `POST /api/auth/verify-email` con el token; el sistema marca `used_at = now()` y `users.email_verified = true`.
- **Flujos Alternativos / Excepciones:**
  - Dominio distinto a `@utp.edu.pe` → `400 ValidationProblem`.
  - Correo o `student_code` duplicado (`23505`) → `409 Conflict` (`ProblemDetails`).
  - Token expirado o ya usado → `400 Bad Request` / `409 Conflict`.
- **Postcondición:** Cuenta verificada habilitada para publicar productos y realizar compras.

### CU-02: Autenticación, Rotación de Refresh Token y Logout
- **Actor:** `Buyer` / `Seller`
- **Precondiciones:** Usuario activo (`is_active = true`).
- **Flujo Principal:**
  1. El usuario envía credenciales a `POST /api/auth/login`.
  2. El sistema valida hash, resuelve `university_id` de `student_profiles`, genera JWT (15 min) y crea Refresh Token opaco en Redis (`family_id`, TTL 7 días), seteando cookie `HttpOnly; Secure; SameSite=Lax`.
  3. Al expirar el JWT, el cliente llama `POST /api/auth/refresh`; el sistema valida la cookie, invalida el token previo y emite nuevo par JWT + Refresh Token en la misma familia.
- **Excepciones:**
  - Credenciales inválidas → `401 Unauthorized`.
  - Reuso de un Refresh Token ya rotado → El sistema revoca toda la `family_id` en Redis y responde `401 Unauthorized`.

### CU-03: Publicación de Producto y Subida Directa a Cloudflare R2
- **Actor:** `Seller`
- **Precondiciones:** Usuario autenticado con `email_verified = true`.
- **Flujo Principal:**
  1. El vendedor envía `POST /api/products` (`title`, `description`, `price`, `stock`, `categoryId`, `campusId`, `status`).
  2. El vendedor solicita `POST /api/products/{id}/presigned-upload` con `contentType` y `fileSizeBytes`.
  3. El sistema valida propiedad, `< 5` imágenes existentes, `<= 5 MB` y MIME permitido; retorna `uploadUrl` (PUT R2, TTL 5 min) y `r2ObjectKey`.
  4. El navegador sube el binario directamente a R2 (`PUT uploadUrl`).
  5. El vendedor confirma en `POST /api/products/{id}/images` (`r2ObjectKey`, `isPrimary`, `sortOrder`), registrando `product_images`.
- **Excepciones:**
  - `email_verified == false` → `403 Forbidden`.
  - Límite de 5 imágenes o > 5 MB → `400 ValidationProblem` / `409 Conflict`.

### CU-04: Búsqueda y Exploración del Catálogo Público
- **Actor:** `Guest` / `Buyer`
- **Precondiciones:** Tenant UTP activo.
- **Flujo Principal:**
  1. El usuario consulta `GET /api/products?campusId=...&categoryId=...&search=...&page=1&pageSize=20`.
  2. El sistema consulta Upstash Redis para primeras páginas sin filtro de texto; en caso de *cache miss*, abre transacción RLS y ejecuta proyección `.AsNoTracking().Select(...)` usando `ix_products_catalog_active` o `ix_products_title_trgm`.
  3. Retorna lista paginada (`ProductListResponse`) con imagen principal y reputación del vendedor.

### CU-05: Gestión de Disponibilidad Semanal del Vendedor
- **Actor:** `Seller`
- **Precondiciones:** Usuario verificado.
- **Flujo Principal:**
  1. El vendedor configura bloques en `PUT /api/seller-availabilities` (`campusId`, `dayOfWeek` 1..7, `startTime`, `endTime`).
  2. PostgreSQL valida `end_time > start_time` y `ex_seller_availabilities_no_overlap`.
- **Excepciones:**
  - Solapamiento con bloque activo existente (`23P01`) → `409 Conflict` (`ProblemDetails`).

### CU-06: Checkout Single-Seller, Descuento Atómico de Stock y Reserva de Cita
- **Actor:** `Buyer`
- **Precondiciones:** `email_verified = true`, `blocked_until` nulo o vencido, carrito con ítems del `(sellerId, campusId)` seleccionado.
- **Flujo Principal:**
  1. El comprador selecciona `sellerId`, `campusId`, `meetingPointId`, `startsAt`, `endsAt` (en `America/Lima`) y `paymentMethod` (`Yape | Plin | Cash`), enviando `POST /api/orders`.
  2. El sistema verifica que el horario solicitado caiga dentro de un bloque activo de `seller_availabilities` del vendedor en ese campus y que `buyer_id <> seller_id`.
  3. Dentro de una transacción ACID con RLS:
     - Ordena los ítems por `product_id` ascendente (anti-deadlock).
     - Ejecuta `UPDATE products SET stock = stock - @qty, status = CASE WHEN stock - @qty = 0 THEN 'OutOfStock' ELSE status END WHERE id = @id AND university_id = @univ AND status = 'Active' AND stock >= @qty`.
     - Recalcula `total` con precios vigentes en BD e inserta `orders` (`PendingAppointment`), `order_items` y `order_status_history`.
     - Inserta `appointments` en estado `Pending` con `otp_qr_code` inicial y `otp_expires_at`.
     - Elimina del carrito los ítems comprados.
- **Excepciones:**
  - Usuario bloqueado (`blocked_until > now()`) → `403 Forbidden`.
  - Stock insuficiente o `xmin` cambiado (`rowsAffected == 0` o `DbUpdateConcurrencyException`) → Rollback completo + `409 Conflict` (`ProblemDetails`).
  - `paymentMethod == Card` en MVP → `400 ValidationProblem`.
- **Propagación Post-Commit:** Si algún producto llega a `stock == 0`, invalida caché Redis de catálogo; dispara `IRealtimeNotifier.NotifyOrderCreatedAsync` (*no-op* en Fase 1, SignalR en Fase 2). Ver [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md).

### CU-07: Confirmación de Cita por el Vendedor
- **Actor:** `Seller`
- **Precondiciones:** Orden en `PendingAppointment` y cita en `Pending`.
- **Flujo Principal:**
  1. El vendedor ejecuta `POST /api/appointments/{id}/confirm`.
  2. El sistema actualiza `appointments.status = 'Confirmed'`, `orders.status = 'Confirmed'` y registra `order_status_history`.
- **Excepciones:**
  - El vendedor ya tiene otra cita `Confirmed` que se solapa (`23P01` en `ex_appointments_no_seller_overlap`) → `409 Conflict` (`ProblemDetails`).
  - Conflicto `xmin` → `409 Conflict`.
- **Propagación:** En Fase 1 el comprador visualiza el cambio vía polling condicional (`useRealtimeSync`); en Fase 2 vía evento SignalR `AppointmentStatusChanged`.

### CU-08: Validación Presencial OTP/QR y Cierre de Entrega
- **Actor:** `Seller` (junto a `Buyer` en el `MeetingPoint`)
- **Precondiciones:** Cita en estado `Confirmed`, `now() <= otp_expires_at`, `failed_attempts < 5`.
- **Flujo Principal:**
  1. El comprador muestra su código OTP/QR; el vendedor lo envía a `POST /api/appointments/{id}/complete`.
  2. El sistema valida `otp_qr_code`; transiciona `appointments.status = 'Completed'`, `orders.status = 'Delivered'` e inserta `order_status_history`.
- **Excepciones:**
  - Código incorrecto → Incrementa `failed_attempts` (`+1`); al llegar a 5 bloquea validación y responde `400` / `409`.
  - OTP expirado → `409 Conflict`.
- **Propagación:** Post-commit emite `AppointmentStatusChanged` (`Completed`) mediante `IRealtimeNotifier` (*no-op* en Fase 1, SignalR en Fase 2).

### CU-09: Reporte de Inasistencia (`NoShow`) y Penalización Automática
- **Actor:** `Seller` / `System`
- **Precondiciones:** Cita en `Confirmed` (o `Pending`) y validación server-side `DateTimeOffset.UtcNow > ends_at`.
- **Flujo Principal:**
  1. Se invoca `POST /api/appointments/{id}/no-show`.
  2. El sistema transiciona `appointments.status = 'NoShow'` y `orders.status = 'Cancelled'`, restaurando atómicamente `products.stock += oi.quantity` (y reactivando `OutOfStock` → `Active` si corresponde) y registrando `order_status_history`.
  3. Inserta registro en `user_penalties` (`score_delta = -0.50`), incrementa `student_profiles.missed_appointments` y reduce `reputation_score` (`>= 0`).
  4. Si `missed_appointments >= 2`, fija `blocked_until = now() + interval '7 days'`.
- **Propagación Post-Commit:** Invalida caché Redis de catálogo si algún producto fue reactivado (`OutOfStock` → `Active`) y emite `AppointmentStatusChanged` (`NoShow`) + `ProductAvailabilityChanged` vía `IRealtimeNotifier`.

---

## 5. Máquinas de Estado (`Order` y `Product`)

*(Complementa la máquina de estados de `Appointment` definida en [04-DOMINIO-Y-MODELO-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/04-DOMINIO-Y-MODELO-DATOS.md#L336-L345)).*

```mermaid
stateDiagram-v2
    [*] --> PendingAppointment: CreateOrder (stock descontado)
    PendingAppointment --> Confirmed: Vendedor confirma cita
    Confirmed --> Delivered: Validación OTP/QR exitosa
    PendingAppointment --> Cancelled: Expiración / NoShow / Cancelación
    Confirmed --> Cancelled: NoShow confirmado
```

```mermaid
stateDiagram-v2
    [*] --> Draft: Vendedor guarda borrador
    Draft --> Active: Publicar (email_verified = true)
    Active --> Paused: Vendedor pausa publicación
    Paused --> Active: Reactivar (stock > 0)
    Active --> OutOfStock: Stock llega a 0 al confirmar Order
    OutOfStock --> Active: Vendedor repone stock > 0
    Active --> Deleted: Borrado lógico
    Paused --> Deleted: Borrado lógico
    OutOfStock --> Deleted: Borrado lógico
```
