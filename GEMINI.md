<!-- # GEMINI.md — Reglas Permanentes y Contexto Maestro de Qhatu -->

> Este archivo define las reglas arquitectónicas, técnicas, de seguridad y de alcance **innegociables** para cualquier agente CLI o desarrollador que trabaje en el repositorio **Qhatu**. Todas las decisiones de diseño e implementación deben respetar estrictamente estas directivas.

---

## 1. Identidad del Proyecto y Estrategia Multi-Universidad

- **Nombre del Proyecto:** **Qhatu** (del quechua *"mercado"*).
- **Origen:** Modernización y rebranding integral del sistema legado `utp-market-2.0` (Java / Spring Boot + Thymeleaf + Vanilla JS).
- **Motivo del Rebranding:** Evitar conflictos de propiedad intelectual, uso de marcas registradas institucionales y bloqueos legales en pasarelas de pago o tiendas de aplicaciones.
- **Arquitectura Multi-Tenant por Universidad:**
  - El diseño de dominio e infraestructura está preparado desde el día 1 como una plataforma **Multi-Universidad** con alcance nacional (`University` como tenant lógico).
  - **Regla de Fase 1 (MVP):** El sistema opera **exclusivamente con la Universidad Tecnológica del Perú (UTP)** mediante validación de dominio institucional (`@utp.edu.pe`) y seed data única de UTP (`is_active = true`). Esto permite concentrar liquidez inicial y validar el modelo *Zero-Delivery* en un campus real antes de habilitar nuevas universidades en fases posteriores.
  - **Prohibición:** No exponer flujos de creación de universidades desde el frontend público en el MVP ni mezclar catálogos entre distintas universidades sin filtrar explícitamente por `university_id` (reforzado con RLS en PostgreSQL 17).

---

## 2. Stack Tecnológico Obligatorio

| Capa | Tecnología | Regla / Restricción Obligatoria |
| :--- | :--- | :--- |
| **Backend** | **.NET 10 (ASP.NET Core Minimal APIs)** | **Modo JIT estándar únicamente.** **PROHIBIDO usar Native AOT en el MVP** (evitar restricciones de reflexión en EF Core, serialización y SDKs externos). Imagen Docker *chiseled*: `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled`. |
| **Frontend Web** | **Next.js (App Router + TypeScript + Tailwind CSS)** | Desplegado en **Vercel**. Renderizado híbrido: SSR para catálogo público (SEO) y Client Components para carrito/checkout/gestión. |
| **Base de Datos** | **PostgreSQL (Neon o Supabase)** | Conectar **siempre** vía Connection Pooler (PgBouncer / Supavisor). ORM principal: **EF Core** (con **Dapper** opcional para consultas analíticas complejas). |
| **Caché y Sesiones** | **Upstash Redis** | Caché serverless de catálogo por sede/universidad, familias de Refresh Tokens y rate limiting distribuido. |
| **Storage Media** | **Cloudflare R2** | 10 GB gratuitos, cero *egress*. Subida directa desde navegador mediante **Presigned URLs**. |
| **Infraestructura** | **Render (Backend) + Vercel (Frontend)** | Todos los servicios cloud (Render, Neon/Supabase, Upstash) deben aprovisionarse estrictamente en la región **US-East (Virginia/Ohio)** para minimizar latencia hacia Lima, Perú. |

---

## 3. Patrón de Diseño API: Vertical Slice Architecture / REPR

El backend sigue estrictamente **Vertical Slice Architecture** con el patrón **REPR (Request–Endpoint–Response)**:

- **Regla de oro:** **1 archivo = 1 endpoint** bajo `backend/Qhatu.Api/Features/<Module>/Endpoints/` (`Auth`, `Account`, `Universities`, `Campuses`, `MeetingPoints`, `Categories`, `Products`, `Favorites`, `Cart`, `SellerAvailabilities`, `Orders`, `Appointments`).
- **Separación por módulo (`Endpoints/`, `Contracts/`, `Queries/`, `UseCases/`):**
  - `Endpoints/`: Solo transporte HTTP (`ClaimsPrincipal`, cookies, `TypedResults`). **Prohibido** inyectar `QhatuDbContext` o abrir transacciones en endpoints.
  - `Contracts/`: DTOs `sealed record` separados de las clases endpoint.
  - `Queries/`: Consultas de solo lectura (`I<Module>Queries` con `.AsNoTracking().Select(...)`).
  - `UseCases/`: **1 Caso de Uso por acción** (`<Accion>UseCase`), evitando servicios monolíticos (*God Services*).
- **Prohibido crear Controllers MVC** (`ControllerBase`, `[ApiController]`). No mezclar estilos.
- Cada endpoint implementa la interfaz común `IEndpoint`:
  ```csharp
  public interface IEndpoint
  {
      static abstract void Map(IEndpointRouteBuilder app);
  }
  ```
- Registro automático o centralizado mediante `EndpointExtensions` sin inflar `Program.cs`.

### Convenciones Obligatorias de .NET 10 Minimal APIs
1. **DTOs Inmutables (`sealed record`):**
   - Nunca exponer entidades de EF Core directamente en requests o responses.
   - Todos los DTOs deben ser `sealed record` (habilita devirtualización JIT CA1852 y garantiza inmutabilidad).
   - Nomenclatura estándar: `Create{Entidad}Request`, `Update{Entidad}Request`, `{Entidad}Response`, `{Entidad}ListResponse`.
   - Incluir comentarios XML `<summary>` en todos los DTOs públicos para enriquecer automáticamente OpenAPI.
2. **Validación Explícita:**
   - En .NET 10 Minimal APIs, la validación de Data Annotations **no es automática**. Es obligatorio registrar `builder.Services.AddValidation();` en `Program.cs`.
3. **Fechas y Zonas Horarias (`DateTimeOffset`):**
   - Usar siempre `DateTimeOffset` en C# y `timestamptz` en PostgreSQL. **Prohibido usar `DateTime`** en contratos API o entidades de dominio (previene desfasajes entre UTC-5 Lima y servidores US-East).
4. **Respuestas Tipadas y Errores RFC 9457:**
   - Usar `TypedResults` (`Results<Ok<T>, NotFound, Conflict<ProblemDetails>, ValidationProblem>`) en lugar de `Results.*` para preservar metadatos OpenAPI en compilación.
   - Manejar errores de negocio y excepciones con `ProblemDetails` (RFC 9457).
   - Serializar todos los `enum` como `string` mediante `JsonStringEnumConverter`.
5. **Cancelación:**
   - Todo handler de endpoint debe aceptar `CancellationToken ct` y propagarlo a EF Core, Dapper, Redis y `HttpClient`.

---

## 4. Reglas Defensivas Innegociables (Blindaje Técnico)

1. **Prohibido subir binarios al backend:**
   - Las imágenes (3–8 MB desde móviles) **jamás** deben pasar por Render. El backend genera una **Presigned URL de Cloudflare R2** validando `Content-Type` (`image/jpeg`, `image/png`, `image/webp`), tamaño máximo (5 MB) y límite de imágenes por producto (máx. 5). Next.js sube directo a R2.
2. **Concurrencia Optimista y Stock Atómico:**
   - `Product` y `Appointment` usan `xmin` de PostgreSQL (`IsRowVersion()` en EF Core).
   - El `Cart` **NO** descuenta ni bloquea stock. El descuento ocurre únicamente al confirmar el `Order` mediante actualización atómica (`WHERE id = @id AND university_id = @university_id AND stock >= @qty`) o transacción protegida por `xmin`.
   - Prohibido hacer `DELETE` físico de `Product` si tiene pedidos; usar borrado lógico (`status = Deleted`).
3. **Consultas de Lectura y Prevención de `N+1`:**
   - Toda consulta de lectura en catálogo o listados debe usar `.AsNoTracking()` y proyección directa `.Select(...)` hacia el DTO `Response`.
   - Prohibido usar `LIKE '%texto%'` sin índice; usar índice GIN (`pg_trgm` parcial), índice compuesto `(university_id, campus_id, category_id, status)` e índice parcial activo (`WHERE status = 'Active' AND stock > 0`).
4. **Pool de Conexiones PostgreSQL:**
   - Usar siempre el endpoint de Pooler (PgBouncer / Supavisor) y fijar `Maximum Pool Size=15;` en el connection string de Npgsql.
5. **Seguridad de Autenticación y Cookies `HttpOnly`:**
   - JWT de corta duración + Refresh Token en cookie `HttpOnly`, `Secure`, `SameSite=Lax` con rotación y detección de reuso en Upstash Redis.
   - **Regla Cross-Site:** Para evitar que navegadores bloqueen cookies entre `*.vercel.app` y `*.onrender.com`, en producción se debe usar dominio compartido (`qhatu.pe` + `api.qhatu.pe`) o un **Route Handler Proxy BFF** en Next.js (`/api/[...path]/route.ts`).
   - El registro con `@utp.edu.pe` requiere **verificación real mediante token enviado al correo institucional** (`verification_tokens`, `email_verified = true`) antes de poder publicar productos o reservar citas.
6. **Citas y Contraentrega:**
   - Los códigos OTP/QR de `Appointment` deben tener expiración (`otp_expires_at`) y límite de intentos fallidos (`failed_attempts` máx. 5).
   - El sistema aplica penalización automática (`UserPenalty`, `score_delta = -0.50`) y suspensión temporal de **7 días** (`blocked_until`) tras **2 inasistencias (`NoShow`)**.
   - **Checkout Single-Seller:** Cada `Order` agrupa ítems del carrito de un único `(seller_id, campus_id)` y se vincula 1:1 a un `Appointment`. En Fase 1 solo se aceptan `Yape`, `Plin` o `Cash` (`Card` diferido a Fase 2).

---

## 5. Modelo de Datos y Tipos PostgreSQL

- **Claves Primarias:** Usar `uuid` generados con **UUIDv7** (`Guid.CreateVersion7()` en .NET 10) para ordenamiento cronológico nativo sin fragmentación de índices B-tree.
- **Montos Monetarios:** Usar `numeric(10,2)` en PostgreSQL (`decimal` en C#). Prohibido `float` o `double`.
- **Recálculo Server-Side:** El `total` de `Order` se calcula siempre en el backend a partir de los precios vigentes en BD; jamás confiar en totales enviados por el cliente.

---

## 6. Frontera Estricta: MVP (Fase 1) vs. Fase 2

### Incluido en Fase 1 (MVP — 3 a 4 semanas)
- Registro/Login con validación de dominio `@utp.edu.pe` y verificación por correo institucional.
- JWT + Refresh Tokens en cookies `HttpOnly` (con rotación en Upstash Redis).
- Perfil básico comprador/vendedor (`StudentProfile` vinculado a `University` UTP y `Campus`).
- Catálogo paginado con filtros por sede/categoría/búsqueda, `Favorites` y detalle de producto.
- Subida directa de imágenes a Cloudflare R2 vía Presigned URLs (`ProductImage`).
- Carrito persistente (`Cart` / `CartItem`, sin bloqueo de stock).
- Creación de pedido (`Order` + `OrderStatusHistory`) con descuento atómico de stock y reserva de `Appointment` en `MeetingPoint` validando `SellerAvailability`.
- Pago contraentrega coordinado (Yape/Plin/Efectivo) validado presencialmente con código OTP/QR de cita.
- Documentación OpenAPI nativa + endpoint `/healthz`.

### Diferido a Fase 2 (NO implementar en MVP)
- Chatbot recomendador con Gemini AI (`GeminiService` evolucionado) y su rate limiting dedicado.
- Notificaciones en tiempo real con SignalR (WebSockets).
- Panel administrativo de analítica avanzada.
- Respuestas anidadas en `Review`.
- Pasarela de pagos con tarjeta (Culqi / Stripe).
- Activación de múltiples universidades adicionales en `University`.
