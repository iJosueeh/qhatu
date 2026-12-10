# 16 — ADR-SUB-01: Suscripción Opcional `Qhatu Tienda` (Emprendimientos Estudiantiles)

> Documento de decisión arquitectónica y producto (Diátaxis: *Explanation* + *Reference* + *ADR*). Define el diseño técnico, flujo de cobro idempotente, reglas de cuota y cumplimiento legal para el plan mensual `Qhatu Tienda`, diferido a **Etapa 2 (post-masa crítica)** según [15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md).

---

## Metadatos del ADR

- **ID:** `ADR-SUB-01`
- **Estado:** `Proposed (Etapa 2 — Post-Tracción)`
- **Fecha:** `2026-12-09`
- **Autores:** Producto, Arquitectura Backend & Cumplimiento — Qhatu
- **Relacionado con:** [13-ADR-PASARELA-PAGOS-FASE2.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/13-ADR-PASARELA-PAGOS-FASE2.md), [15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md)

---

## Contexto

Durante la validación en campus, los estudiantes casuales publican 1–5 artículos usados por ciclo, mientras que los emprendimientos estudiantiles (comida, papelería, impresión 3D, ropa, accesorios) requieren catálogo ampliado, variantes, horarios semanales recurrentes y analítica de demanda.

El reto es monetizar a estos vendedores recurrentes sin imponer comisiones por venta al estudiante común ni introducir *dark patterns* en el flujo de cancelación.

---

## Decisión

Implementar en Etapa 2 un modelo de tres niveles sin comisión transaccional P2P:
1. **`free` (Estudiante P2P — S/ 0.00 siempre):** Hasta **8 productos activos**, 0% comisión, citas en `MeetingPoint` y pago contra revisión.
2. **`campus_shop` (`Qhatu Tienda` — S/ 19.90/mes IGV incluido, ancla recomendada):** Hasta **50 productos activos**, variantes/combos, plantillas semanales en `SellerAvailability`, badge `"Emprendimiento Verificado"` y analítica básica por sede.
3. **`campus_pro` (`Campus Pro / B2B` — S/ 79.00/mes IGV incluido, ancla superior):** Publicaciones activas ilimitadas, **4 Boosts `"Destacado"` al mes**, cupones `.edu` y **Factura Electrónica** (SUNAT RMT) para tiendas de alto volumen o negocios locales alrededor de la sede.

---

## 1. Diseño de Datos (PostgreSQL 17 + RLS)

### `subscription_plans`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `code` | `varchar(30)` | `NOT NULL UNIQUE` (`'free'`, `'campus_shop'`, `'campus_pro'`) |
| `name` | `varchar(80)` | `NOT NULL` |
| `price_pen` | `numeric(10,2)` | `NOT NULL CHECK (price_pen >= 0)` |
| `max_active_products` | `integer` | `NOT NULL CHECK (max_active_products > 0)` |
| `is_active` | `boolean` | `NOT NULL DEFAULT true` |

### `seller_subscriptions`
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` (RLS) |
| `seller_id` | `uuid` | `NOT NULL`, FK -> `users.id` |
| `plan_id` | `uuid` | `NOT NULL`, FK -> `subscription_plans.id` |
| `status` | `varchar(20)` | `NOT NULL CHECK (status IN ('Active', 'PastDue', 'Cancelled', 'Expired'))` |
| `current_period_start` | `timestamptz` | `NOT NULL` |
| `current_period_end` | `timestamptz` | `NOT NULL` |
| `auto_renew` | `boolean` | `NOT NULL DEFAULT false` |
| `xmin` | `xid` | Concurrencia optimista (`IsRowVersion()`) |

---

## 2. Reglas de Cuota, Cobro Idempotente y Degradación Segura

1. **Control de cuota en `CreateProductUseCase`:**
   - Consultar `max_active_products` del plan vigente (o `8` por defecto si no tiene fila en `seller_subscriptions`).
   - Si supera el límite, retornar `409 Conflict` con `ProblemDetails` claro invitando a pausar/archivar un producto o mejorar a `Qhatu Tienda`.
2. **Idempotencia en cobro recurrente (`payment-idempotency`):**
   - Al renovar vía pasarela (`ADR-PAY-01`), generar `idempotency_key` determinístico por `(seller_id, billing_cycle_yyyy_mm)` en `payments` para evitar cargos duplicados por reintentos del scheduler o webhooks.
   - Toda cancelación o reembolso usa `requestId` único en `payment_operations`.
3. **Degradación segura (sin pérdida de datos):**
   - Si la suscripción vence o se cancela, **nunca eliminar productos** del emprendedor; pasar automáticamente a estado `Paused` los productos activos que excedan el límite gratuito (manteniendo activos los 8 más recientes) hasta que renueve o archive manualmente.
4. **Cumplimiento INDECOPI & SUNAT:**
   - Botón de cancelación directa en 1 clic desde `/seller/plan` (conserva acceso hasta `current_period_end`).
   - Emisión de **Boleta de Venta Electrónica** o **Factura Electrónica** bajo Régimen MYPE Tributario (RMT) y enlace obligatorio al **Libro de Reclamaciones Virtual** antes de activar el primer cobro.
