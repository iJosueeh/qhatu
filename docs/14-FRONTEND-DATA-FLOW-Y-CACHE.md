# 14 — Flujo de Datos, Estrategia Anti-Caché y Presupuesto de Librerías (`qhatu-web`)

> Documento de especificación frontend (Diátaxis: *Reference* + *Explanation*). Complementa a [07-DISENO-UI-UX-Y-FLUJOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/07-DISENO-UI-UX-Y-FLUJOS.md) y [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md) sin duplicar los ADRs existentes (`ADR-FE-01`, `ADR-RT-01`, `ADR-RT-02`).

---

## 1. Matriz de Renderizado y Políticas de Caché por Ruta/Entidad

En Next.js App Router coexisten dos cachés en servidor (**Data Cache** de `fetch` y **Full Route Cache**) y una caché en cliente (**Router Cache**). Para evitar servir precios antiguos, productos agotados (`OutOfStock`) o publicaciones eliminadas (`Deleted`), cada ruta aplica una política explícita:

| Ruta (`frontend/src/app/`) | Tipo de Renderizado | Política `fetch` / Segment Config | Tags / Revalidación | Justificación Anti-Obsoletos |
| :--- | :--- | :--- | :--- | :--- |
| **`/`** (Catálogo público) | SSR + `<Suspense>` (`force-dynamic` cuando hay `searchParams`) | `cache: 'no-store'` en búsquedas filtradas; `next: { tags: ['campuses', 'categories'], revalidate: 300 }` para catálogos maestros estables | `revalidateTag('catalog')` tras mutaciones de producto o checkout | Los filtros (`campusId`, `categoryId`, `search`, `page`) cambian por request; `campuses` y `categories` casi no mutan y toleran 5 min. |
| **`/products/[id]`** | SSR + `<Suspense>` | **`cache: 'no-store'`** (o `next: { tags: ['catalog', 'product-{id}'] }` con invalidación inmediata) | `revalidateTag('product-{id}')` + `visibilitychange`/`focus` en cliente | Garantiza que un cambio de precio, `stock === 0` (`OutOfStock`) o `status === 'Deleted'` en `Qhatu.Api` se refleje al instante al recargar o enfocar. |
| **`/favorites`** | SSR + Client Actions | `export const dynamic = 'force-dynamic'` + `cache: 'no-store'` | `router.refresh()` + `qhatu-store.ts` optimista | Ruta privada dependiente de cookie de sesión; prohibido compartir caché entre usuarios. |
| **`/cart`** | Client Component (datos frescos en montaje) | `cache: 'no-store'` vía BFF `/api/cart` | Revalidación en `focus` / `visibilitychange` + `CART_UPDATED` | El carrito no bloquea stock (`GEMINI.md`); debe mostrar `CurrentPrice`, `CurrentStock` e `IsAvailable` reales antes de confirmar. |
| **`/orders`**, **`/orders/[id]`** | SSR (`force-dynamic`) + Client Sync | `export const dynamic = 'force-dynamic'` + `cache: 'no-store'` | Polling condicional `18 s` en `PendingAppointment` / `Confirmed` (`useRealtimeSync`) | Contiene OTP descifrado exclusivo del comprador y transiciones de estado en vivo. |
| **`/appointments`** | Client Component + BFF | `cache: 'no-store'` | Polling condicional `18 s` si hay citas activas + `ORDER_CHANGED` | Evita confirmar o completar citas ya modificadas por la contraparte. |
| **`/seller/*`** | Client Component + BFF | `cache: 'no-store'` | `PRODUCT_UPDATED` + `revalidateTag` cuando aplique | Edición con `Version` (`xmin`), subida R2 y grilla `SellerAvailability` (`23P01`). |
| **`/auth/*`** | Client Component | `cache: 'no-store'` | `AUTH_CHANGED` en `BroadcastChannel` al iniciar/cerrar sesión | Limpia caches locales y fuerza `router.refresh()` en otras pestañas. |

> **Regla estricta para rutas privadas:** Toda ruta privada (`/cart`, `/favorites`, `/orders`, `/orders/[id]`, `/appointments`, `/seller/*`) tiene **prohibido** usar Data Cache o Full Route Cache (`dynamic = 'force-dynamic'`, `cache: 'no-store'`).

---

## 2. Ciclo de Mutación e Invalidación Sin Datos Obsoletos

### 2.1 Cliente API Único y BFF Proxy (`src/app/api/[...path]/route.ts`)

```mermaid
sequenceDiagram
    actor UI as Client Component
    participant API as apiFetch (client.ts)
    participant BFF as /api/[...path]/route.ts
    participant BE as Qhatu.Api (.NET 10)

    UI->>API: Mutación (ej. PUT /api/cart/items/{id})
    API->>BFF: fetch + X-Requested-With: QhatuWeb
    BFF->>BE: Proxy cookie -> Qhatu.Api
    alt Respuesta 401 Unauthorized
        BE-->>BFF: 401
        BFF-->>API: 401
        Note over API: Lock single-flight (1 solo refresh para N requests)
        API->>BFF: POST /api/auth/refresh
        BFF->>BE: Rota cookie qhatu_refresh
        BE-->>BFF: 200 + Set-Cookie
        BFF-->>API: 200 + Set-Cookie
        API->>BFF: Reintenta request original
    end
    BE-->>BFF: 2xx / 409 / 429 + ProblemDetails
    BFF-->>UI: Respuesta tipada (ApiProblemError si !ok)
```

1. **Seguridad del BFF:**
   - Exige `X-Requested-With: QhatuWeb` y valida `Origin` / `Referer` en métodos mutadores (`POST`, `PUT`, `PATCH`, `DELETE`).
   - Reenvía `cookie` hacia `API_BASE_URL` y propaga todos los `set-cookie` (`headers.getSetCookie()`) al navegador.
   - **Prohibido recibir binarios:** rechaza con `415 Unsupported Media Type` cualquier `multipart/form-data`, `image/*` o `application/octet-stream` (las imágenes suben directo a Cloudflare R2 vía Presigned URL).
2. **Lock Single-Flight ante `401`:**
   - Una promesa compartida a nivel de módulo (`refreshInFlight`) evita tormentas de refreshes paralelos cuando expira el Access Token y varias vistas consultan a la vez. Si el refresh falla, limpia el store local, emite `AUTH_CHANGED` y redirige a `/auth/login`.
3. **Parseo RFC 9457 (`ProblemDetails`):**
   - Toda respuesta `>= 400` se parsea en `ApiProblemError` preservando `type`, `title`, `status`, `detail`, `errors` (validación por campo) y `retryAfterSeconds` (cabecera `Retry-After` en `429`).

### 2.2 Secuencia de Mutación (`Cart`, `Favorites`, `Products`, `Orders`, `Appointments`)

1. **Actualización optimista acotada (`src/lib/sync/qhatu-store.ts`):**
   - Basada en `useSyncExternalStore` nativo de React 19 (solo `cartCount` y `favoriteIds: Set<string>`).
   - Al alternar favorito o actualizar carrito, el store aplica el cambio inmediato en UI y revierte (*rollback*) si `apiFetch` lanza `ApiProblemError`.
2. **Propagación Multi-Pestaña (`src/lib/sync/broadcast-bus.ts`):**
   - `BroadcastChannel('qhatu-sync')` emite eventos tipados: `CART_UPDATED`, `FAVORITE_TOGGLED`, `ORDER_CHANGED`, `PRODUCT_UPDATED`, `AUTH_CHANGED`.
   - Las demás pestañas actualizan su store local al instante y ejecutan `startTransition(() => router.refresh())` con *debounce* de `300 ms`.
3. **Revalidación de Server Components:**
   - Tras completar una mutación exitosa en Client Component, se llama `startTransition(() => router.refresh())` para sincronizar el árbol RSC activo sin bloquear interacciones táctiles. Cuando la mutación pase por Server Actions / Route Handlers con tags, se invoca `revalidateTag('catalog')` o `revalidateTag('product-{id}')`.
4. **Manejo de `409 Conflict` y `429 Too Many Requests` sin pérdida de formulario:**
   - **`409 Conflict`** (`xmin` en `Product`/`Appointment`, stock insuficiente en `POST /api/orders`, o solapamiento `23P01` en `SellerAvailability`): la UI muestra un banner inline con `problem.detail` y ofrece/refresca el estado fresco del recurso **sin limpiar** los campos ya elegidos por el usuario (ej. `meetingPointId`, `paymentMethod`, o datos del formulario de edición).
   - **`429 Too Many Requests`:** muestra el tiempo de espera (`Retry-After`) y deshabilita temporalmente el botón de envío conservando intactos los valores ingresados.
5. **Revalidación por Visibilidad y Polling Condicional (Fase 1 MVP):**
   - En `/cart` y `/products/[id]`, los listeners `visibilitychange` y `focus` revalidan datos al volver a la pestaña.
   - En `/orders/[id]` y `/appointments`, `useRealtimeSync` ejecuta un `setInterval` cada **`18 s`** **únicamente** cuando `status` es `PendingAppointment` o `Confirmed` y `document.visibilityState === 'visible'`. Se detiene automáticamente en `Delivered`, `Cancelled` o `NoShow`. (SignalR queda diferido a Fase 2 según `GEMINI.md`).

---

## 3. Presupuesto de Librerías (`ponytail`)

| Paquete | Rol | Justificación |
| :--- | :--- | :--- |
| `next`, `react`, `react-dom`, `typescript` | Core App Router + React 19 | Stack obligatorio de `GEMINI.md`. |
| `tailwindcss`, `@tailwindcss/postcss` | Sistema visual Tailwind v4 | Tokens de Figma Make, cero runtime CSS-in-JS. |
| `@radix-ui/react-dialog`, `@radix-ui/react-select`, `@radix-ui/react-tabs`, `class-variance-authority`, `clsx`, `tailwind-merge` | `shadcn/ui` selectivo (`src/components/ui/`) | Accesibilidad WAI-ARIA/teclado en modales, selectores y pestañas móviles (~10–14 KB gzipped total), 100% compatible con Tailwind v4 y React 19. |
| `qrcode.react` | Generación de QR en citas | Cargado exclusivamente bajo demanda con `next/dynamic(..., { ssr: false })` en `/orders/[id]` (~8 KB gzipped). |

- **Exclusiones explícitas:** Prohibido instalar **Redux**, **Zustand**, **Axios**, **HeroUI**, o runtimes pesados de animación (**Framer Motion** / **GSAP** / **Three.js**). Las animaciones del Hero y tarjetas de la Landing se implementan en **CSS puro** (`@keyframes` / `transition`).
