# 07 — Diseño UI/UX, Mapa de Rutas y Patrones Next.js (`qhatu-web`)

> Documento de especificación frontend (Diátaxis: *Reference* & *Explanation*). Define el mapa de rutas de **Next.js App Router**, la división **SSR vs. Client Components**, la arquitectura **BFF Proxy** para cookies `HttpOnly` y los lineamientos visuales/UX para uso móvil en campus.

---

## 1. Mapa de Rutas e Hibridación SSR / Client Components

| Ruta (`src/app/`) | Tipo Renderizado | Propósito | Optimizaciones Obligatorias (`vercel-react-best-practices`) |
| :--- | :--- | :--- | :--- |
| `/` | **SSR (Server Component + `<Suspense>`)** | Catálogo público paginado por sede, categoría y búsqueda. | `Promise.all` (campuses + categories + products), Skeletons UI para absorber *cold starts* de Render. |
| `/products/[id]` | **SSR (Server Component + `<Suspense>`)** | Detalle de producto, galería R2, reputación del vendedor y botón de favoritos/carrito. | `server-serialization` mínima hacia Client Components hijos (solo IDs, precio, stock, disponibilidad). |
| `/auth/login`, `/auth/register`, `/auth/verify-email`, `/auth/reset-password` | **Client Component** | Flujos de autenticación institucional `@utp.edu.pe` y verificación por token. | Validación inmediata de dominio `@utp.edu.pe` en cliente + mensajes RFC 9457 claros. |
| `/favorites` | **SSR + Client Actions** | Listado de productos guardados del estudiante autenticado. | Reenvío de cookies en SSR; optimismo UI al quitar favorito. |
| `/cart` | **Client Component** | Carrito persistente agrupado automáticamente por **`(seller_id, campus_id)`** para checkout single-seller. | Cada grupo tiene su propio botón *"Coordinar cita y pedir"* con selector de `MeetingPoint` y bloque `SellerAvailability`. |
| `/orders` y `/orders/[id]` | **SSR + Client Actions** | Historial de órdenes (`buyer` / `seller`), estado de pago contraentrega y timeline de `order_status_history`. | Código OTP/QR renderizado bajo demanda con `next/dynamic` (`bundle-dynamic-imports`). |
| `/appointments` | **Client Component** | Gestión de citas: confirmación por vendedor (`Pending` → `Confirmed`), escaneo/ingreso de OTP/QR (`Completed`) y reporte `NoShow`. | Lector QR cargado dinámicamente (`next/dynamic`) solo al abrir modal de entrega. |
| `/seller/products` y `/seller/products/[id]/edit` | **Client Component** | CRUD de productos del vendedor y subida directa de hasta 5 imágenes a Cloudflare R2. | Compresión/redimensionado en cliente antes de `PUT` directo a R2 (nunca pasar binarios por `/api`). |
| `/seller/availabilities` | **Client Component** | Grilla semanal (`day_of_week` 1..7, `start_time`–`end_time`) por `Campus`. | Manejo explícito de `409 Conflict` (`23P01`) si un bloque se solapa. |

---

## 2. Patrón BFF Proxy (`src/app/api/[...path]/route.ts`)

Para evitar que navegadores (Safari, Brave, Chrome) bloqueen cookies `HttpOnly` entre `*.vercel.app` y `*.onrender.com`:

```mermaid
flowchart LR
    Browser["Navegador (qhatu.pe / *.vercel.app)"] -->|"1. Fetch same-origin /api/*"| BFF["Next.js Route Handler (/api/[...path])"]
    BFF -->|"2. Proxy + Cookie / Set-Cookie"| API["Qhatu.Api (Render US-East)"]
    Browser -->|"3. PUT Presigned URL (Directo <= 5 MB)"| R2["Cloudflare R2"]
    SSR["Next.js Server Components"] -->|"Fetch directo + cookies()"| API
```

- **Regla estricta:** El Route Handler `/api/[...path]/route.ts` reenvía `cookie` y `set-cookie`, pero **jamás** recibe archivos binarios de imagen; la subida de fotos va directo del navegador a Cloudflare R2.
- **Refresco transparente:** Ante un `401` en llamadas autenticadas desde cliente, el cliente `fetch` invoca `POST /api/auth/refresh` una sola vez (con lock para evitar tormenta de refreshes paralelos) y reintenta la petición original.

---

## 3. Flujo UX de Reserva de Cita en Campus (`America/Lima`)

1. En `/cart` (dentro de un grupo `(sellerId, campusId)`), el cliente consulta en paralelo (`Promise.all`):
   - `GET /api/campuses/{campusId}/meeting-points`
   - `GET /api/sellers/{sellerId}/availabilities?campusId={campusId}`
2. El selector muestra los próximos **7 días** en zona horaria **`America/Lima` (UTC-5)**, desglosando bloques concretos dentro de las franjas `start_time..end_time` del vendedor.
3. Al confirmar, envía `startsAt` y `endsAt` como `DateTimeOffset` ISO-8601 (`-05:00`) junto al `meetingPointId` y `paymentMethod` (`Yape | Plin | Cash`).
4. Si el servidor retorna `409 Conflict` (stock agotado o `xmin` modificado), la UI muestra el detalle exacto de `ProblemDetails` y refresca el carrito sin perder la selección del punto de encuentro.

---

## 4. Lineamientos de Diseño Visual y Accesibilidad (Campus Mobile-First)

- **Contexto de uso:** Estudiantes caminando entre pabellones con conectividad móvil variable y pantalla vertical (`360px–430px`).
- **Jerarquía y Legibilidad:**
  - Contraste mínimo **WCAG AA** (`>= 4.5:1` en texto, `>= 3:1` en controles).
  - Áreas táctiles mínimas de `44x44 px` en botones de carrito, selector de bloques horarios y validación OTP.
  - Precios siempre formateados en Soles (`S/ 15.00`) con fuente tabular (`tabular-nums`).
- **Resiliencia Visual (*Cold-Start*):**
  - Toda ruta SSR expone `loading.tsx` con Skeletons proporcionales a las tarjetas reales para evitar *Cumulative Layout Shift* (CLS).
  - Imágenes de producto sirven `public_url` de R2 con `sizes` responsivos y placeholder neutro ante carga lenta.
- **Anti-bloating de Bundle:**
  - Prohibidos *barrel imports* masivos (`bundle-barrel-imports`).
  - Componentes pesados (lector/generador QR, compresor de imagen) cargados exclusivamente con `next/dynamic(..., { ssr: false })`.

---

## 5. Sincronización Reactiva entre Vistas y Pestañas

Para mantener sincronizados el Navbar (`cartCount`), el catálogo (`favorites`), el carrito y el seguimiento de citas sin duplicar estado ni inflar el bundle móvil (ver matriz de caché y ciclo anti-obsoletos en [14-FRONTEND-DATA-FLOW-Y-CACHE.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/14-FRONTEND-DATA-FLOW-Y-CACHE.md) y arquitectura en [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md)):

1. **Refresco de Server Components:** Tras mutar datos en un Client Component, invocar `startTransition(() => router.refresh())` (no bloquea interacciones táctiles en campus) y `revalidateTag(...)` cuando la mutación pase por Server Actions / Route Handlers con tags.
2. **Store Cliente Mínimo (`src/lib/sync/qhatu-store.ts`):** Usa `useSyncExternalStore` con `cartCount` y `favoriteIds: Set<string>` (`O(1)`), suscribiendo las tarjetas únicamente al booleano derivado (`useIsFavorite(id)`) para evitar re-renders en cascada.
3. **Sincronización Multi-Pestaña (`BroadcastChannel('qhatu-sync')`):** Un único listener singleton a nivel de módulo propaga `CART_UPDATED`, `FAVORITE_TOGGLED`, `ORDER_CHANGED`, `PRODUCT_UPDATED` y `AUTH_CHANGED` hacia otras pestañas abiertas (con *debounce* de `300 ms`).
4. **Hook `useRealtimeSync` (Fase 1 → Fase 2):**
   - **Fase 1 (MVP):** Polling condicional (`15–20 s`) en `/orders/[id]` y `/appointments` **únicamente** cuando `status` es `PendingAppointment` o `Confirmed` y `document.visibilityState === 'visible'`.
   - **Fase 2:** Carga dinámica condicional (`import('@microsoft/signalr')`) solo en rutas privadas autenticadas, negociando ticket efímero vía `POST /api/realtime/negotiate-token` y desactivando el polling mientras el WebSocket esté `Connected`.
