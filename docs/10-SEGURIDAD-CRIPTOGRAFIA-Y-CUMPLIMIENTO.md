# 10 — Seguridad Informática, Criptografía y Cumplimiento Normativo

> Documento maestro de AppSec, Cloud Security y Cumplimiento (Diátaxis: *Explanation* + *Reference* + *How-to* + *ADRs*). Define los controles obligatorios de **Qhatu** alineados a **ISO/IEC 27001:2022**, **OWASP ASVS Nivel 2 / API Security Top 10 (2023)** y la **Ley N.° 29733 (Perú)** antes de iniciar la Fase A.

---

## 1. Gobernanza y Cumplimiento Normativo

### 1.1 Mapeo de Controles ISO/IEC 27001:2022 (Anexo A)

| Control ISO 27001:2022 | Dominio / Propósito | Implementación Concreta en Qhatu | Evidencia / Artefacto |
| :--- | :--- | :--- | :--- |
| **A.5.1, A.5.12, A.5.13** | Políticas, clasificación y etiquetado de información | Clasificación de datos en 3 niveles: **Público** (catálogo, sedes), **Interno** (métricas, disponibilidad), **Confidencial / PII** (`users`, `student_profiles`, `orders`, tokens). | Este documento + [04-DOMINIO-Y-MODELO-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/04-DOMINIO-Y-MODELO-DATOS.md) |
| **A.5.15, A.5.18** | Control de acceso y derechos de acceso | Principio de mínimo privilegio en BD (`qhatu_app` sin `SUPERUSER`/`BYPASSRLS`) y claims JWT (`sub`, `university_id`, `email_verified`, `role`). | [001_schema_qhatu.sql](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/sql/001_schema_qhatu.sql) |
| **A.5.19 – A.5.22** | Seguridad en relación con proveedores cloud | Proveedores gestionados en región **US-East**: Vercel, Render, Neon/Supabase, Upstash Redis, Cloudflare R2 y Resend, todos bajo TLS 1.3 y DPA/términos aplicables. | [GEMINI.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/GEMINI.md) |
| **A.8.3** | Restricción de acceso a la información | Aislamiento multi-tenant con `FORCE ROW LEVEL SECURITY` en 10 tablas + FKs compuestas `(university_id, ...)` + validación Anti-IDOR en `Orders`, `Appointments` y `Products`. | [001_schema_qhatu.sql](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/sql/001_schema_qhatu.sql) |
| **A.8.15** | Registro de eventos (*Logging*) | Logs estructurados JSON sin PII/tokens + trazabilidad de negocio (`order_status_history`, `user_penalties`) + tabla *append-only* `security_audit_logs`. | Sección 3.1 y `security_audit_logs` |
| **A.8.24** | Uso de criptografía | Política criptográfica formal: TLS 1.3 en tránsito, Argon2id (`users`), SHA-256 (`verification_tokens`), HMAC-SHA256 (Redis/OTP), AES-256-GCM (`otp_ciphertext`), rotación de llaves sin downtime. | Sección 2 |
| **A.8.25 – A.8.28** | Ciclo de vida y desarrollo seguro | Vertical Slice / REPR, `AddValidation()`, `TypedResults`, `ProblemDetails` RFC 9457 sin *stack traces*, contenedor *chiseled* (`aspnet:10.0-noble-chiseled`) sin shell, auditoría SCA (`dotnet list package --vulnerable`, `npm audit`) y suite de seguridad Fase F. | [08-ESTRATEGIA-DE-PRUEBAS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/08-ESTRATEGIA-DE-PRUEBAS.md) |

---

### 1.2 Mapeo OWASP ASVS Nivel 2 y OWASP API Security Top 10 (2023)

| Riesgo OWASP API Top 10 / ASVS | Amenaza en Qhatu | Control Defensivo Obligatorio |
| :--- | :--- | :--- |
| **API1:2023 Broken Object Level Authorization (IDOR)** *(ASVS V4.2)* | Un estudiante consulta o modifica órdenes, citas o productos de otro estudiante o universidad. | Verificación explícita de `SellerId == currentUserId` / `BuyerId == currentUserId` + `university_id` en el handler y `FORCE ROW LEVEL SECURITY` en PG17. |
| **API2:2023 Broken Authentication** *(ASVS V2, V3)* | Fuerza bruta, robo de Refresh Token o falsificación de JWT. | Argon2id, verificación obligatoria de correo `@utp.edu.pe`, Refresh Token opaco en cookie `HttpOnly; Secure; SameSite=Lax` con rotación y revocación por `family_id` en Redis, `ClockSkew = 30s`. |
| **API3:2023 Broken Object Property Level Auth** *(ASVS V5.1)* | *Mass assignment* de `price`, `total`, `reputation_score` o `role`. | DTOs inmutables `sealed record` separados de entidades EF Core; `total` y `unit_price` recalculados 100% server-side en `CreateOrder`. |
| **API4:2023 Unrestricted Resource Consumption** *(ASVS V11)* | Saturación de CPU/RAM con fotos de 8 MB, consultas lentas o abuso de endpoints. | Presigned URLs directas a R2 (`<= 5 MB`, máx. 5 fotos), `AddRateLimiter` por IP/`UserId`, `SET LOCAL statement_timeout = '5s'`, `Maximum Pool Size=15`. |
| **API5:2023 Broken Function Level Authorization** *(ASVS V4.1)* | Usuario sin correo verificado publica productos o usuario `Student` accede a rutas `Admin`. | Políticas explícitas `VerifiedStudent` (`email_verified == "true"`) y `AdminOnly` (`role == "Admin"`) en `.RequireAuthorization(...)`. |
| **API6:2023 Unrestricted Access to Sensitive Flows** | Fuerza bruta al código OTP de entrega o acaparamiento de stock/citas. | Límite `failed_attempts <= 5` en `appointments`, `OtpCompletePolicy` (5 req/5 min), `OrderCreatePolicy` y penalización `NoShow` (`blocked_until`). |
| **API7:2023 Server-Side Request Forgery (SSRF)** | Manipulación de URLs de imágenes para que el backend haga peticiones internas. | El backend genera el `r2ObjectKey` determinístico (`products/{universityId}/{productId}/{uuidv7}.{ext}`) y solo consulta el bucket R2 configurado por servidor. |
| **API8:2023 Security Misconfiguration** *(ASVS V14)* | Cabeceras faltantes, CORS abierto, secretos en repo o contenedores con shell. | CSP con nonces, HSTS, CORS allowlist estricto, imagen `noble-chiseled` sin shell, `AddProblemDetails()` sin filtrar detalles internos en producción. |
| **API9:2023 Improper Inventory Management** | Exposición de OpenAPI o endpoints de diagnóstico en producción. | `app.MapOpenApi()` habilitado **solo** en `Development` / `Staging`; `/healthz` sin datos sensibles de infraestructura. |
| **API10:2023 Unsafe Consumption of APIs** | Subida de binarios maliciosos a R2 o fallos en Resend API. | Validación de magic bytes reales en R2 (`HeadObject` + `GetObject` range) y `HttpClient` con timeouts cortos y `CancellationToken` hacia Resend. |

---

### 1.3 Cumplimiento de la Ley N.° 29733 (Protección de Datos Personales — Perú)

La plataforma trata datos personales de estudiantes universitarios bajo la **Ley N.° 29733** y su Reglamento:

1. **Inventario de PII Estudiantil:**
   - `users`: `institutional_email` (`@utp.edu.pe`).
   - `student_profiles`: `student_code`, `full_name`, `career`, `default_campus_id`.
2. **Principio de Minimización y Finalidad:**
   - Se prohíbe recolectar DNI, número telefónico personal, dirección domiciliaria o fecha de nacimiento en el MVP.
   - Los datos se usan exclusivamente para autenticar pertenencia a la universidad, mostrar reputación en campus y coordinar entregas en `MeetingPoint`.
3. **Consentimiento Informado en el Registro:**
   - `POST /api/auth/register` exige `acceptPrivacyPolicy = true` y registra `privacy_accepted_at` y `terms_version` en `users`. Sin consentimiento explícito se rechaza con `400 ValidationProblem`.
4. **Derechos ARCO (Acceso, Rectificación, Cancelación, Oposición):**
   - **Acceso / Portabilidad:** `GET /api/account/export` retorna en JSON estructurado los datos del usuario, perfil, historial de órdenes y penalizaciones.
   - **Rectificación:** `PATCH /api/account/profile` permite actualizar `full_name`, `career` y `default_campus_id`. (`institutional_email` y `student_code` solo se corrigen previa validación de identidad).
   - **Cancelación y Oposición (`DELETE /api/account`):**
     - **Regla de Integridad vs. Derecho de Supresión:** Si el estudiante tiene órdenes activas (`PendingAppointment` o `Confirmed`), debe completarlas o cancelarlas antes de cerrar su cuenta (`409 Conflict`).
     - Cuando no hay órdenes activas, el sistema ejecuta **Anonimización Irreversible** dentro de una transacción ACID:
       - `users`: `institutional_email = 'deleted_' || id || '@anonymized.qhatu.local'`, `password_hash = 'ANONYMIZED'`, `is_active = false`, `email_verified = false`, `anonymized_at = now()`.
       - `student_profiles`: `student_code = 'DEL-' || left(id::text, 8)`, `full_name = 'Usuario Eliminado'`, `career = 'N/A'`.
       - Elimina registros de `verification_tokens`, `favorites`, `carts` y revoca todas las sesiones activas en Upstash Redis.
       - Las órdenes históricas (`orders`, `order_status_history`) se conservan desvinculadas de PII identificable para integridad contable/operativa de la contraparte.
5. **Política de Retención:**
   - `verification_tokens` expirados o usados: purga periódica tras **7 días**.
   - `security_audit_logs`: retención de **12 meses** con `ip_hash` pseudonimizado (HMAC-SHA256 con rotación mensual/anual o pepper dedicado).

---

## 2. Estrategia de Encriptación, Hashing y Gestión de Llaves (KMS)

### 2.1 Cifrado en Tránsito (TLS 1.3 Obligatorio)

| Tramo de Comunicación | Protocolo y Configuración Obligatoria |
| :--- | :--- |
| **Navegador ↔ Vercel (`qhatu-web`)** | **TLS 1.3** obligatorio + `Strict-Transport-Security: max-age=63072000; includeSubDomains; preload`. |
| **Vercel BFF ↔ Render (`Qhatu.Api`)** | **HTTPS / TLS 1.3** exclusivo. Prohibido tráfico HTTP plano entre edge y origen. |
| **Render ↔ PostgreSQL 17 (Neon/Supabase)** | Conexión vía Pooler con `SSL Mode=VerifyFull;` (o `Require` con verificación de CA del proveedor) en el connection string de Npgsql. |
| **Render ↔ Upstash Redis** | Esquema **`rediss://`** (TLS 1.3 obligatorio). |
| **Navegador / Render ↔ Cloudflare R2** | **HTTPS (TLS 1.3)** exclusivo para Presigned URLs y SDK S3-compatible. |
| **Render ↔ Resend HTTP API** | **HTTPS (TLS 1.3)**; prohibido SMTP plano. |

---

### 2.2 ADR-SEC-01: Cifrado en Reposo vs. Cifrado en Capa de Aplicación

- **Contexto:** Qhatu almacena PII (`institutional_email`, `student_code`, `full_name`) y ejecuta búsquedas de catálogo (`pg_trgm`) e índices `UNIQUE` con presupuesto estricto de latencia (`p95 < 300 ms`) y RAM (`512 MB`).
- **Decisión:**
  1. Confiar en el **cifrado en reposo gestionado (AES-256)** a nivel de disco/volumen en Neon/Supabase, Upstash Redis y Cloudflare R2 para tablas generales.
  2. Aplicar **cifrado autenticado en capa de aplicación (AES-256-GCM)** **únicamente** donde el dato deba recuperarse en claro para el usuario autorizado y represente un secreto operativo: `appointments.otp_ciphertext` (y ASP.NET Core Data Protection si se persisten cookies/tokens auxiliares).
  3. **No cifrar** en capa de aplicación `institutional_email`, `student_code` ni `products.title`, ya que el cifrado probabilístico impediría índices `UNIQUE`, joins y búsqueda textual `pg_trgm`.
- **Consecuencias:** Se mantiene integridad referencial y rendimiento de consultas sin exponer secretos operativos (`otp_qr_code`) en texto plano ante un volcado de BD.

---

### 2.3 Especificación Criptográfica de Hashing y Tokens

| Dato / Tabla | Algoritmo y Parámetros | Justificación Técnica |
| :--- | :--- | :--- |
| **`users.password_hash`** | **Argon2id** (`m = 19456 KiB` [19 MiB], `t = 2`, `p = 1`, salt CSPRNG 16 B, tag 32 B) | Cumple OWASP Password Storage Cheat Sheet. Calibrado a 19 MiB + `SemaphoreSlim(4)` para evitar OOM en contenedores Render de 512 MB RAM bajo picos de login. |
| **`verification_tokens.token_hash`** | **SHA-256** (hex 64 chars) sobre token CSPRNG de 32 bytes (`RandomNumberGenerator.GetBytes(32)`) | Alta entropía (256 bits) hace innecesario KDF lento; almacenamiento seguro ante exposición de BD. |
| **Refresh Tokens (Upstash Redis)** | Token opaco CSPRNG 32 bytes; en Redis se guarda **`HMAC-SHA256(token, Crypto__RefreshTokenPepper)`** | Si Redis se ve comprometido, el atacante no puede reconstruir tokens válidos para suplantar sesiones. |
| **`appointments.otp_hash` & `otp_ciphertext`** | `otp_hash`: **HMAC-SHA256(otp + appointmentId, Crypto__OtpPepper)** (`varchar(64)`).<br>`otp_ciphertext`: **AES-256-GCM** (`v1:{nonce12B}:{ciphertext}:{tag16B}` en Base64) | Permite validar el OTP en tiempo constante sin descifrar (`otp_hash`) y mostrar el código/QR exclusivamente al `buyer_id` en `GET /api/orders/{id}` (`otp_ciphertext`). |

---

### 2.4 Gestión y Rotación de Secretos sin Downtime

> **Regla absoluta:** Prohibido versionar secretos en Git o `appsettings.json`. En local usar `dotnet user-secrets` y `.env.local` (en `.gitignore`); en producción usar Variables de Entorno / Secret Files de Render y Vercel.

| Secreto | Estrategia de Rotación sin Downtime | Frecuencia |
| :--- | :--- | :--- |
| **`Jwt__SigningKeys`** (HS256 ≥ 256 bits) | Configurar array de llaves con `kid` en el header JWT. Firmar siempre con la llave más reciente (`Current`); validar contra `[Current, Previous]` durante la ventana de vida del Access Token (`15 min`). Retirar `Previous` tras 20 min. | Cada 90 días |
| **`Crypto__RefreshTokenPepper` / `OtpPepper`** | Soportar `CurrentPepper` y `PreviousPepper` en verificación durante el TTL máximo del artefacto (7 días para Refresh Token; duración de cita para OTP). | Cada 180 días |
| **`Crypto__AesKey`** (256 bits) | Prefijo de versión en `otp_ciphertext` (`v1:...`, `v2:...`). Cifrar siempre con la versión actual y descifrar seleccionando la llave por prefijo hasta que expiren las citas activas. | Cada 180 días |
| **Cloudflare R2 / Resend / Redis / DB** | Generar segunda credencial en el proveedor → actualizar env var en Render/Vercel → verificar `/healthz` → revocar credencial anterior. | Cada 90–180 días o ante incidente |

---

## 3. Blindaje Técnico de Arquitectura

### 3.1 Backend (.NET 10 Minimal APIs)

1. **Autenticación y Autorización Basada en Claims:**
   - Configurar `JwtBearerOptions`: `MapInboundClaims = false`, `ValidateIssuer = true`, `ValidateAudience = true`, `ValidateLifetime = true`, `ClockSkew = TimeSpan.FromSeconds(30)`.
   - Claims obligatorios en Access Token: `sub` (`UserId`), `university_id`, `email_verified`, `role`.
   - Políticas registradas en `Program.cs`:
     - `AuthenticatedStudent`: usuario autenticado con `university_id` válido.
     - `VerifiedStudent`: requiere además claim `email_verified == "true"`. Obligatoria en `POST /api/products`, `PUT /api/seller-availabilities`, `POST /api/orders`.
     - `AdminOnly`: requiere `role == "Admin"`.
2. **Protección Anti-IDOR por Recurso:**
   - **Products (`PUT`, `DELETE`, `presigned-upload`, `images`):** Validar `product.SellerId == currentUserId && product.UniversityId == currentUniversityId`.
   - **Orders (`GET /api/orders/{id}`):** Validar `(order.BuyerId == currentUserId || order.SellerId == currentUserId) && order.UniversityId == currentUniversityId`.
   - **Appointments (`confirm`, `complete`, `no-show`):** Validar `appointment.SellerId == currentUserId && appointment.UniversityId == currentUniversityId`.
   - Toda denegación por propiedad o tenant distinto debe registrarse en `security_audit_logs` con `outcome = 'Denied'`.
3. **Sanitización de Logs Estructurados:**
   - Prohibido loguear contraseñas, JWTs, Refresh Tokens, `OtpQrCode`, `Authorization`, `Cookie`, `institutional_email`, `student_code` o `full_name`.
   - Configurar redacción automática (`[Redacted]`) en el proveedor de logging estructurado y desactivar el logging de cuerpos HTTP en rutas `/api/auth/*` y `/api/appointments/*/complete`.
4. **CORS Restrictivo:**
   - Orígenes permitidos explícitos: `https://qhatu.pe`, `https://www.qhatu.pe` (y `http://localhost:3000` únicamente en `Development`). Prohibido `AllowAnyOrigin()`.
5. **Rate Limiting Distribuido (`AddRateLimiter`):**

| Política | Aplicada en | Límite Recomendado | Respuesta al Exceder |
| :--- | :--- | :--- | :--- |
| `AuthLogin` | `POST /api/auth/login` | 5 req / 1 min por IP | `429` (`ProblemDetails`) + `Retry-After` |
| `AuthRegister` | `POST /api/auth/register` | 3 req / 5 min por IP | `429` (`ProblemDetails`) + `Retry-After` |
| `AuthForgot` | `POST /api/auth/forgot-password` | 3 req / 15 min por IP | `429` (`ProblemDetails`) + `Retry-After` |
| `PresignedUpload` | `POST /api/products/{id}/presigned-upload` | 10 req / 1 min por `UserId` | `429` (`ProblemDetails`) + `Retry-After` |
| `OtpComplete` | `POST /api/appointments/{id}/complete` | 5 req / 5 min por `(UserId, AppointmentId)` | `429` (`ProblemDetails`) + `Retry-After` |
| `OrderCreate` | `POST /api/orders` | 5 req / 1 min por `UserId` | `429` (`ProblemDetails`) + `Retry-After` |

---

### 3.2 Frontend (Next.js App Router + BFF Proxy)

1. **Cabeceras de Seguridad HTTP (`src/middleware.ts` + `next.config.ts`):**
   - Generar un **nonce criptográfico por request** (`crypto.randomUUID()` en Base64) en `middleware.ts` y pasarlo vía `x-nonce` a los Server Components:
     - `Content-Security-Policy`:
       `default-src 'self'; script-src 'self' 'nonce-{nonce}' 'strict-dynamic'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob: https://<r2-public-domain>; connect-src 'self' https://<r2-s3-endpoint>; font-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'; upgrade-insecure-requests;`
     - `Strict-Transport-Security: max-age=63072000; includeSubDomains; preload`
     - `X-Frame-Options: DENY`
     - `X-Content-Type-Options: nosniff`
     - `Referrer-Policy: strict-origin-when-cross-origin`
     - `Permissions-Policy: camera=(self), microphone=(), geolocation=()` *(cámara habilitada solo para `self` por el lector QR en `/appointments`)*.
2. **Protección CSRF en el BFF Route Handler (`/api/[...path]/route.ts`):**
   - En todo método mutador (`POST`, `PUT`, `PATCH`, `DELETE`):
     1. Validar que la cabecera `Origin` (o `Referer` en su defecto) coincida exactamente con el origen permitido (`NEXT_PUBLIC_APP_URL`).
     2. Exigir la cabecera personalizada `X-Requested-With: QhatuWeb` en llamadas desde cliente (bloquea *simple requests* HTML form/CORS cross-site).
     3. Eliminar cabeceras suplantables (`X-Forwarded-For`, `X-Real-IP`) antes de reenviar a Render y rechazar cuerpos `> 1 MB` en el BFF (los binarios de imagen van directo a R2).
3. **Prevención de XSS:**
   - Prohibido `dangerouslySetInnerHTML`, `eval()` o inyección directa de HTML.
   - Validar que toda `public_url` de imagen comience con `https://<r2-public-domain>/products/`.

---

### 3.3 Storage Multimedia (Cloudflare R2)

1. **Eliminación de Metadatos EXIF/GPS (Privacidad del Estudiante):**
   - Las fotos tomadas con smartphones contienen coordenadas GPS de la vivienda o aula del estudiante y modelo de dispositivo.
   - Antes de ejecutar el `PUT` a la Presigned URL de R2, el cliente en Next.js debe procesar la imagen mediante `createImageBitmap` + `<canvas>` (re-codificando a WebP/JPEG), lo cual **elimina automáticamente el 100% de metadatos EXIF/GPS/XMP** y reduce el peso a ~200–500 KB.
2. **Validación de Magic Bytes y Prefijo en Backend:**
   - En `POST /api/products/{id}/presigned-upload`, el backend genera el `r2ObjectKey` determinístico:
     `products/{universityId}/{productId}/{uuidv7}.{ext}`.
   - En `POST /api/products/{id}/images` (`ConfirmProductImage`):
     1. Verificar que `r2ObjectKey` comience exactamente con `products/{currentUniversityId}/{productId}/` (previene secuestro de objetos entre productos o universidades).
     2. Ejecutar `HeadObject` en R2 verificando `ContentLength <= 5_242_880` (5 MB).
     3. Ejecutar `GetObject` con rango `bytes=0-15` y validar **magic bytes** reales:
        - JPEG: `FF D8 FF`
        - PNG: `89 50 4E 47 0D 0A 1A 0A`
        - WebP: `52 49 46 46` (`RIFF`) + bytes `8..11` = `57 45 42 50` (`WEBP`)
     4. Si la firma no coincide, ejecutar `DeleteObject` inmediato en R2 y retornar `400 Bad Request` (`ProblemDetails`).

---

### 3.4 Base de Datos (PostgreSQL 17)

1. **Principio de Mínimo Privilegio (`qhatu_app` vs `qhatu_migrator`):**
   - `qhatu_migrator`: dueño del esquema, usado **únicamente** en CI/despliegue para DDL (`001_schema_qhatu.sql` / EF Core Migrations) vía endpoint directo.
   - `qhatu_app`: usado por `Qhatu.Api` en runtime vía Pooler. Sin `SUPERUSER`, sin `BYPASSRLS`, sin `CREATEDB`, sin `CREATEROLE`, sin permisos `DROP`/`ALTER`/`TRUNCATE`. Solo `SELECT, INSERT, UPDATE, DELETE` en las tablas de aplicación (`security_audit_logs` solo `INSERT, SELECT`).
2. **Verificación de RLS:**
   - Las 10 tablas con `university_id` tienen `ENABLE ROW LEVEL SECURITY` y `FORCE ROW LEVEL SECURITY`.
   - `TenantDbTransactionInterceptor` ejecuta `SELECT set_config('app.current_university_id', @university_id::text, true);` y `SET LOCAL statement_timeout = '5s';` al iniciar cada transacción tenant.
3. **Trazabilidad de Seguridad (`security_audit_logs`):**
   - Registra eventos de seguridad críticos (`LoginFailed`, `RefreshTokenReuseDetected`, `PasswordResetRequested`, `OtpValidationFailed`, `OtpLocked`, `AccessDeniedIdor`, `AccountAnonymized`, `NoShowReported`) sin almacenar PII ni secretos en texto plano.

---

## 4. Matriz de Amenazas STRIDE para Qhatu

| Categoría STRIDE | Amenaza Identificada | Componente Afectado | Severidad | Mitigación Obligatoria | Test Asociado |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **S — Spoofing** | Suplantación de estudiante UTP usando correo externo o token JWT alterado (`alg: none`). | `Auth`, `JWT Middleware` | Crítica | Validación contra `universities.allowed_domains` + verificación real vía Resend + validación estricta de firma/issuer/audience en JWT. | `ST-03`, `CU-01` |
| **S — Spoofing** | Robo y reuso de Refresh Token interceptado. | `Auth`, `Upstash Redis` | Alta | Cookie `HttpOnly; Secure; SameSite=Lax` + HMAC-SHA256 en Redis + detección de reuso con revocación de `family_id`. | `IT-06` |
| **T — Tampering** | Manipulación de `total`, `unit_price` o stock negativo en checkout; *race conditions*. | `Orders`, `Products` | Crítica | Recálculo 100% server-side + `UPDATE ... WHERE stock >= @qty` ordenado por `product_id` + `xmin` (`IsRowVersion()`). | `IT-02`, `IT-03`, `IT-05` |
| **T — Tampering** | Subida de archivo HTML/JS/EXE disfrazado de imagen `.jpg` a Cloudflare R2. | `Products`, `R2` | Alta | Validación de magic bytes (primeros 16 bytes) en `ConfirmProductImage` + borrado inmediato si falla + `X-Content-Type-Options: nosniff`. | `ST-06` |
| **R — Repudiation** | Vendedor niega entrega o comprador niega haber faltado a la cita (*No-Show*). | `Appointments`, `Orders` | Media | `order_status_history` inmutable con `actor_id` y timestamp + `user_penalties` + `security_audit_logs`. | `IT-07` |
| **I — Information Disclosure** | Fuga de datos entre universidades por olvido de filtro `WHERE university_id = ...`. | `PostgreSQL 17` | Crítica | `FORCE ROW LEVEL SECURITY` + FKs compuestas + rol `qhatu_app` sin `BYPASSRLS` + `TenantDbTransactionInterceptor`. | `IT-01`, `ST-02` |
| **I — Information Disclosure** | Acceso IDOR a órdenes/citas de otro usuario o fuga de ubicación GPS en fotos EXIF. | `Orders`, `R2`, `Logs` | Alta | Verificación `BuyerId/SellerId == currentUserId`, re-encoding `<canvas>` anti-EXIF en cliente y redacción de PII en logs. | `ST-01` |
| **D — Denial of Service** | Agotamiento de conexiones PG17 en pico 12–2 PM, OOM por Argon2id o abuso de OTP/Auth. | `API`, `PG17`, `Redis` | Alta | `Maximum Pool Size=15` + Pooler + `statement_timeout=5s` + `SemaphoreSlim(4)` en Argon2id + `AddRateLimiter`. | `IT-08`, `ST-04` |
| **E — Elevation of Privilege** | Cuenta no verificada (`email_verified=false`) publica productos o ejecuta CSRF contra el BFF. | `BFF`, `Authorization` | Alta | Política `VerifiedStudent`, validación `Origin` + `X-Requested-With` en `/api/[...path]/route.ts`, CSP con nonces. | `ST-03`, `ST-05`, `ST-07` |
