# 12 — Estrategia de Tiempo Real (SignalR) y Flujo Reactivo de Datos

> Documento técnico de arquitectura y especificación transversal (Diátaxis: *Explanation* + *Reference* + *ADRs*). Define la convivencia estricta entre la **Fase 1 (MVP)** y la **Fase 2 (Tiempo Real con SignalR)** bajo el presupuesto de **≤ 120 MB RAM** en Render, la propagación reactiva desacoplada entre módulos de `Qhatu.Api` y la sincronización híbrida entre vistas y pestañas en `qhatu-web`.

---

## 1. Estrategia de Tiempo Real y WebSockets (SignalR)

De acuerdo con [GEMINI.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/GEMINI.md#L98-L117), las notificaciones en tiempo real mediante **SignalR (WebSockets)** están **estrictamente diferidas a la Fase 2** y **NO** deben implementarse en el MVP (Fase 1). Sin embargo, los contratos, *seams* y hooks de infraestructura deben diseñarse desde el inicio para que la transición sea aditiva y sin reescrituras.

### 1.1 Matriz de Valor: Dónde SÍ vs. Dónde NO aporta valor SignalR

| Flujo / Pantalla | ¿SignalR en Fase 2? | Justificación Técnica y de Negocio | Mecanismo en Fase 1 (MVP) |
| :--- | :---: | :--- | :--- |
| **Encuentro presencial en campus (`/orders/[id]`, `/appointments`)**: `PendingAppointment` → `Confirmed` → `Delivered` / `NoShow` | **SÍ (Alto valor)** | Comprador y vendedor coordinan mano a mano en un `MeetingPoint` con conectividad móvil variable; ver la confirmación o validación OTP al instante evita esperas entre clases. | Polling ligero condicional (`15–20 s`) **solo** cuando `status` es `PendingAppointment` o `Confirmed` y `document.visibilityState === 'visible'`, ejecutando `startTransition(() => router.refresh())`. |
| **Notificaciones in-app (`notifications` badge)** | **SÍ (Alto valor)** | Alerta inmediata al vendedor cuando recibe un `Order` nuevo (`PendingAppointment`) y al comprador cuando su cita es confirmada. | Consulta puntual al navegar o al refrescar sesión (`GET /api/auth/me`). |
| **Stock crítico en `/cart` o `/products/[id]`** | **SÍ (Selectivo)** | Si un producto en el carrito o visto en detalle pasa a `OutOfStock` o `Paused` por otro comprador, notificar antes de que el usuario intente hacer checkout y reciba `409 Conflict`. | Revalidación al enfocar ventana (`visibilitychange` / `focus`) + validación fresca en `GET /api/cart` y `409 Conflict` en `POST /api/orders`. |
| **Catálogo público (`/`, búsqueda, filtros)** | **NO** | Alto volumen de usuarios anónimos (`Guest`) abriría miles de conexiones WebSocket innecesarias para datos cacheados 60 s en Upstash Redis. | SSR + caché Upstash Redis (TTL 60 s) + invalidación por `CatalogCacheService` y `revalidateTag('catalog')`. |
| **Auth, Perfil, `SellerAvailabilities`, Subida R2** | **NO** | Flujos transaccionales petición-respuesta iniciados por el propio usuario. | HTTP REST estándar (`TypedResults`) + `PUT` directo a Cloudflare R2. |

### 1.2 Resolución de Topología BFF (Vercel) + SignalR (Render)

Los Route Handlers de Vercel (`/api/[...path]/route.ts`) se ejecutan sobre funciones serverless efímeras y **no soportan conexiones WebSocket persistentes**. Por ello, en Fase 2 el cliente SignalR (`@microsoft/signalr`) debe establecer el WebSocket directamente contra `Qhatu.Api` en Render (`wss://api.qhatu.pe/hubs/qhatu`), resolviendo la autenticación de forma segura mediante un **ticket efímero de un solo uso**:

```mermaid
sequenceDiagram
    actor Client as "qhatu-web (Next.js Client)"
    participant BFF as "Next.js BFF (/api/[...path])"
    participant API as "Qhatu.Api (api.qhatu.pe / Render)"
    participant Redis as "Upstash Redis (Backplane + Tickets)"

    Note over Client,BFF: Paso 1: Obtener ticket efímero via BFF (cookies HttpOnly seguras)
    Client->>BFF: POST /api/realtime/negotiate-token
    BFF->>API: Proxy con cookie qhatu_refresh / JWT
    API->>Redis: SET rt:ticket:{opaque} = {userId, universityId} EX 45
    API-->>BFF: 200 OK { ticket, hubUrl, expiresAt }
    BFF-->>Client: 200 OK { ticket, hubUrl, expiresAt }

    Note over Client,API: Paso 2: Conexión WebSocket directa a Render (sin pasar por Vercel)
    Client->>API: WSS /hubs/qhatu/negotiate + Connect (accessTokenFactory -> ticket)
    API->>Redis: GETDEL rt:ticket:{opaque} (atómico, un solo uso)
    API-->>Client: 101 Switching Protocols (suscrito a group user:{universityId}:{userId})
```

#### Reglas de Seguridad del Handshake WebSocket (Fase 2)
1. **Prohibido enviar el JWT de sesión en *query string*:** Los WebSockets en navegador no permiten cabeceras `Authorization` personalizadas durante el handshake inicial. Un ticket opaco de un solo uso (`GETDEL` en Redis, TTL 45 s) evita fugas de JWT en logs de proxies/CDN y funciona tanto en staging (`*.vercel.app` → `*.onrender.com`) como en producción (`qhatu.pe` → `api.qhatu.pe`).
2. **CORS estricto en el Hub:** Configurar política explícita de orígenes permitidos (`https://qhatu.pe`, `https://*.vercel.app` en staging) con `.AllowCredentials()`.
3. **Aislamiento Multi-Tenant en Grupos:** Al autenticar el ticket en `OnConnectedAsync`, el Hub suscribe la conexión únicamente a `user:{universityId}:{userId}` y, bajo demanda explícita en `/products/[id]` o `/cart`, a `product:{universityId}:{productId}`.

### 1.3 Presupuesto de Memoria (`≤ 120 MB RAM`) y Backplane Redis

Para mantener el consumo de `Qhatu.Api` en `aspnet:10.0-noble-chiseled` dentro del límite de **≤ 120 MB RSS** durante picos universitarios (12:00 PM – 2:00 PM):

- **Backplane compartido (Fase 2):** Instalar `Microsoft.AspNetCore.SignalR.StackExchangeRedis` reutilizando el `IConnectionMultiplexer` existente de `StackExchange.Redis` (sin abrir conexiones TCP/TLS duplicadas hacia Upstash Redis).
- **Límites en Kestrel / `AddSignalR`:**
  - `MaximumReceiveMessageSize = 16 * 1024` (16 KB; solo señalización ligera, nunca payloads pesados).
  - `KeepAliveInterval = TimeSpan.FromSeconds(25)` y `ClientTimeoutInterval = TimeSpan.FromSeconds(60)`.
  - `EnableDetailedErrors = false` en `Staging` y `Production`.
- **Conexión bajo demanda en cliente:** `@microsoft/signalr` (~40 KB gzipped) se carga dinámicamente (`await import('@microsoft/signalr')`) **únicamente** en Fase 2, cuando el usuario está autenticado y navega en rutas privadas activas (`/orders/*`, `/appointments`, `/cart`), desconectándose al cerrar sesión.
- **Huella estimada:** Con `~10–25 KB` por conexión WebSocket activa en .NET 10, **200 conexiones concurrentes** añaden **~2–5 MB RSS**, manteniendo el proceso dentro del rango base `80–105 MB` → `≤ 120 MB`.

---

## 2. Flujo de Datos y Propagación Reactiva en Backend (`Qhatu.Api`)

### 2.1 Matriz de Impacto Cruzado entre Módulos

| Operación Origen (`Features/`) | Módulos / Tablas Impactadas (Misma Tx ACID) | Efectos Post-Commit (Fuera de Tx) |
| :--- | :--- | :--- |
| **`Orders/CreateOrder`** | 1. `Products`: descuento atómico (`WHERE stock >= @qty`), `Active` → `OutOfStock` si `stock == 0`.<br>2. `Orders` + `OrderItems`: crea orden `PendingAppointment`.<br>3. `OrderStatusHistory`: inserta transición inicial.<br>4. `Appointments`: crea cita 1:1 `Pending` con OTP cifrado.<br>5. `Cart`: elimina `cart_items` comprados. | 1. **Redis:** Invalida caché de catálogo `(univ, campus, category)` y `all` si algún producto pasó a `OutOfStock`.<br>2. **Email (opcional/Fase 2):** Aviso al vendedor.<br>3. **SignalR (Fase 2):** `OrderCreated` a `user:{univ}:{sellerId}` + `ProductAvailabilityChanged` si `OutOfStock`. |
| **`Appointments/ConfirmAppointment`** | 1. `Appointments`: `Pending` → `Confirmed` (`xmin`, `23P01`).<br>2. `Orders`: `PendingAppointment` → `Confirmed`.<br>3. `OrderStatusHistory`: registra confirmación. | 1. **SignalR (Fase 2):** `AppointmentStatusChanged` a `user:{univ}:{buyerId}`. |
| **`Appointments/CompleteAppointmentOtp`** | 1. `Appointments`: `Confirmed` → `Completed` (valida `otp_hash`, `failed_attempts < 5`).<br>2. `Orders`: `Confirmed` → `Delivered`.<br>3. `OrderStatusHistory`: registra entrega. | 1. **SignalR (Fase 2):** `AppointmentStatusChanged` a `buyerId` y `sellerId`. |
| **`Appointments/ReportNoShow`** | 1. `Appointments`: → `NoShow` (exige `UtcNow > ends_at`).<br>2. `Orders`: → `Cancelled` + `OrderStatusHistory`.<br>3. `Products`: restauración atómica `stock += qty` (`OutOfStock` → `Active`).<br>4. `UserPenalties`: inserta `score_delta = -0.50`.<br>5. `StudentProfiles`: `missed_appointments++`, `reputation_score -= 0.50`, `blocked_until = now + 7d` si `>= 2`. | 1. **Redis:** Invalida caché de catálogo si algún producto se reactivó (`OutOfStock` → `Active`).<br>2. **SignalR (Fase 2):** `AppointmentStatusChanged` a `buyerId` + `ProductAvailabilityChanged`. |
| **`Products/UpdateProduct`** \| **`DeleteProduct`** | 1. `Products`: actualiza precio/stock/status o marca `Deleted`.<br>2. `Cart`: **sin escritura** (consistencia pasiva al consultar `GET /api/cart` vía `IsAvailable`, `CurrentStock`, `CurrentPrice`). | 1. **Redis:** Invalida caché de catálogo `(univ, campus, category)` + `all`.<br>2. **SignalR (Fase 2):** `ProductAvailabilityChanged` a grupo `product:{univ}:{productId}`. |
| **`Favorites/Add`** \| **`Remove`** | 1. `Favorites`: `INSERT`/`DELETE` idempotente. | Ninguno en backend (sincronización reactiva en `qhatu-web`). |

### 2.2 Mecanismo de Propagación Desacoplada sin Romper ACID

Para preservar la simplicidad de **Vertical Slice / REPR** y **DDD Táctico Ligero** (`ADR-008`, sin MediatR ni tablas Outbox pesadas en el MVP), la propagación se divide estrictamente en dos fases alrededor del `CommitAsync()` de PostgreSQL:

```mermaid
flowchart LR
    EP["REPR Endpoint Handler"] -->|"1. BeginTransaction (RLS + timeout 5s)"| TX["Transacción PG17"]
    TX -->|"2. Mutación primaria + IDomainEvent (in-process)"| H1["IDomainEventHandler (Misma Tx / DbContext)"]
    H1 -->|"3. CommitAsync()"| COMMIT{"¿Commit OK?"}
    COMMIT -->|"No (409 / 500)"| RB["Rollback automático (0 side-effects)"]
    COMMIT -->|"Sí"| POST["PostCommitDispatcher (IPostCommitEvent)"]
    POST -->|"Invalidación"| REDIS["CatalogCacheService (Upstash Redis)"]
    POST -->|"Notificación"| EMAIL["IEmailSender (Resend)"]
    POST -->|"Seam Fase 1 -> Fase 2"| RT["IRealtimeNotifier (Null -> SignalR)"]
```

#### Contratos Base (`Common/DomainEvents/` y `Infrastructure/Realtime/`)

```csharp
namespace Qhatu.Api.Common.DomainEvents;

/// <summary>Evento de dominio in-process ejecutado dentro de la misma transacción ACID.</summary>
public interface IDomainEvent;

/// <summary>Evento post-commit ejecutado únicamente tras confirmar la transacción en PostgreSQL.</summary>
public interface IPostCommitEvent;

/// <summary>Manejador síncrono que comparte el QhatuDbContext y la transacción RLS activa.</summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    /// <summary>Procesa el evento antes de confirmar la transacción.</summary>
    Task HandleAsync(TEvent domainEvent, CancellationToken ct);
}

/// <summary>Manejador post-commit con aislamiento de fallos para side-effects externos.</summary>
public interface IPostCommitEventHandler<in TEvent> where TEvent : IPostCommitEvent
{
    /// <summary>Procesa el evento una vez que los datos están confirmados en PostgreSQL.</summary>
    Task HandleAsync(TEvent postCommitEvent, CancellationToken ct);
}
```

```csharp
namespace Qhatu.Api.Infrastructure.Realtime;

/// <summary>
/// Seam de notificaciones en tiempo real.
/// Fase 1: NullRealtimeNotifier (no-op sin consumo de RAM).
/// Fase 2: SignalRRealtimeNotifier (Hub + Upstash Redis Backplane).
/// </summary>
public interface IRealtimeNotifier
{
    /// <summary>Notifica al vendedor la creación de un nuevo pedido contraentrega.</summary>
    Task NotifyOrderCreatedAsync(
        Guid universityId,
        Guid sellerId,
        Guid orderId,
        DateTimeOffset occurredAt,
        CancellationToken ct);

    /// <summary>Notifica a comprador y vendedor el cambio de estado de una cita.</summary>
    Task NotifyAppointmentStatusChangedAsync(
        Guid universityId,
        Guid buyerId,
        Guid sellerId,
        Guid appointmentId,
        string newStatus,
        DateTimeOffset occurredAt,
        CancellationToken ct);

    /// <summary>Notifica cambios de stock o disponibilidad de un producto.</summary>
    Task NotifyProductAvailabilityChangedAsync(
        Guid universityId,
        Guid productId,
        string newStatus,
        int stock,
        CancellationToken ct);
}
```

> **Regla de Resiliencia Post-Commit:** `PostCommitDispatcher` envuelve cada `IPostCommitEventHandler` en un bloque `try/catch` con logging estructurado (Serilog + `CorrelationId`). Un fallo transitorio de Redis o SignalR **nunca** debe devolver `500` ni revertir una orden o cita ya confirmada en PostgreSQL.

---

## 3. Flujo Reactivo en Frontend (`qhatu-web`)

Para garantizar que una mutación en cualquier pantalla (agregar/quitar favorito, actualizar carrito, confirmar cita, editar producto) sincronice automáticamente las demás vistas y pestañas sin inflar el bundle móvil (ver matriz de renderizado, políticas de caché y presupuesto de librerías en [14-FRONTEND-DATA-FLOW-Y-CACHE.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/14-FRONTEND-DATA-FLOW-Y-CACHE.md)):

### 3.1 Estrategia Híbrida en 4 Capas

1. **Server Components & Route Cache (`Next.js App Router`):**
   - Al completar una mutación exitosa desde un Client Component, invocar `startTransition(() => router.refresh())` para refrescar el árbol Server Component activo sin bloquear interacciones táctiles.
   - Cuando la mutación pase por Server Actions o Route Handlers con caché etiquetada, invalidar con `revalidateTag('catalog')`, `revalidateTag(\`product-${id}\`)` o `revalidatePath(...)`.
   - Mantener serialización mínima en el borde Server → Client (solo `id`, `status`, `version`, `updatedAt` ISO).
2. **Store Reactivo Ligero en Cliente (`src/lib/sync/qhatu-store.ts`):**
   - Basado en `useSyncExternalStore` nativo de React 19 (cero dependencias extra de estado global).
   - Mantiene `cartCount` y `favoriteIds: Set<string>` para búsqueda `O(1)`.
   - Las tarjetas de producto se suscriben únicamente a su booleano derivado (`useIsFavorite(productId)`), evitando re-renders innecesarios en listados de 20 ítems.
3. **Sincronización entre Pestañas (`src/lib/sync/broadcast-bus.ts`):**
   - Usa `BroadcastChannel('qhatu-sync')` con un **único listener singleton** a nivel de módulo.
   - Emite eventos tipados:
     ```typescript
     export type QhatuSyncEvent =
       | { type: 'CART_UPDATED'; count?: number }
       | { type: 'FAVORITE_TOGGLED'; productId: string; isFavorite: boolean }
       | { type: 'ORDER_CHANGED'; orderId: string }
       | { type: 'PRODUCT_UPDATED'; productId: string }
       | { type: 'AUTH_CHANGED' };
     ```
   - Las pestañas receptoras actualizan su store local de inmediato y ejecutan `startTransition(() => router.refresh())` (con *debounce* de `300 ms`) si la ruta activa depende de la entidad modificada.
4. **Hook Unificado `useRealtimeSync` (Fase 1 → Fase 2):**
   - **Fase 1 (MVP):** En `/orders/[id]` y `/appointments`, activa un `setInterval` condicional (`15–20 s`) **solo** si `status` es `PendingAppointment` o `Confirmed` y `document.visibilityState === 'visible'`, deteniéndose al alcanzar estados terminales (`Delivered`, `Cancelled`, `NoShow`).
   - **Fase 2 (SignalR):** Carga `@microsoft/signalr` dinámicamente (`import('@microsoft/signalr')`), negocia el ticket efímero vía `POST /api/realtime/negotiate-token`, se conecta con `.withAutomaticReconnect()` y desactiva el polling mientras el WebSocket esté `Connected` (reactivándolo automáticamente como *fallback* si la conexión cae).

---

## 4. Registro de Decisiones de Arquitectura (ADRs)

### ADR-RT-01: Diferimiento de SignalR a Fase 2 y Polling Condicional en MVP
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** `GEMINI.md` excluye WebSockets/SignalR del MVP (3–4 semanas) y el contenedor en Render tiene un presupuesto estricto de `≤ 120 MB RAM`.
- **Decisión:** Implementar en Fase 1 un hook `useRealtimeSync` basado en polling condicional (`15–20 s`, solo en estados transitorios y pestaña visible) + `router.refresh()`, dejando `IRealtimeNotifier` respaldado por `NullRealtimeNotifier`. En Fase 2 se activa `SignalRRealtimeNotifier` con `Microsoft.AspNetCore.SignalR.StackExchangeRedis`.
- **Alternativas descartadas:** Implementar SignalR desde el día 1 en el MVP (incrementa complejidad operativa, pruebas de reconexión y riesgo de alcance antes de validar liquidez inicial en UTP).
- **Consecuencias:** Cero consumo extra de RAM o conexiones en MVP; migración aditiva a Fase 2 sin modificar endpoints REPR existentes.

### ADR-RT-02: Autenticación SignalR vía Ticket Efímero en Upstash Redis (Bypassing Vercel BFF)
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** El BFF `/api/[...path]/route.ts` en Vercel no soporta WebSockets persistentes, y los navegadores no permiten cabeceras `Authorization` custom en el handshake WebSocket.
- **Decisión:** Exponer `POST /api/realtime/negotiate-token` (Fase 2) a través del BFF autenticado con cookies `HttpOnly`, generando un ticket opaco de un solo uso en Upstash Redis (`GETDEL`, TTL 45 s) que el cliente pasa vía `accessTokenFactory` directamente a `wss://api.qhatu.pe/hubs/qhatu`.
- **Alternativas descartadas:** Pasar el Access Token JWT en el query string `?access_token=...` (riesgo de exposición en logs de CDN/proxies) o depender exclusivamente de cookies cross-domain en `*.vercel.app` (bloqueadas por Safari/Brave en staging).
- **Consecuencias:** Handshake WebSocket seguro compatible tanto con staging (`*.vercel.app`) como con producción (`qhatu.pe` + `api.qhatu.pe`).

### ADR-EVT-01: Eventos In-Process (`IDomainEvent`) + Post-Commit (`IPostCommitEvent`) sin MediatR
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** Se requiere propagar cambios entre módulos (`Orders`, `Products`, `Cart`, `Appointments`, `StudentProfiles`, `UserPenalties`, Redis) sin acoplar slices ni ejecutar invalidaciones de caché antes de confirmar la transacción PostgreSQL.
- **Decisión:** Usar interfaces ligeras in-process (`IDomainEvent` dentro de la misma `DbTransaction` + RLS, e `IPostCommitEvent` ejecutado tras `CommitAsync()` con aislamiento de fallos).
- **Alternativas descartadas:** MediatR con notificaciones genéricas o patrón Transactional Outbox con tabla SQL y worker en segundo plano (sobre-ingeniería y consumo extra de RAM/conexiones Pooler en el MVP).
- **Consecuencias:** Consistencia ACID fuerte donde corresponde, cero invalidaciones prematuras de Upstash Redis y testabilidad unitaria directa sin Docker.

### ADR-FE-01: Sincronización Híbrida Cliente/Servidor en `qhatu-web`
- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** Los usuarios alternan entre catálogo SSR, detalle de producto, carrito y citas en múltiples pestañas desde dispositivos móviles con ancho de banda variable.
- **Decisión:** Combinar `startTransition(() => router.refresh())` para Server Components, `useSyncExternalStore` para estado compartido mínimo (`cartCount`, `favoriteIds`) y un singleton `BroadcastChannel('qhatu-sync')` entre pestañas.
- **Alternativas descartadas:** Redux/Zustand global para todo el catálogo o polling agresivo en todas las rutas (duplicación de estado servidor-cliente y mayor tamaño de bundle JS).
- **Consecuencias:** Cero dependencias externas de gestión de estado, re-renders acotados por booleano derivado y sincronización inmediata entre pestañas.
