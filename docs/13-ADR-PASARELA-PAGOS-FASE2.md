# 13 — ADR-PAY-01: Arquitectura de Pasarela de Pagos con Tarjeta (Fase 2 — Culqi / Stripe)

> Documento de decisión arquitectónica y referencia de diseño (Diátaxis: *Explanation* + *Reference* + *ADR*). Define la arquitectura objetivo para habilitar cobros con tarjeta (**Culqi** / **Stripe**) en **Fase 2**, garantizando idempotencia, consistencia bajo concurrencia y conciliación financiera sobre **PostgreSQL 17** y **.NET 10**.

---

## Frontera Estricta del MVP (Fase 1 vs. Fase 2)

> [!IMPORTANT]
> **Alcance diferido a Fase 2:** Conforme a la sección 6 de [GEMINI.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/GEMINI.md), la pasarela de pagos con tarjeta (**Culqi / Stripe**) **NO** forma parte del MVP (Fase 1). En el MVP únicamente operan los métodos contraentrega `Yape`, `Plin` y `Cash` validados presencialmente mediante código OTP/QR en `appointments`.
> Este documento es **exclusivamente de diseño**; no habilita endpoints, webhooks ni columnas de cobro con tarjeta en el código actual.

---

## Metadatos del ADR

- **ID:** `ADR-PAY-01`
- **Estado:** `Proposed (Fase 2 — Diferido)`
- **Fecha:** `2026-12-09`
- **Autores:** Arquitectura Backend, AppSec & Pagos — Qhatu

---

## Contexto

En Fase 2, Qhatu incorporará pagos con tarjeta de débito/crédito (`PaymentMethod.Card`) para reducir fricción en tickets medios/altos y complementar la entrega en campus (`MeetingPoint`). Al operar con dinero real y proveedores externos asíncronos (Culqi en Perú / Stripe internacional), surgen cuatro riesgos críticos:

1. **Cobros duplicados por reintentos:** Timeouts de red, doble clic del estudiante o reintentos del cliente/gateway pueden disparar múltiples intenciones de pago para una misma orden.
2. **Webhooks duplicados o fuera de orden:** Culqi/Stripe garantizan entrega *at-least-once*; un webhook `charge.succeeded` y `charge.refunded` pueden llegar repetidos o invertidos.
3. **Condiciones de carrera y deadlocks de stock:** Reservar stock mientras el usuario ingresa su tarjeta, expirar reservas abandonadas y capturar fondos concurrentemente puede causar doble captura o deadlocks (`40P01`) en PostgreSQL 17.
4. **Deriva financiera (silencio de webhooks):** Un fallo transitorio o caída de red puede dejar pagos cobrados en el proveedor sin reflejo en `orders` (pagos huérfanos) o reembolsos/contracargos sin registrar.

---

## Decisión

Implementar un módulo aislado `Features/Payments/` bajo **Vertical Slice Architecture (REPR)** desacoplado mediante el puerto `IPaymentGateway` (adaptadores `CulqiPaymentGateway` / `StripePaymentGateway`) y respaldado por un ledger persistente en **PostgreSQL 17** (`payments` + `payment_events` + `payment_operations`) protegido con **RLS multi-tenant (`university_id`)**.

### Alternativas Evaluadas

| Alternativa | Pros | Contras | Decisión |
| :--- | :--- | :--- | :--- |
| **A. Integración directa al SDK de Culqi en `CreateOrderUseCase`** | Menor código inicial. | Acopla el dominio de órdenes a un proveedor, impide migrar a Stripe y mezcla transacciones HTTP externas con transacciones ACID de BD. | **Rechazada** |
| **B. Guardar estado de idempotencia solo en Redis** | Baja latencia. | Volátil ante evicción/reinicio y separado de la transacción ACID de `orders`; rompe consistencia en fallos parciales. | **Rechazada** |
| **C. Puerto `IPaymentGateway` + Ledger ACID en PostgreSQL 17 (`payments`, `payment_events`, `payment_operations`)** | Idempotencia durable, auditoría *append-only*, portabilidad Culqi/Stripe y conciliación determinística. | Requiere 3 tablas nuevas y un job periódico de conciliación. | **Aceptada** |

---

## 1. Diseño de Datos en PostgreSQL 17 (Fase 2)

Todas las tablas siguen las convenciones de [04-DOMINIO-Y-MODELO-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/04-DOMINIO-Y-MODELO-DATOS.md): `uuid` (UUIDv7), `numeric(10,2)`, `timestamptz`, `xmin` (`IsRowVersion()`) y `FORCE ROW LEVEL SECURITY` por `university_id`.

### `payments` (Intención y estado maestro de pago)
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7), usado como `payment_id` interno |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` (RLS) |
| `order_id` | `uuid` | `NOT NULL`, FK -> `orders.id` |
| `provider` | `varchar(20)` | `NOT NULL`, `CHECK (provider IN ('Culqi', 'Stripe'))` |
| `provider_intent_id` | `varchar(120)` | `NULL`, `UNIQUE` parcial (`WHERE provider_intent_id IS NOT NULL`) |
| `idempotency_key` | `varchar(128)` | `NOT NULL`, `UNIQUE (university_id, order_id, idempotency_key)` |
| `amount` | `numeric(10,2)` | `NOT NULL`, `CHECK (amount > 0)` (recalculado server-side desde `orders.total`) |
| `currency` | `char(3)` | `NOT NULL DEFAULT 'PEN'` |
| `status` | `varchar(20)` | `NOT NULL`, `CHECK (status IN ('Pending', 'Authorized', 'Paid', 'Failed', 'Cancelled', 'Refunded'))` |
| `cached_response` | `jsonb` | `NULL` (respuesta exacta almacenada para reintentos idempotentes) |
| `expires_at` | `timestamptz` | `NOT NULL` (TTL de reserva de stock antes de expirar) |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |
| `updated_at` | `timestamptz` | `NOT NULL DEFAULT now()` |
| `xmin` | `xid` | Columna de sistema PostgreSQL (`IsRowVersion()`) |

### `payment_operations` (Idempotencia de Captura, Cancelación y Reembolso)
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NOT NULL`, FK -> `universities.id` (RLS) |
| `payment_id` | `uuid` | `NOT NULL`, FK -> `payments.id` |
| `request_id` | `varchar(128)` | `NOT NULL`, `UNIQUE (payment_id, operation, request_id)` |
| `operation` | `varchar(20)` | `NOT NULL`, `CHECK (operation IN ('Capture', 'Cancel', 'Refund'))` |
| `cached_response` | `jsonb` | `NOT NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

### `payment_events` (Inbox *append-only* y deduplicación de Webhooks)
| Columna | Tipo PostgreSQL | Restricciones / Notas |
| :--- | :--- | :--- |
| `id` | `uuid` | PK (UUIDv7) |
| `university_id` | `uuid` | `NULL` hasta resolver el `payment_id` asociado |
| `provider` | `varchar(20)` | `NOT NULL` (`Culqi` / `Stripe`) |
| `webhook_event_id` | `varchar(150)` | `NOT NULL` |
| `event_type` | `varchar(80)` | `NOT NULL` |
| `payload_sha256` | `varchar(64)` | `NOT NULL` (auditoría de integridad del payload) |
| `processed_at` | `timestamptz` | `NULL` |
| `created_at` | `timestamptz` | `NOT NULL DEFAULT now()` |

- **Restricción única de deduplicación:** `UNIQUE (provider, webhook_event_id)`.

---

## 2. Idempotencia

### 2.1 Creación de Intención de Pago (`Idempotency-Key`)
1. El cliente envía cabecera obligatoria `Idempotency-Key` (UUIDv7 generado por sesión de checkout) al crear la intención de pago.
2. El backend verifica en PostgreSQL si ya existe un registro en `payments` para `(university_id, order_id, idempotency_key)`:
   - Si existe y `cached_response` está presente: **retorna exactamente la respuesta almacenada** sin invocar a Culqi/Stripe ni generar nuevos identificadores.
   - Si no existe: inserta la fila en `payments` con estado `Pending` antes de invocar al proveedor (usando `payment_id` como `idempotency_key` hacia Stripe/Culqi) y persiste `cached_response` al recibir la respuesta del proveedor.
3. Para operaciones posteriores (`Capture`, `Cancel`, `Refund`), se exige `request_id` único persistido en `payment_operations`, retornando la respuesta almacenada ante cualquier reintento.
4. Métodos asíncronos o pendientes de confirmación 3DS jamás se marcan como `Paid` síncronamente; permanecen en `Pending` hasta confirmación explícita del webhook o consulta de estado.

### 2.2 Deduplicación de Webhooks (`ON CONFLICT DO NOTHING`)
1. **Autenticidad:** Verificar firma criptográfica del webhook en tiempo constante (HMAC-SHA256 / `Stripe-Signature` / cabecera de verificación de Culqi) antes de parsear negocio.
2. **Inserción idempotente:**
   ```sql
   INSERT INTO payment_events (id, provider, webhook_event_id, event_type, payload_sha256, created_at)
   VALUES (@id, @provider, @webhook_event_id, @event_type, @payload_sha256, now())
   ON CONFLICT (provider, webhook_event_id) DO NOTHING;
   ```
3. Si `affectedRows == 0`, el evento ya fue recibido: se verifica opcionalmente el `payload_sha256` (alertando si difiere para el mismo `webhook_event_id`) y se responde `200 OK` inmediatamente sin reprocesar.

---

## 3. Concurrencia, Máquina de Estados y Anti-Deadlock

### 3.1 Máquina de Estados de Pago

```mermaid
stateDiagram-v2
    [*] --> Pending: Intención creada (Idempotency-Key)
    Pending --> Authorized: Pre-autorización 3DS / Hold aprobado
    Pending --> Paid: Cargo directo confirmado (webhook)
    Pending --> Failed: Rechazo de tarjeta o expiración TTL
    Authorized --> Paid: Captura ejecutada (request_id)
    Authorized --> Cancelled: Liberación / Cancelación (request_id)
    Paid --> Refunded: Reembolso confirmado (request_id)
```

### 3.2 Bloqueo Pesimista (`FOR UPDATE`), `xmin` y Doble Captura
- Toda transición de estado en `payments` ejecuta dentro de una transacción con `SET LOCAL statement_timeout = '5s'`:
  ```sql
  SELECT id, status, amount, xmin
  FROM payments
  WHERE id = @payment_id AND university_id = @university_id
  FOR UPDATE;
  ```
- **Protección contra doble captura:** Solo se permite `Capture` si `status == 'Authorized'`. Si un segundo request llega concurrentemente, espera el lock de fila y al leer `status == 'Paid'` retorna la respuesta idempotente de `payment_operations` (si coincide `request_id`) o `409 Conflict` (`INVALID_PAYMENT_STATE`).
- **Webhooks fuera de orden:** Las transiciones son estrictamente monótonas. Si un webhook `payment.authorized` o `payment.failed` llega cuando `payments.status` ya es `Paid` o `Refunded`, la máquina de estados ignora la regresión, registra `processed_at` en `payment_events` y emite una advertencia estructurada en logs.

### 3.3 Expiración de Reserva de Stock sin Deadlocks (`40P01`)
- Durante `Pending`, la reserva temporal de stock se descuenta atómicamente ordenando los `product_id` en orden ascendente (`ORDER BY product_id ASC`) para evitar ciclos de locks entre órdenes concurrentes (misma regla anti-deadlock que `IT-03`).
- Si el pago no se completa antes de `payments.expires_at`, un job periódico ejecuta:
  1. Selecciona lotes acotados (`LIMIT 100`) con `FOR UPDATE SKIP LOCKED` sobre `payments WHERE status = 'Pending' AND expires_at < now()`.
  2. Transiciona `payments.status` a `Failed` (y `orders.status` a `Cancelled`) y restaura el stock de `order_items` ordenados por `product_id ASC` (`UPDATE products SET stock = stock + @qty, status = CASE WHEN status = 'OutOfStock' THEN 'Active' ELSE status END WHERE id = @product_id`).
  3. El uso de `SKIP LOCKED` + ordenamiento determinístico por `product_id` garantiza cero contención con nuevas compras y cero deadlocks.

---

## 4. Conciliación Financiera Periódica

Un *Background Worker* programado (ejecución diaria al cierre de jornada en `America/Lima`, p. ej. `02:00 PET`) realiza el cuadre entre el ledger interno y el reporte/API de liquidaciones de Culqi o Stripe:

1. **Extracción acotada:** Consulta `payments` e `orders` de la ventana `[T - 48h, T - 15m]` (excluyendo los últimos 15 min para evitar falsos positivos con transacciones en vuelo) y descarga las transacciones liquidadas/reembolsadas del API del proveedor.
2. **Detección de discrepancias:**
   - **Pago huérfano (Proveedor = Cobrado, Qhatu = No existe o `Failed`):** Dispara alerta crítica operativa y bloquea despacho; requiere investigación o reembolso automático según regla de negocio.
   - **Webhook perdido (Proveedor = `Paid`/`Refunded`, Qhatu = `Pending`/`Authorized`):** El job aplica la transición faltante de forma idempotente (respetando la máquina de estados y `FOR UPDATE`) y registra el evento de auditoría.
   - **Reembolso asíncrono o contracargo (*chargeback*):** Actualiza `payments.status = 'Refunded'`, registra incidencia en auditoría y notifica a operaciones.
   - **Diferencia de montos:** Verifica `ABS(provider_amount - payments.amount) == 0` en moneda `PEN`.
3. **Alertas operativas:** Emite métricas OpenTelemetry (`qhatu.payments.reconciliation.mismatches`) y alerta estructurada sin PII de tarjeta (sin PAN/CVV, cumplimiento PCI-DSS SAQ-A al usar tokenización en frontend con Culqi.js / Stripe Elements).

---

## Consecuencias

- **Positivas:**
  - Cero riesgo de doble cobro ante reintentos de red o doble clic gracias a `Idempotency-Key` + `cached_response` persistido en PostgreSQL 17.
  - Tolerancia total a webhooks duplicados o desordenados (`ON CONFLICT DO NOTHING` + máquina de estados monótona).
  - La frontera del MVP permanece 100 % limpia hasta la aprobación explícita de Fase 2.
- **Negativas / Costos:**
  - Requiere implementar un worker de expiración de reservas (`SKIP LOCKED`) y un job de conciliación diaria al iniciar Fase 2.
  - Incrementa la complejidad de pruebas de integración (requerirá simuladores/stubs de webhooks firmados de Culqi y Stripe).
