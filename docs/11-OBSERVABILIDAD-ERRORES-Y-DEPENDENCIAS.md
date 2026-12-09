# 11 — Observabilidad, Manejo de Errores (RFC 9457), Validaciones y Matriz de Dependencias

> Documento maestro de SRE, resiliencia y arquitectura transversal del backend (`Qhatu.Api`) previo a la Fase A (Diátaxis: *Reference* + *Explanation* + *ADRs*). Define el diseño de telemetría bajo presupuesto estricto de memoria (**≤ 120 MB RAM**), el catálogo estándar de errores **RFC 9457**, la arquitectura de validaciones en 3 capas y la matriz oficial de paquetes NuGet compatibles con **.NET 10 (JIT estándar)**.

---

## 1. Observabilidad y Telemetría (`≤ 120 MB RAM`)

El contenedor de producción (`mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled`, 512 MB RAM en Render) impone un presupuesto de memoria estricto. Toda la instrumentación está diseñada para mantener la huella en reposo entre **80 y 105 MB RSS**.

### 1.1 Flujo de Correlación BFF ↔ `Qhatu.Api`

```mermaid
flowchart LR
    BFF["Next.js BFF (/api/[...path])"] -->|"X-Correlation-Id + traceparent (W3C)"| MW["CorrelationIdMiddleware"]
    MW -->|"LogContext + Activity.Current"| EP["REPR Endpoint + Service"]
    EP -->|"Serilog Compact JSON (PII Redacted)"| STDOUT["stdout (Render Log Drain)"]
    EP -->|"OTel Traces/Metrics (Bounded Batch, 10% Sample)"| OTLP["OTLP/HTTP Collector (Condicional)"]
    MW -->|"Headers: X-Correlation-Id, X-Trace-Id + ProblemDetails"| BFF
```

1. **`Middleware/CorrelationIdMiddleware.cs`:**
   - Lee la cabecera entrante `X-Correlation-Id` (si cumple formato ASCII alfanumérico/guiones y longitud `<= 64` caracteres); en caso contrario, genera `Guid.CreateVersion7().ToString("N")`.
   - Propaga la cabecera W3C `traceparent` automáticamente mediante `Activity.Current` de ASP.NET Core.
   - Agrega `CorrelationId` y `TraceId` al `LogContext` de Serilog, a las cabeceras de respuesta (`X-Correlation-Id`, `X-Trace-Id`) y a `ProblemDetails.Extensions`.

### 1.2 Logging Estructurado y Política de Redacción de PII

- **Motor:** `Serilog.AspNetCore` + `Serilog.Formatting.Compact` (`RenderedCompactJsonFormatter` hacia `Console` / `stdout` en `Staging`/`Production`; formato legible en `Development`).
- **Niveles mínimos:** `Information` por defecto, con overrides en `Warning` para `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore.Database.Command` y `System.Net.Http.HttpClient` para evitar ruido y asignaciones innecesarias.
- **Política Estricta de Redacción (Ley N.° 29733 + OWASP ASVS):**
  - **Campos prohibidos en logs:** `Password`, `NewPassword`, `ConfirmPassword`, `Token`, `RefreshToken`, `AccessToken`, `OtpQrCode`, `Authorization`, `Cookie`, `Set-Cookie`, `InstitutionalEmail`, `StudentCode`, `FullName`.
  - **Controles obligatorios en código:**
    1. `SensitiveDataDestructuringPolicy : IDestructuringPolicy` intercepta propiedades sensibles en objetos desestructurados y las reemplaza por `"[REDACTED]"`.
    2. Prohibido desestructurar (`{@Request}`) DTOs de `Features/Auth/` o `CompleteAppointmentOtpRequest`.
    3. Desactivar explícitamente el logging de cuerpos HTTP (`HttpLoggingFields.RequestBody` / `ResponseBody`) en rutas `/api/auth/*` y `/api/appointments/*/complete`.
    4. En `security_audit_logs`, registrar únicamente `user_id` (UUID) e `ip_hash` (HMAC-SHA256).

### 1.3 OpenTelemetry Ligero (Traces + Metrics)

- **Exportación condicional:** `.AddOtlpExporter(...)` se registra **únicamente** cuando existe `OTEL_EXPORTER_OTLP_ENDPOINT` en variables de entorno, usando protocolo **`OtlpExportProtocol.HttpProtobuf`** (evita dependencias pesadas de gRPC en la imagen *chiseled*).
- **Instrumentaciones habilitadas:**
  - `Tracing`:
    - `AddAspNetCoreInstrumentation` (excluyendo `/healthz`, `/readyz` y `/openapi/*`).
    - `AddHttpClientInstrumentation` (llamadas salientes a Cloudflare R2 y Resend API).
    - `AddNpgsql()` (sin incluir valores literales de parámetros SQL en los spans).
    - `AddRedisInstrumentation` (operaciones contra Upstash Redis).
  - `Sampling`: `ParentBasedSampler(new TraceIdRatioBasedSampler(0.10))` en producción (10 % de trazas base; 100 % si el BFF propaga muestreo o ante error).
  - `BatchExportProcessorOptions`: `MaxQueueSize = 512`, `ScheduledDelayMilliseconds = 5000`, `MaxExportBatchSize = 128` para acotar la memoria del buffer.
- **Métricas (`Meter("Qhatu.Api")`):**
  - `http.server.request.duration` (latencia p95 y tasa de errores `4xx`/`5xx`).
  - `db.client.connections.usage` (saturación del pool Npgsql `Maximum Pool Size=15`).
  - Contadores de negocio: `qhatu.orders.created` y `qhatu.orders.stock_conflicts`.

### 1.4 Health Checks Reales (`/healthz` y `/readyz`)

| Endpoint | Tipo | Verificaciones | Timeout | Uso |
| :--- | :--- | :--- | :---: | :--- |
| `GET /healthz` | **Liveness** | Self-check en memoria (sin I/O externo). | `< 5 ms` | Probe de vida en Render y ping externo cada 12 min. |
| `GET /readyz` | **Readiness** | PostgreSQL Pooler (`SELECT 1;`) + Upstash Redis (`PING`). | `2,000 ms` por check | Despliegues *zero-downtime* en Render y verificación local. |

> **Regla de Seguridad (`API9`):** Ambos endpoints devuelven solo `200 OK` (`Healthy`) o `503 Service Unavailable` (`Unhealthy`) con un cuerpo mínimo, sin exponer *connection strings*, versiones de motor ni nombres de host internos.

---

## 2. Manejo Estandarizado de Errores (RFC 9457 `ProblemDetails`)

El manejador global reside en `Middleware/GlobalExceptionHandler.cs` implementando `IExceptionHandler` y se registra junto con `builder.Services.AddProblemDetails()`.

### 2.1 Catálogo Oficial de Errores y Mapeo HTTP

| Excepción / Código PostgreSQL | HTTP Status | `type` URI | `errorCode` | Mensaje Seguro al Usuario (ES) |
| :--- | :---: | :--- | :--- | :--- |
| `DbUpdateConcurrencyException` (`xmin`) | `409 Conflict` | `https://qhatu.pe/errors/concurrency-conflict` | `CONCURRENCY_CONFLICT` | *"El registro fue modificado por otra operación reciente. Actualiza e inténtalo de nuevo."* |
| `PostgresException` `23P01` (`ex_appointments_no_seller_overlap`) | `409 Conflict` | `https://qhatu.pe/errors/schedule-conflict` | `APPOINTMENT_OVERLAP` | *"El vendedor ya tiene una cita confirmada en ese rango horario."* |
| `PostgresException` `23P01` (`ex_seller_availabilities_no_overlap`) | `409 Conflict` | `https://qhatu.pe/errors/availability-conflict` | `AVAILABILITY_OVERLAP` | *"El bloque horario se cruza con otra disponibilidad ya registrada."* |
| `PostgresException` `23505` (`uq_users_institutional_email`) | `409 Conflict` | `https://qhatu.pe/errors/duplicate-email` | `EMAIL_ALREADY_REGISTERED` | *"Ya existe una cuenta registrada con este correo institucional."* |
| `PostgresException` `23505` (`uq_student_profiles_univ_code`) | `409 Conflict` | `https://qhatu.pe/errors/duplicate-student-code` | `STUDENT_CODE_ALREADY_REGISTERED` | *"El código de estudiante ya se encuentra vinculado a otra cuenta."* |
| `PostgresException` `23505` (otros índices únicos) | `409 Conflict` | `https://qhatu.pe/errors/duplicate-resource` | `DUPLICATE_RESOURCE` | *"Ya existe un recurso idéntico registrado."* |
| `PostgresException` `57014` (`statement_timeout` / `query_canceled`) | `504 Gateway Timeout` | `https://qhatu.pe/errors/database-timeout` | `DATABASE_TIMEOUT` | *"La operación tardó más de lo esperado. Por favor, inténtalo nuevamente."* |
| `ValidationDomainException` | `422 Unprocessable Entity` | `https://qhatu.pe/errors/business-rule-violation` | Específico (ej. `INVALID_INSTITUTIONAL_DOMAIN`) | Mensaje seguro definido por la regla de negocio. |
| `DomainException` | `400 Bad Request` | `https://qhatu.pe/errors/domain-error` | Específico (ej. `MAX_IMAGES_EXCEEDED`, `INVALID_IMAGE_MAGIC_BYTES`) | Mensaje seguro definido por la regla de dominio. |
| `ConflictException` | `409 Conflict` | `https://qhatu.pe/errors/business-conflict` | Específico (ej. `INSUFFICIENT_STOCK`) | *"No hay stock suficiente para completar tu pedido."* |
| `ForbiddenException` | `403 Forbidden` | `https://qhatu.pe/errors/forbidden` | Específico (ej. `BUYER_SUSPENDED`, `ACCESS_DENIED`) | Mensaje seguro sin revelar existencia de recursos ajenos. |
| `NotFoundException` | `404 Not Found` | `https://qhatu.pe/errors/not-found` | `RESOURCE_NOT_FOUND` | *"El recurso solicitado no existe o no está disponible."* |
| `ExternalServiceException` (R2 / Resend) | `502 Bad Gateway` | `https://qhatu.pe/errors/external-service-error` | `EXTERNAL_SERVICE_UNAVAILABLE` | *"Un servicio externo no respondió a tiempo. Inténtalo en unos momentos."* |
| Excepción no controlada (`Exception`) | `500 Internal Server Error` | `https://qhatu.pe/errors/internal-error` | `INTERNAL_SERVER_ERROR` | *"Ocurrió un error inesperado. Referencia: {traceId}."* |

### 2.2 Estructura de Respuesta `ProblemDetails`

```json
{
  "type": "https://qhatu.pe/errors/schedule-conflict",
  "title": "Conflicto de horario",
  "status": 409,
  "detail": "El vendedor ya tiene una cita confirmada en ese rango horario.",
  "instance": "/api/appointments/0193a5b2-c1d4-7e8f-9a0b-1c2d3e4f5a6b/confirm",
  "errorCode": "APPOINTMENT_OVERLAP",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736",
  "correlationId": "0193a5b2c1d47e8f9a0b1c2d3e4f5a6b"
}
```

> **Regla Anti-Fuga:** En `Production` y `Staging`, `detail` jamás expone `exception.Message` de errores no controlados, sentencias SQL, nombres de tablas/constraints ni *stack traces*.

---

## 3. Arquitectura de Validaciones en 3 Capas (.NET 10 Minimal APIs)

### Capa 1 — Entrada HTTP (`AddValidation()` + `System.Text.Json` estricto)

En `Program.cs`:
```csharp
builder.Services.AddValidation();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.AllowDuplicateProperties = false;
    options.SerializerOptions.PropertyNameCaseInsensitive = false;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});
```
- Todos los DTOs de entrada son `sealed record` con propiedades `required ... { get; init; }` y Data Annotations (`[Required]`, `[StringLength]`, `[Range]`, `[EmailAddress]`, `[RegularExpression]`, e `IValidatableObject` para validaciones cruzadas como `EndsAt > StartsAt`).
- Cualquier incumplimiento retorna automáticamente `400 Bad Request` (`HttpValidationProblemDetails`).

### Capa 2 — Reglas de Negocio y Dominio (Servicios / Handlers)

1. **Dominio institucional (`Auth`):** Validación del sufijo de `InstitutionalEmail` contra `universities.allowed_domains` (`@utp.edu.pe`) en universidad activa.
2. **Suspensión de comprador (`Orders`):** `blocked_until is null || blocked_until <= DateTimeOffset.UtcNow`; de lo contrario `ForbiddenException("BUYER_SUSPENDED")`.
3. **Participantes distintos (`Orders`):** `buyerId != sellerId` (`ValidationDomainException("SELF_PURCHASE_NOT_ALLOWED")`).
4. **Horarios y zona horaria (`SellerAvailabilities`, `Orders`, `Appointments`):**
   - `endsAt > startsAt`.
   - Conversión de `DateTimeOffset` a zona horaria `America/Lima` (`TimeZoneInfo.FindSystemTimeZoneById("America/Lima")`) para verificar coincidencia con `seller_availabilities`.
   - `ReportNoShow` exige `DateTimeOffset.UtcNow > appointment.EndsAt`.
5. **Imágenes y Cloudflare R2 (`Products`):** Máximo **5** imágenes por producto, tamaño `<= 5_242_880` bytes (5 MB), verificación de prefijo `products/{universityId}/{productId}/`, `HeadObject` y validación de **magic bytes** (`bytes=0-15` JPEG/PNG/WebP) con `DeleteObject` inmediato si falla.
6. **Recálculo Server-Side (`Orders`):** `unit_price` y `total` se calculan exclusivamente desde la base de datos.

### Capa 3 — Integridad en PostgreSQL 17

- Restricciones `CHECK` (`ck_products_price`, `ck_products_stock`, `ck_orders_distinct_participants`, `ck_appointments_time_range`, `ck_appointments_failed_attempts`, `ck_product_images_order`).
- Exclusión temporal `EXCLUDE USING gist` (`ex_appointments_no_seller_overlap`, `ex_seller_availabilities_no_overlap` → SQLSTATE `23P01`).
- Actualización atómica de stock ordenada por `product_id`: `WHERE id = @id AND university_id = @university_id AND status = 'Active' AND stock >= @qty`.
- `FORCE ROW LEVEL SECURITY` en las 10 tablas tenant.

---

## 4. Matriz de Dependencias NuGet (`.NET 10 JIT Estándar`)

> **Restricciones de [GEMINI.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/GEMINI.md):** Prohibido `Swashbuckle.*`, prohibido `PublishAot` / Native AOT.

### 4.1 `backend/Qhatu.Api/Qhatu.Api.csproj`

| Categoría | Paquete NuGet | Versión | Justificación |
| :--- | :--- | :---: | :--- |
| **OpenAPI** | `Microsoft.AspNetCore.OpenApi` | `10.0.*` | Generación nativa OpenAPI v3.1 de .NET 10. |
| **OpenAPI UI (Dev)** | `Scalar.AspNetCore` | `2.*` | Explorador interactivo OpenAPI solo en `Development`. |
| **Persistencia** | `Npgsql.EntityFrameworkCore.PostgreSQL` | `10.0.*` | Proveedor EF Core para PostgreSQL 17 (`xmin`, `timestamptz`, `uuid`). |
| **Persistencia** | `EFCore.NamingConventions` | `10.0.*` | Convención automática `snake_case` alineada al DDL SQL. |
| **Persistencia (Opc.)** | `Dapper` | `2.1.*` | Consultas planas de catálogo/reportes sin tracking. |
| **Caché / Sesiones** | `StackExchange.Redis` | `2.8.*` | Cliente TLS (`rediss://`) para Upstash Redis. |
| **Autenticación** | `Microsoft.AspNetCore.Authentication.JwtBearer` | `10.0.*` | Validación JWT HS256 con rotación de llaves (`kid`). |
| **Criptografía** | `Konscious.Security.Cryptography.Argon2` | `1.3.*` | Argon2id (`19 MiB, t=2, p=1`) regulado con `SemaphoreSlim(4)`. |
| **Storage R2** | `AWSSDK.S3` | `3.7.*` | Presigned URLs, `HeadObject`, `GetObject` (range) y `DeleteObject` en R2. |
| **Logging** | `Serilog.AspNetCore` | `9.0.*` | Logging estructurado con `LogContext` y redacción PII. |
| **Logging JSON** | `Serilog.Formatting.Compact` | `3.0.*` | Formato JSON compacto de baja asignación hacia `stdout`. |
| **Observabilidad** | `OpenTelemetry.Extensions.Hosting` | `1.11.*` | Hosting OTel con muestreo y batching acotado en RAM. |
| **Observabilidad** | `OpenTelemetry.Instrumentation.AspNetCore` | `1.11.*` | Trazas y métricas HTTP (p95, 4xx/5xx). |
| **Observabilidad** | `OpenTelemetry.Instrumentation.Http` | `1.11.*` | Trazas salientes a Cloudflare R2 y Resend API. |
| **Observabilidad** | `Npgsql.OpenTelemetry` | `10.0.*` | Trazas y métricas del pool de PostgreSQL. |
| **Observabilidad** | `OpenTelemetry.Exporter.OpenTelemetryProtocol` | `1.11.*` | Exportación OTLP/HTTP condicional. |
| **Health Checks** | `AspNetCore.HealthChecks.NpgSql` | `9.0.*` | Probe `/readyz` contra Pooler PostgreSQL. |
| **Health Checks** | `AspNetCore.HealthChecks.Redis` | `9.0.*` | Probe `/readyz` contra Upstash Redis. |

### 4.2 `backend/Qhatu.Tests/Qhatu.Tests.csproj`

| Paquete NuGet | Versión | Justificación |
| :--- | :---: | :--- |
| `Microsoft.NET.Test.Sdk` | `17.*` | Runner de pruebas .NET. |
| `xunit` + `xunit.runner.visualstudio` | `2.9.*` / `3.*` | Framework de pruebas unitarias e integración. |
| `FluentAssertions` | `7.2.0` | Aserciones expresivas (fijado en v7.x bajo licencia Apache 2.0). |
| `Microsoft.AspNetCore.Mvc.Testing` | `10.0.*` | `WebApplicationFactory<Program>` para pruebas HTTP reales. |
| `Testcontainers.PostgreSql` | `4.*` | Contenedor efímero `postgres:17-alpine` para RLS, `xmin` y `23P01`. |
| `Testcontainers.Redis` | `4.*` | Contenedor efímero `redis:7-alpine` para pruebas de tokens y caché. |

### 4.3 Verificación SCA de Vulnerabilidades (Obligatoria en Local y CI)

```bash
dotnet list backend/Qhatu.Api/Qhatu.Api.csproj package --vulnerable --include-transitive
dotnet list backend/Qhatu.Tests/Qhatu.Tests.csproj package --vulnerable --include-transitive
```

---

## 5. Registro de Decisiones de Arquitectura (ADRs)

### ADR-OBS-01: Serilog Compact JSON (`stdout`) + OpenTelemetry Condicional (Traces/Metrics)
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** El contenedor Render tiene 512 MB de RAM total y un presupuesto máximo de 120 MB para `Qhatu.Api`. Render captura `stdout` nativamente para logs.
- **Decisión:** Usar `Serilog.AspNetCore` + `RenderedCompactJsonFormatter` hacia `stdout` para logs estructurados (con redacción PII vía `IDestructuringPolicy`) y reservar OpenTelemetry (`OtlpExportProtocol.HttpProtobuf`, muestreo 10 %, batch acotado `MaxQueueSize=512`) únicamente para Traces y Metrics cuando `OTEL_EXPORTER_OTLP_ENDPOINT` esté definido.
- **Alternativas descartadas:** `Serilog.Sinks.OpenTelemetry` + exportador gRPC permanente (mayor consumo de RAM y dependencias gRPC en imagen *chiseled*).
- **Consecuencias:** Consumo en reposo ~80–105 MB RSS; trazabilidad distribuida lista para activar por variable de entorno sin recompilar.

### ADR-OBS-02: Separación de Endpoints `/healthz` (Liveness) y `/readyz` (Readiness)
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** Los monitores externos hacen ping cada 12 minutos en staging y Render ejecuta probes de salud durante despliegues.
- **Decisión:** `/healthz` ejecuta únicamente un *self-check* en memoria; `/readyz` verifica PostgreSQL Pooler (`SELECT 1`) y Upstash Redis (`PING`) con timeout de 2,000 ms por dependencia.
- **Alternativas descartadas:** Un único `/healthz` consultando BD en cada ping cada 12 min (mantiene despierta innecesariamente la BD serverless de Neon/Supabase).
- **Consecuencias:** Despliegues seguros con `/readyz` y pings de disponibilidad gratuitos en `/healthz`.

### ADR-VAL-01: Validación HTTP Nativa `.NET 10 AddValidation()` + Reglas Explícitas de Dominio
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** .NET 10 introduce `builder.Services.AddValidation()` integrado con Minimal APIs y OpenAPI.
- **Decisión:** Usar `AddValidation()` + Data Annotations sobre DTOs `sealed record` para Capa 1 (HTTP) y servicios/excepciones de dominio tipadas para Capa 2 (negocio), respaldado por constraints PostgreSQL 17 en Capa 3.
- **Alternativas descartadas:** `FluentValidation` + filtros manuales por endpoint (dependencia extra innecesaria en el MVP).
- **Consecuencias:** Menos dependencias, validación consistente `HttpValidationProblemDetails` (`400`) y mejor integración nativa con `Microsoft.AspNetCore.OpenApi`.
