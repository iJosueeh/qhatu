# 02 — Arquitectura Moderna y Diagnóstico Legado

> Documento técnico de arquitectura (Diátaxis: *Explanation* + *ADRs*). Detalla los problemas estructurales de `utp-market-2.0`, justifica el stack moderno de **Qhatu** y establece el patrón REPR/Vertical Slice y las decisiones de arquitectura (ADRs).

---

## 1. Diagnóstico del Sistema Legado (`utp-market-2.0`)

El sistema original `utp-market-2.0` presentaba limitaciones estructurales que impedían escalar en rendimiento, mantenibilidad y costos cloud:

1. **Monolito Híbrido Fuertemente Acoplado:**
   - Backend en Java / Spring Boot mezclando renderizado server-side (**Thymeleaf**) con endpoints REST en los mismos controladores.
   - Más de **20 archivos Vanilla JS** acoplados directamente al DOM (`categoria.js`, `productos.js`, `detalle.js`, etc.), sin tipado estático, sin gestión de estado predecible y con alta duplicación de lógica.
2. **Seguridad Mixta Inconsistente:**
   - Coexistencia de sesiones server-side (`JSESSIONID` para vistas Thymeleaf) con filtros JWT stateless para rutas API, generando inconsistencias de autorización, CORS y manejo de expiración.
3. **Consumo Elevado de Memoria y Activos Pesados:**
   - La JVM tradicional consumía **~250–500 MB de RAM** en reposo, volviendo inviable o inestable el despliegue en contenedores gratuitos/económicos (512 MB RAM).
   - Activos estáticos sin optimizar empaquetados dentro del propio JAR (ej. `static/img/hero-img.png` de **~2 MB**), incrementando el tiempo de arranque, tamaño del artefacto y consumo de ancho de banda del servidor de aplicaciones.
4. **Nula Reutilización de la Capa de Presentación:**
   - Al estar la lógica de negocio entrelazada con plantillas HTML Thymeleaf, resultaba imposible exponer una API limpia para futuras aplicaciones móviles o flujos en tiempo real.

---

## 2. Stack Tecnológico Elegido y Justificación

| Capa | Tecnología Elegida | Justificación Técnica (Memoria, Concurrencia y Despliegue) |
| :--- | :--- | :--- |
| **Backend API** | **.NET 10 (ASP.NET Core Minimal APIs — Modo JIT Estándar)** | Huella de memoria baja (**~70–120 MB RAM** en reposo), altísima concurrencia sobre Kestrel, afinidad de tipado fuerte con Java para el equipo y compatibilidad total con EF Core y SDKs externos. Imagen Docker *chiseled* (`mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled`) sin shell ni utilidades innecesarias. **Se descarta Native AOT en el MVP** para evitar restricciones de reflexión y trimming. |
| **Patrón API** | **Vertical Slice Architecture / REPR (`IEndpoint`)** | **1 archivo = 1 endpoint** bajo `Features/<Modulo>/`. Elimina controladores monolíticos, reduce conflictos de merge y permite inyección quirúrgica de dependencias por método handler. |
| **Frontend Web** | **Next.js (App Router + TypeScript + Tailwind CSS)** | Desplegado en **Vercel**. Renderizado híbrido: SSR / Server Components para SEO y carga rápida en catálogo público; Client Components para interactividad fluida en carrito, subida directa a R2 y checkout de citas. |
| **Base de Datos** | **PostgreSQL (Neon o Supabase)** | Motor relacional ACID robusto, soporte nativo de `xmin` para concurrencia optimista, índices parciales y búsqueda textual GIN (`pg_trgm`/`tsvector`). Conexión obligatoria mediante Pooler (**PgBouncer / Supavisor**). |
| **Acceso a Datos** | **EF Core + Dapper (opcional)** | EF Core para modelo transaccional, migraciones y concurrencia optimista; Dapper opcional para consultas complejas o reportes analíticos sin overhead de tracking. |
| **Caché & Tokens** | **Upstash Redis** | Caché serverless de baja latencia para listados por sede/categoría, familias de Refresh Tokens y rate limiting. |
| **Storage Media** | **Cloudflare R2** | 10 GB gratuitos y **cero costo de egress**. Los clientes suben imágenes directamente vía **Presigned URLs** sin tocar la RAM del backend. |

---

## 3. Patrón de Diseño API: REPR y Contrato `IEndpoint`

Cada caso de uso se encapsula en un único archivo (Request, Validator/DataAnnotations, Handler y Response) dentro de `src/Qhatu.Api/Features/<Modulo>/`.

### Contrato Base (`Common/IEndpoint.cs`)
```csharp
namespace Qhatu.Api.Common;

public interface IEndpoint
{
    static abstract void Map(IEndpointRouteBuilder app);
}
```

### Ejemplo de Slice REPR y Estándares .NET 10
Todo endpoint debe cumplir obligatoriamente con:
- **DTOs como `sealed record`** (nunca entidades EF Core expuestas, nunca clases mutables).
- **Comentarios XML `<summary>`** en DTOs para enriquecer la especificación OpenAPI nativa.
- **`DateTimeOffset`** en contratos API y `timestamptz` en PostgreSQL.
- **`TypedResults`** (`Results<Ok<T>, NotFound, Conflict<ProblemDetails>, ValidationProblem>`) para inferencia OpenAPI en tiempo de compilación.
- **`CancellationToken ct`** propagado a toda operación I/O.
- **`builder.Services.AddValidation()`** en `Program.cs` para habilitar validación automática de Data Annotations en Minimal APIs de .NET 10.
- **`JsonStringEnumConverter`** para serializar enums como strings.
- **Separación estricta HTTP ↔ Servicio/Queries:** Ningún endpoint `IEndpoint` debe inyectar `QhatuDbContext` ni abrir transacciones directamente. El endpoint solo procesa HTTP (`ClaimsPrincipal`, cookies, `TypedResults`) y delega en una interfaz `I*Service` (comandos ACID) o `I*Queries` (lecturas `.AsNoTracking().Select()`).

```csharp
// Ejemplo estructural: Features/Products/GetProductById.cs
public sealed class GetProductById : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/products/{id:guid}", HandleAsync)
           .WithTags("Products")
           .WithSummary("Obtiene el detalle público de un producto activo");

    /// <summary>Detalle de producto retornado por la API.</summary>
    public sealed record ProductDetailResponse(
        Guid Id,
        string Title,
        decimal Price,
        int Stock,
        string CampusName,
        DateTimeOffset CreatedAt);

    private static async Task<Results<Ok<ProductDetailResponse>, NotFound>> HandleAsync(
        Guid id,
        IProductQueries queries,
        CancellationToken ct)
    {
        var product = await queries.GetActiveByIdAsync(id, ct);
        return product is not null
            ? TypedResults.Ok(product)
            : TypedResults.NotFound();
    }
}
```

### 3.1 Patrones de Diseño, Módulos Profundos y Fronteras de Transacción

Para evitar tanto la mezcla de responsabilidades en endpoints como la sobre-ingeniería de `IRepository<T>` genéricos (`ADR-008`), **Qhatu** adopta los siguientes patrones:

```mermaid
flowchart LR
    EP["REPR Endpoint (IEndpoint)<br/>Solo HTTP: Claims, Cookies, TypedResults"] -->|"Command / Query"| APP["Application Service / Queries<br/>Deep Module: Orquestación y Mapeo DTO"]
    APP -->|"Tx RLS"| RUN["ITenantTransactionRunner<br/>Scope + BeginTx + Commit"]
    RUN -->|"Interceptor"| DB["QhatuDbContext + TenantInterceptor<br/>set_config + statement_timeout=5s"]
    APP -->|"Invariantes"| DOM["Domain Entities & Value Objects<br/>State Pattern + readonly record struct"]
    APP -->|"Post-Commit"| EVT["PostCommitDispatcher<br/>Redis / Email / IRealtimeNotifier"]
```

| Patrón | Ubicación | Regla / Propósito |
| :--- | :--- | :--- |
| **REPR + Thin Endpoint** | `Features/<Módulo>/<Endpoint>.cs` | Transporte HTTP puro; prohibido inyectar `QhatuDbContext`. |
| **CQRS-Lite (`Queries` vs `UseCases`)** | `Features/<Módulo>/UseCases/` | `I<Módulo>Queries` (lecturas `.AsNoTracking().Select()`) y **1 Handler de Caso de Uso por comando** (`RegisterUseCase`, `CreateOrderUseCase`, etc.), evitando servicios monolíticos (*God Services*). |
| **Ambient Scope + Tx Runner** | `Infrastructure/Data/ITenantTransactionRunner.cs` | Centraliza `ITenantContext.BeginScope` + `BeginTransactionAsync` + `CommitAsync` para RLS. |
| **Ports & Adapters (Hexagonal en bordes)** | `Infrastructure/` (`Security`, `Caching`, `Storage`, `Email`, `Realtime`) | Interfaces solo donde hay ≥ 2 adaptadores o I/O externo (`ADR-008`). |
| **Rich Domain + State Pattern** | `Domain/ValueObjects/` y `Domain/Entities/` | Value Objects (`readonly record struct`) y métodos de transición protegida en `Order` y `Appointment`. |
| **In-Process + Post-Commit Events** | `Common/DomainEvents/` (`ADR-EVT-01`) | Efectos ACID dentro de Tx (`IDomainEvent`) y efectos externos aislados post-commit (`IPostCommitEvent`). |
| **Global Exception → RFC 9457** | `Middleware/GlobalExceptionHandler.cs` | Los servicios lanzan excepciones tipadas (`ConflictException`, etc.); cero `try/catch` en endpoints. |

**Reglas operativas obligatorias en servicios y queries:**
1. **Cero I/O externo dentro de transacciones PG17:** Llamadas a `IEmailSender` (Resend), `IObjectStorage` (R2) o `IRefreshTokenStore` (Redis) se ejecutan **siempre fuera** de la transacción SQL para no retener conexiones del pool (`Maximum Pool Size=15`).
2. **Sin operaciones solapadas en `QhatuDbContext`:** Prohibido `Task.WhenAll` compartiendo la misma instancia de `QhatuDbContext`; ejecutar siempre `await` secuencial.

---

## 4. Estructura de Carpetas del Proyecto

```text
qhatu/
├── GEMINI.md
├── README.md
├── docs/
│   ├── 01-VISION-NEGOCIO.md
│   ├── 02-ARQUITECTURA.md
│   ├── 03-CUELLOS-BOTELLA-Y-BLINDAJE.md
│   ├── 04-DOMINIO-Y-MODELO-DATOS.md
│   ├── 12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md  # Estrategia SignalR (Fase 2), eventos in-process y sync frontend
│   └── sql/
│       └── 001_schema_qhatu.sql            # DDL PostgreSQL 17 (RLS, índices, constraints)
├── backend/
│   ├── Qhatu.sln
│   ├── Directory.Build.props               # net10.0, Nullable, TreatWarningsAsErrors, GenerateDocumentationFile
│   ├── Qhatu.Api/
│   │   ├── Program.cs                      # <= 45 líneas: composición declarativa vía Extensions/
│   │   ├── Extensions/                     # Database, Infrastructure, ApplicationServices, Auth, JsonAndValidation, RateLimiting, Observability, HealthChecks, OpenApi
│   │   ├── Options/                        # JwtOptions, CryptoOptions, R2Options, ResendOptions, RedisOptions (ValidateOnStart)
│   │   ├── Common/
│   │   │   ├── DomainEvents/               # IDomainEvent, IPostCommitEvent y PostCommitDispatcher
│   │   │   ├── Security/                   # OpaqueTokenGenerator (CSPRNG + SHA-256)
│   │   │   ├── IEndpoint.cs                # Interfaz static abstract void Map(IEndpointRouteBuilder)
│   │   │   ├── EndpointExtensions.cs       # Registro de módulos REPR
│   │   │   ├── PagedResponse.cs            # sealed record PagedResponse<T>
│   │   │   └── ClaimsPrincipalExtensions.cs # TryGetStudentContext, GetUserId, GetUniversityId
│   │   ├── Middleware/
│   │   │   ├── CorrelationIdMiddleware.cs  # Propagación X-Correlation-Id / W3C TraceId
│   │   │   └── GlobalExceptionHandler.cs   # IExceptionHandler -> RFC 9457 (ver doc 11)
│   │   ├── Domain/
│   │   │   ├── Enums/                      # ProductStatus, OrderStatus, AppointmentStatus, PaymentMethod, CategoryType, UserRole
│   │   │   ├── ValueObjects/               # Money, InstitutionalEmail, StudentCode, TimeSlot, R2ObjectKey (readonly record struct)
│   │   │   ├── Exceptions/                 # DomainException, ValidationDomainException, ConflictException, ForbiddenException, NotFoundException
│   │   │   └── Entities/                   # Agrupadas en Identity/, Tenancy/, Catalog/, Ordering/, Engagement/
│   │   ├── Features/                       # Vertical Slices REPR: cada módulo usa Endpoints/ + Contracts/ + Queries/ + UseCases/
│   │   │   ├── Auth/                       # Register, VerifyEmail, Login, Refresh, Logout, ForgotPassword, ResetPassword, Me
│   │   │   ├── Account/                    # ExportAccountData, UpdateProfile, DeleteAccount (ARCO)
│   │   │   ├── Universities/               # ListUniversities + MasterResponses + IMasterQueries
│   │   │   ├── Campuses/                   # ListCampusesByUniversity
│   │   │   ├── MeetingPoints/              # ListMeetingPointsByCampus
│   │   │   ├── Categories/                 # ListCategories
│   │   │   ├── Products/                   # ListProducts, GetProductById, CreateProduct, UpdateProduct, DeleteProduct, GetPresignedUploadUrl, ConfirmProductImage
│   │   │   ├── Favorites/                  # ListFavorites, AddFavorite, RemoveFavorite
│   │   │   ├── Cart/                       # GetCart, UpsertCartItem, RemoveCartItem
│   │   │   ├── SellerAvailabilities/       # GetSellerAvailabilities, UpsertSellerAvailability
│   │   │   ├── Orders/                     # CreateOrder (single-seller/campus), ListMyOrders, GetOrderById
│   │   │   └── Appointments/               # ConfirmAppointment, CompleteAppointmentOtp, ReportNoShow
│   │   └── Infrastructure/
│   │       ├── Data/                       # QhatuDbContext, TenantDbTransactionInterceptor, ITenantTransactionRunner, ValueConverters/, Configurations/
│   │       ├── Caching/                    # IRefreshTokenStore, RedisRefreshTokenStore, CatalogCacheService
│   │       ├── Storage/                    # IObjectStorage, R2ObjectStorage
│   │       ├── Email/                      # IEmailSender, ResendEmailSender, ConsoleEmailSender
│   │       ├── Security/                   # IPasswordHasher, Argon2PasswordHasher, JwtProvider, OtpCryptoService, SecurityAuditWriter
│   │       ├── Realtime/                   # Seam IRealtimeNotifier (NullRealtimeNotifier en Fase 1; SignalR en Fase 2)
│   │       └── Observability/              # SensitiveDataDestructuringPolicy
│   └── Qhatu.Tests/                        # xUnit + FluentAssertions 7.2.0 + Testcontainers (Unit/, Integration/, Security/, Fixtures/)
└── frontend/
    └── qhatu-web/                          # Next.js App Router + TypeScript + Tailwind CSS
        ├── src/app/
        │   ├── api/[...path]/route.ts      # BFF Proxy same-origin para cookies HttpOnly (R2 va directo)
        │   └── ...                         # Rutas SSR/Client (catálogo, producto, carrito, citas, auth)
        ├── src/components/                 # UI modular y Skeletons para cold-start resilience
        └── src/lib/                        # Cliente fetch, tipos DTO, helpers de timezone America/Lima, sync/ (BroadcastChannel + store)
```

---

## 5. Infraestructura Cloud y Topología de Red (US-East)

Para minimizar la latencia de red hacia **Lima, Perú**, todos los servicios de cómputo y datos deben aprovisionarse estrictamente en la región **US-East (Virginia / Ohio)**.

```mermaid
flowchart LR
    User["Estudiante (Lima, PE)"] -->|HTTPS| Vercel["Vercel: Next.js App Router (qhatu.pe)"]
    User -->|Upload directo Presigned URL| R2["Cloudflare R2 (Media Storage)"]
    Vercel -->|Same-Site Proxy / api.qhatu.pe| Render["Render: .NET 10 Minimal APIs (US-East)"]
    Render -->|Pooler PgBouncer/Supavisor MaxPool=15| PG["PostgreSQL: Neon / Supabase (US-East)"]
    Render -->|TLS / REST| Redis["Upstash Redis (US-East)"]
    Render -->|Genera Presigned URL| R2
```

### Regla Crítica de Cookies `HttpOnly` (*Same-Site*)
Si `qhatu-web` (`*.vercel.app`) invocara directamente a `qhatu-api` (`*.onrender.com`), las cookies `HttpOnly` serían tratadas como *third-party / cross-site*, siendo bloqueadas por Safari/Brave o rechazadas bajo `SameSite=Lax`.
- **Solución obligatoria:** Usar subdominios bajo un mismo dominio raíz en producción (`qhatu.pe` + `api.qhatu.pe` con `SameSite=Lax; Secure; HttpOnly`) o enrutar las llamadas autenticadas del navegador mediante el **Route Handler Proxy BFF** en Next.js (`src/app/api/[...path]/route.ts`). Las subidas de imágenes a Cloudflare R2 **siempre** van directo del navegador a R2 vía Presigned URL para no chocar con el límite de 4.5 MB de Vercel.
- **Topología WebSockets (Fase 2):** El proxy BFF de Vercel no soporta WebSockets persistentes; en Fase 2 el cliente SignalR se conecta directo a `wss://api.qhatu.pe/hubs/qhatu` autenticándose mediante un ticket efímero de un solo uso emitido vía BFF (`POST /api/realtime/negotiate-token` en Upstash Redis). Ver detalle y ADRs (`ADR-RT-01`, `ADR-RT-02`, `ADR-EVT-01`, `ADR-FE-01`) en [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md).

---

## 6. Registro de Decisiones de Arquitectura (ADRs)

| ID | Decisión | Alternativa Descartada | Justificación / Consecuencia |
| :--- | :--- | :--- | :--- |
| **ADR-001** | **.NET 10 Minimal APIs en modo JIT estándar** | .NET Native AOT / Spring Boot JVM | JIT estándar consume ~70–120 MB RAM (vs ~250–500 MB JVM) y mantiene 100% compatibilidad con EF Core, OpenAPI y SDKs sin restricciones de reflexión de Native AOT. |
| **ADR-002** | **Patrón REPR (`1 archivo = 1 endpoint` con `IEndpoint`)** | MVC Controllers tradicionales | Evita controladores gigantes, aísla dependencias por caso de uso y facilita desarrollo paralelo con menor conflicto de archivos. |
| **ADR-003** | **Subida directa a Cloudflare R2 vía Presigned URLs** | Multipart upload pasando por el backend | Evita saturar la RAM (512 MB en Render) y ancho de banda con fotos móviles de 3–8 MB; aprovecha 0 egress de R2. |
| **ADR-004** | **Pago contraentrega (Yape/Plin/Efectivo) + OTP/QR en MVP** | Pasarela de tarjetas (Culqi/Stripe) en MVP | Comisiones fijas + 3.5% destruyen márgenes en micro-transacciones de S/ 5 – S/ 25; la entrega es presencial en campus. |
| **ADR-005** | **Arquitectura Multi-Universidad con MVP exclusivo UTP** | Hardcodear UTP sin entidad `University` | Permite escalar a otras universidades sin reescribir el esquema relacional, concentrando liquidez inicial en `@utp.edu.pe`. |
| **ADR-006** | **RLS por `DbTransactionInterceptor` + transacción explícita** | `DbConnectionInterceptor` en autocommit | Bajo PgBouncer *Transaction Mode*, `set_config(..., true)` y `SET LOCAL statement_timeout = '5s'` solo persisten dentro de una transacción activa. |
| **ADR-007** | **Route Handler BFF Proxy + Checkout Single-Seller/Campus** | CORS cross-site / orden multi-vendedor | Garantiza cookies `HttpOnly` *same-origin* en Vercel (`*.vercel.app` y `qhatu.pe`) y respeta la relación 1:1 `orders` ↔ `appointments` (`seller_id`, `campus_id`). |
| **ADR-008** | **DDD Táctico Ligero (`readonly record struct` para 5 Value Objects y *seams* solo con ≥ 2 adaptadores)** | Clean Architecture de 4 proyectos + *Strongly-Typed IDs* + `IRepository<T>` | Mantiene Vertical Slice/REPR sin boilerplate; protege invariantes (`Money`, `InstitutionalEmail`, `StudentCode`, `TimeSlot`, `R2ObjectKey`) con `HasConversion`/`ComplexProperty` 100 % sargables en PG17, y reserva interfaces solo para adaptadores reales (`IEmailSender`, `IObjectStorage`, `IRefreshTokenStore`, `IPasswordHasher`). |
