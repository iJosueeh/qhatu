# 08 — Estrategia de Pruebas y Matriz de Verificación

> Documento técnico de QA y verificación (Diátaxis: *How-to* & *Reference*). Define la pirámide de pruebas, la matriz de trazabilidad hacia `RF`/`RNF`/`CU`, los tests de integración obligatorios sobre **PostgreSQL 17 real** y la suite **E2E con Playwright**.

---

## 1. Pirámide de Pruebas y Herramientas

| Nivel | Tecnología / Herramienta | Qué Verifica | Criterio de Ejecución |
| :--- | :--- | :--- | :--- |
| **Unitario (.NET)** | xUnit + FluentAssertions `7.2.0` (Apache 2.0) | Validadores Data Annotations, cálculos de `total` server-side, reglas de `NoShow` (`score_delta = -0.50`), conversión `America/Lima`. | En cada build (`dotnet test`), sin BD ni red. |
| **Integración (.NET + PG17 + Redis)** | `WebApplicationFactory<Program>` + **Testcontainers (`PG17` & `Redis`)** | **RLS** (`app.current_university_id`), concurrencia `xmin`, colisión `23P01`, stock atómico concurrente, rotación/reuso de Refresh Token, RFC 9457. | Contra contenedor PG17 real (prohibido mockear Postgres para RLS/concurrencia). |
| **Contratos API** | Archivo `Qhatu.Api.http` + OpenAPI `/openapi/v1.json` | Smoke tests manuales y verificación de `ProblemDetails` RFC 9457. | En desarrollo local por cada slice REPR completado. |
| **Componentes UI** | Vitest + React Testing Library | Agrupación de carrito por `(sellerId, campusId)`, selector de `seller_availabilities`, manejo de `409 Conflict`. | `npm test` en `frontend/qhatu-web`. |
| **End-to-End (E2E)** | **Playwright** (`playwright-best-practices`) | Flujos completos comprador/vendedor en navegador real con cookies `HttpOnly` vía BFF. | Pre-release / Fase F contra entorno local completo. |

---

## 2. Matriz de Pruebas Críticas de Integración (PostgreSQL 17 Real)

| Caso de Prueba | Requerimiento | Escenario y Aserción Obligatoria |
| :--- | :--- | :--- |
| **IT-01: Aislamiento RLS** | `RNF-05` | Ejecutar consulta con `qhatu_app` sin `app.current_university_id` → **0 filas** en `products` y `student_profiles`. Con `university_id` de otra universidad → **0 filas** de UTP. |
| **IT-02: Stock Atómico Concurrente** | `RF-15`, `RNF-06` | Dos `Task` paralelas ejecutan `POST /api/orders` por la última unidad (`stock = 1`). Resultado exacto: **1 × `201 Created`** (`stock = 0`, `status = OutOfStock`) y **1 × `409 Conflict`** (`ProblemDetails`). |
| **IT-03: Anti-Deadlock Multi-Ítem** | `RF-15` | Dos órdenes concurrentes compran productos `(A, B)` y `(B, A)` simultáneamente. Ambas transacciones completan o retornan `409` sin deadlock (`40P01`). |
| **IT-04: Colisión de Citas (`23P01`)** | `RF-17`, `RNF-06` | Vendedor confirma cita 1 (`12:00–12:30`) y luego intenta confirmar cita 2 (`12:15–12:45`). Cita 2 falla con `23P01` mapeado a **`409 Conflict` (`ProblemDetails`)**. |
| **IT-05: Concurrencia Optimista `xmin`** | `RF-09`, `RNF-06` | Dos `PUT /api/products/{id}` con el mismo `Version` (`xmin`). El segundo retorna **`409 Conflict`**. |
| **IT-06: Rotación y Reuso Refresh Token** | `RF-04`, `RNF-07` | Usar `refresh_token_1` emite `refresh_token_2`. Reutilizar `refresh_token_1` revoca toda la `family_id` en Redis y rechaza `refresh_token_2` con **`401 Unauthorized`**. |
| **IT-07: Penalización por 2 `NoShow`** | `RF-19` | Reportar 2 `NoShow` al mismo comprador → `missed_appointments == 2`, `reputation_score == 4.00`, `blocked_until > now()`, y siguiente `POST /api/orders` retorna **`403 Forbidden`**. |
| **IT-08: `statement_timeout = 5s`** | `RNF-02` | Consulta simulada con `pg_sleep(6)` dentro de transacción tenant es abortada por PG17 (`57014`) y mapeada a **`504 Gateway Timeout`**. |
| **IT-09: Health Checks `/healthz` y `/readyz`** | `RNF-01`, `API9` | `/healthz` retorna `200` sin I/O; `/readyz` retorna `200` con PG17/Redis activos y `503` si Redis/PG está caído, sin filtrar connection strings ni hostnames. |

---

## 3. Suite E2E con Playwright (`frontend/qhatu-web/e2e/`)

### Flujos Obligatorios
1. **`auth-utp.spec.ts` (`CU-01`, `CU-02`):** Registro con `@gmail.com` rechazado en UI → registro con `@utp.edu.pe` → verificación por token → login con cookie `HttpOnly` persistente tras recarga (`page.reload()`).
2. **`seller-product-r2.spec.ts` (`CU-03`, `CU-05`):** Creación de producto → interceptar `presigned-upload` y `PUT` directo a R2 (mocked R2 endpoint en E2E local) → configuración de bloque en `seller_availabilities` → producto visible en catálogo SSR `/`.
3. **`checkout-appointment-otp.spec.ts` (`CU-06`..`CU-08`):** Comprador agrega producto al carrito → selecciona `MeetingPoint` y horario → crea orden (`PendingAppointment`) → vendedor confirma cita (`Confirmed`) → validación OTP/QR → orden en estado `Delivered`.

### Buenas Prácticas Playwright
- Usar **Storage State** separado (`buyer.json`, `seller.json`) para aislar contextos de navegador.
- Usar locators accesibles (`getByRole`, `getByLabel`) y **nunca** `waitForTimeout` arbitrarios.
- Verificar en red (`page.waitForResponse`) que `PUT` a R2 **no** pasa por `/api/` de Next.js.

---

## 4. Matriz de Pruebas de Seguridad Automatizadas (Fase F)

> Suite obligatoria de verificación AppSec alineada a [10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md), ejecutable en CI/pre-release sobre `WebApplicationFactory<Program>` + PG17/Redis reales y Playwright.

| Caso de Prueba | Amenaza / Control | Escenario y Aserción Obligatoria |
| :--- | :--- | :--- |
| **ST-01: Anti-IDOR en Recursos** | `API1` / `A.8.3` | Usuario B intenta `GET /api/orders/{id}`, `PUT /api/products/{id}` o `POST /api/appointments/{id}/confirm` de Usuario A → **`403 Forbidden`** / **`404 Not Found`** + registro `Denied` en `security_audit_logs`. |
| **ST-02: Prevención de Bypass RLS** | `RNF-05` / `A.8.3` | Conexión con rol `qhatu_app` sin `app.current_university_id` o con UUID de otra universidad → **`0` filas** en las 10 tablas protegidas por `FORCE ROW LEVEL SECURITY`. |
| **ST-03: JWT Tampering y `alg=none`** | `API2` / `ASVS V3` | Enviar JWT con `alg: none`, firma alterada, `university_id` manipulado o `email_verified: false` en ruta `VerifiedStudent` → **`401 Unauthorized`** / **`403 Forbidden`**. |
| **ST-04: Brute Force OTP y Rate Limit** | `API6` / `A.8.28` | 5 intentos erróneos en `POST /api/appointments/{id}/complete` bloquean la cita (`failed_attempts == 5`); el 6.º intento o exceso de ráfaga retorna **`429 Too Many Requests`** (`ProblemDetails`) con `Retry-After`. |
| **ST-05: Protección CSRF en BFF** | `ASVS V4` / `BFF` | `POST /api/orders` hacia `/api/[...path]` sin cabecera `X-Requested-With: QhatuWeb` o con `Origin: https://evil.example` → **`403 Forbidden`** antes de llegar a Render. |
| **ST-06: Spoofing Magic Bytes y Clave R2** | `API10` / `R2` | Subir archivo `.html`/`.exe` renombrado a `.jpg` o enviar `r2ObjectKey` de otro `universityId` a `POST /api/products/{id}/images` → **`400 Bad Request`** / **`403 Forbidden`** y objeto eliminado de R2. |
| **ST-07: Cabeceras CSP y Hardening HTTP** | `API8` / `XSS` | Playwright verifica en respuesta de `/` y `/appointments` la presencia de `Content-Security-Policy` (con `nonce` dinámico, sin `unsafe-eval`), `Strict-Transport-Security`, `X-Frame-Options: DENY` y `X-Content-Type-Options: nosniff`. |
| **ST-08: Anonimización ARCO (Ley 29733)** | `Ley N.° 29733` | `DELETE /api/account` sin órdenes activas anonimiza `institutional_email`, `student_code`, `full_name` y `career`, revoca sesiones en Redis (`401` en siguiente `/refresh`) y conserva `orders` históricas íntegras. |
| **ST-09: Redacción de PII y RFC 9457 en Producción** | `A.8.15`, `API8` | En entorno `Production`, una excepción simulada en `Auth` y un `500` no controlado no filtran `Password`, `Token`, `InstitutionalEmail` ni *stack traces* en `stdout` ni en `ProblemDetails.Detail`. |

> **Referencia de diseño futuro (Fase 2 — fuera del alcance del MVP):** La estrategia de idempotencia, concurrencia, webhooks y conciliación para pagos con tarjeta (Culqi / Stripe) está documentada en [13-ADR-PASARELA-PAGOS-FASE2.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/13-ADR-PASARELA-PAGOS-FASE2.md).
