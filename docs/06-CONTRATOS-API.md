# 06 — Contratos de API REST (REPR / .NET 10 Minimal APIs)

> Documento de especificación de interfaz (Diátaxis: *Reference*). Define los contratos HTTP, DTOs (`sealed record`), códigos de estado (`TypedResults`) y manejo de errores RFC 9457 (`ProblemDetails`) de `Qhatu.Api` para la Fase 1 (MVP).

---

## 1. Convenciones Globales de Contrato

- **Base URL:** `/api` (en `qhatu-web` las llamadas del navegador pasan por `/api/[...path]/route.ts` para cookies `HttpOnly` *same-origin*).
- **Seguridad y Rate Limiting (ver [10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md)):**
  - Todo método mutador (`POST`, `PUT`, `PATCH`, `DELETE`) enviado al BFF de Next.js debe incluir la cabecera `X-Requested-With: QhatuWeb` y pasar validación estricta de `Origin`/`Referer`.
  - Endpoints críticos aplican `AddRateLimiter` retornando `429 Too Many Requests` (`ProblemDetails`) con cabecera `Retry-After`.
- **Serialización JSON (`System.Text.Json` estricto):**
  - Nombres en `camelCase` (estándar `System.Text.Json` web) y omisión de nulos (`JsonIgnoreCondition.WhenWritingNull`).
  - `JsonNumberHandling.Strict`, `AllowDuplicateProperties = false` y `PropertyNameCaseInsensitive = false`.
  - Todos los `enum` serializados como `string` (`JsonStringEnumConverter`).
  - Fechas/horas siempre en `DateTimeOffset` ISO-8601 con offset UTC (`Z` o `-05:00`), nunca `DateTime`.
  - Montos monetarios en `decimal` (`numeric(10,2)`).
- **Trazabilidad y Correlación:** Todo request/response propaga `X-Correlation-Id` y `X-Trace-Id` (W3C `traceparent`).
- **Validación:** `builder.Services.AddValidation()` (Data Annotations sobre `sealed record`). Errores de validación retornan `400 Bad Request` (`HttpValidationProblemDetails`).
- **Errores RFC 9457 (`Middleware/GlobalExceptionHandler.cs` — catálogo completo en [11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md)):**
  - `DbUpdateConcurrencyException` (`xmin`) → `409 Conflict` (`type: "https://qhatu.pe/errors/concurrency-conflict"`).
  - `PostgresException` `23P01` (`exclusion_violation`) → `409 Conflict` (`type: "https://qhatu.pe/errors/schedule-conflict"`).
  - `PostgresException` `23505` (`unique_violation`) → `409 Conflict` (`type: "https://qhatu.pe/errors/duplicate-resource"`).
  - `PostgresException` `57014` (`statement_timeout`) → `504 Gateway Timeout` (`type: "https://qhatu.pe/errors/database-timeout"`).

### Contrato Común de Paginación
```csharp
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);
```

---

## 2. Endpoints por Módulo REPR (`Features/`)

### 2.1 `Features/Auth/`
| Endpoint | Auth | Request (`sealed record`) | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `POST /api/auth/register` | Anónimo *(Rate Limited)* | `RegisterRequest(InstitutionalEmail, Password, StudentCode, FullName, Career, DefaultCampusId, AcceptPrivacyPolicy, TermsVersion)` | `201 Created` (`RegisterResponse`), `400`, `409`, `429` |
| `POST /api/auth/verify-email` | Anónimo | `VerifyEmailRequest(Token)` | `204 NoContent`, `400`, `409` |
| `POST /api/auth/login` | Anónimo *(Rate Limited)* | `LoginRequest(InstitutionalEmail, Password)` | `200 Ok<AuthSessionResponse>` (+ cookie `qhatu_refresh`), `401`, `429` |
| `POST /api/auth/refresh` | Cookie | *(lee cookie `HttpOnly` `qhatu_refresh`)* | `200 Ok<AuthSessionResponse>` (rota cookie), `401` |
| `POST /api/auth/logout` | Auth / Cookie | *(revoca familia en Redis y limpia cookie)* | `204 NoContent` |
| `POST /api/auth/forgot-password` | Anónimo *(Rate Limited)* | `ForgotPasswordRequest(InstitutionalEmail)` | `202 Accepted` *(siempre 202 anti-enumeración)*, `429` |
| `POST /api/auth/reset-password` | Anónimo | `ResetPasswordRequest(Token, NewPassword)` | `204 NoContent`, `400` |
| `GET /api/auth/me` | JWT | — | `200 Ok<CurrentUserResponse>`, `401` |

### 2.1.1 `Features/Account/` *(Derechos ARCO — Ley N.° 29733)*
| Endpoint | Auth | Request (`sealed record`) | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `GET /api/account/export` | JWT | — *(Acceso y portabilidad de PII e historial)* | `200 Ok<AccountDataExportResponse>`, `401` |
| `PATCH /api/account/profile` | JWT | `UpdateProfileRequest(FullName, Career, DefaultCampusId)` | `200 Ok<CurrentUserResponse>`, `400`, `401` |
| `DELETE /api/account` | JWT | `DeleteAccountRequest(ConfirmPassword)` *(anonimización irreversible; falla con `409` si hay órdenes activas)* | `204 NoContent`, `400`, `401`, `409` |

### 2.2 `Features/Universities/`, `Campuses/`, `MeetingPoints/`
| Endpoint | Auth | Query / Route Params | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `GET /api/universities` | Anónimo | — | `200 Ok<IReadOnlyList<UniversityResponse>>` |
| `GET /api/universities/{universityId:guid}/campuses` | Anónimo | `universityId` | `200 Ok<IReadOnlyList<CampusResponse>>` |
| `GET /api/campuses/{campusId:guid}/meeting-points` | Anónimo | `campusId` | `200 Ok<IReadOnlyList<MeetingPointResponse>>` |
| `GET /api/categories` | Anónimo | `type?` (`Product`/`Academic`/`Service`) | `200 Ok<IReadOnlyList<CategoryResponse>>` |

### 2.3 `Features/Products/` y `Features/Favorites/`
| Endpoint | Auth | Request / Query | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `GET /api/products` | Anónimo | `?campusId=&categoryId=&search=&page=1&pageSize=20` | `200 Ok<PagedResponse<ProductListItemResponse>>` |
| `GET /api/products/{id:guid}` | Anónimo | `id` | `200 Ok<ProductDetailResponse>`, `404` |
| `POST /api/products` | JWT (`Verified`) | `CreateProductRequest(Title, Description, Price, Stock, CategoryId, CampusId, Status)` | `201 Created<ProductDetailResponse>`, `400`, `403` |
| `PUT /api/products/{id:guid}` | JWT (`Owner`) | `UpdateProductRequest(Title, Description, Price, Stock, CategoryId, CampusId, Status, Version)` | `200 Ok<ProductDetailResponse>`, `403`, `404`, `409` (`xmin`) |
| `DELETE /api/products/{id:guid}` | JWT (`Owner`) | `id` *(lógico `Deleted` si tiene órdenes)* | `204 NoContent`, `403`, `404` |
| `POST /api/products/{id:guid}/presigned-upload` | JWT (`Owner`, *Rate Limited*) | `PresignedUploadRequest(ContentType, FileSizeBytes)` | `200 Ok<PresignedUploadResponse(UploadUrl, R2ObjectKey, PublicUrl, ExpiresAt)>`, `400`, `403`, `409`, `429` |
| `POST /api/products/{id:guid}/images` | JWT (`Owner`) | `ConfirmProductImageRequest(R2ObjectKey, PublicUrl, IsPrimary, SortOrder)` *(valida `HeadObject` en R2)* | `201 Created<ProductImageResponse>`, `400`, `409` |
| `GET /api/favorites` | JWT | `?page=1&pageSize=20` | `200 Ok<PagedResponse<ProductListItemResponse>>` |
| `PUT /api/favorites/{productId:guid}` | JWT | `productId` | `204 NoContent`, `404` |
| `DELETE /api/favorites/{productId:guid}` | JWT | `productId` | `204 NoContent` |

### 2.4 `Features/Cart/` y `Features/SellerAvailabilities/`
| Endpoint | Auth | Request / Query | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `GET /api/cart` | JWT | — | `200 Ok<CartResponse>` *(ítems agrupados con `SellerId`, `CampusId`, `CurrentPrice`, `CurrentStock`, `IsAvailable`)* |
| `PUT /api/cart/items/{productId:guid}` | JWT | `UpsertCartItemRequest(Quantity)` | `200 Ok<CartResponse>`, `400`, `404` |
| `DELETE /api/cart/items/{productId:guid}` | JWT | `productId` | `204 NoContent` |
| `GET /api/sellers/{sellerId:guid}/availabilities` | Anónimo | `?campusId=` | `200 Ok<IReadOnlyList<SellerAvailabilityResponse>>` |
| `PUT /api/seller-availabilities` | JWT (`Verified`) | `UpsertSellerAvailabilityRequest(CampusId, DayOfWeek, StartTime, EndTime, IsActive)` | `200 Ok<SellerAvailabilityResponse>`, `400`, `409` (`23P01`) |

### 2.5 `Features/Orders/` y `Features/Appointments/`
| Endpoint | Auth | Request / Query | Response (`TypedResults`) |
| :--- | :--- | :--- | :--- |
| `POST /api/orders` | JWT (`Verified`) | `CreateOrderRequest(SellerId, CampusId, MeetingPointId, StartsAt, EndsAt, PaymentMethod)` | `201 Created<OrderDetailResponse>`, `400`, `403` (bloqueado), `409` (stock/`xmin`/no activo) |
| `GET /api/orders` | JWT | `?role=buyer\|seller&status=&page=1&pageSize=20` | `200 Ok<PagedResponse<OrderSummaryResponse>>` |
| `GET /api/orders/{id:guid}` | JWT (`Buyer\|Seller`) | `id` *(descifra `otp_ciphertext` solo si `currentUserId == buyer_id`)* | `200 Ok<OrderDetailResponse>`, `403`, `404` |
| `POST /api/appointments/{id:guid}/confirm` | JWT (`Seller`) | `ConfirmAppointmentRequest(Version)` | `200 Ok<AppointmentResponse>`, `403`, `404`, `409` (`23P01` / `xmin`) |
| `POST /api/appointments/{id:guid}/complete` | JWT (`Seller`, *Rate Limited*) | `CompleteAppointmentOtpRequest(OtpQrCode, Version)` *(valida contra `otp_hash`)* | `200 Ok<AppointmentResponse>`, `400`, `403`, `409`, `429` |
| `POST /api/appointments/{id:guid}/no-show` | JWT (`Seller`) | `ReportNoShowRequest(Reason?, Version)` | `200 Ok<AppointmentResponse>`, `403`, `409` |

### 2.6 Infraestructura
| Endpoint | Auth | Propósito | Response |
| :--- | :--- | :--- | :--- |
| `GET /healthz` | Anónimo | Liveness check en memoria (sin I/O externo) para Render y monitores cada 12 min. | `200 Ok` (`Healthy`) |
| `GET /readyz` | Anónimo | Readiness check verificando PostgreSQL Pooler (`SELECT 1`) + Upstash Redis (`PING`) con timeout de 2 s. | `200 Ok` (`Healthy`) / `503` |
| `GET /openapi/v1.json` | Anónimo (Dev/Staging) | Especificación OpenAPI nativa de .NET 10. | `200 Ok` (JSON) |

### 2.7 Tiempo Real `[Diferido a Fase 2 — NO implementar en MVP]`
> Ver arquitectura completa, topología BFF + WebSocket y presupuesto de memoria en [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md).

| Endpoint / Hub | Auth | Propósito | Contrato / Eventos |
| :--- | :--- | :--- | :--- |
| `POST /api/realtime/negotiate-token` | JWT (vía BFF) | Emite ticket opaco de un solo uso en Upstash Redis (`TTL 45 s`) para handshake WebSocket sin exponer JWT en *query string*. | `200 Ok<NegotiateRealtimeResponse(Ticket, HubUrl, ExpiresAt)>`, `401` |
| `WSS /hubs/qhatu` | Ticket efímero (`accessTokenFactory`) | SignalR Hub con `Microsoft.AspNetCore.SignalR.StackExchangeRedis` (grupos `user:{univ}:{userId}` y `product:{univ}:{productId}`). | Eventos servidor → cliente: `OrderCreated`, `AppointmentStatusChanged`, `ProductAvailabilityChanged` |

---

## 3. Diagramas de Secuencia de Flujos Críticos

### 3.1 Subida Directa de Imágenes a Cloudflare R2
```mermaid
sequenceDiagram
    actor Seller as Vendedor (Next.js)
    participant API as Qhatu.Api (.NET 10)
    participant DB as PostgreSQL 17
    participant R2 as Cloudflare R2

    Seller->>API: POST /api/products/{id}/presigned-upload (ContentType, FileSizeBytes)
    API->>DB: Verifica owner, < 5 imágenes y RLS
    API-->>Seller: 200 OK (uploadUrl, r2ObjectKey, publicUrl)
    Note over Seller,R2: Directo del navegador a R2 (no pasa por Next.js BFF ni Render)
    Seller->>R2: PUT uploadUrl (binario imagen <= 5 MB)
    R2-->>Seller: 200 OK
    Seller->>API: POST /api/products/{id}/images (r2ObjectKey, isPrimary, sortOrder)
    API->>DB: INSERT INTO product_images
    API-->>Seller: 201 Created
```

### 3.2 Checkout Single-Seller y Descuento Atómico
```mermaid
sequenceDiagram
    actor Buyer as Comprador (Next.js)
    participant API as Qhatu.Api (.NET 10)
    participant DB as PG17 (RLS + Transacción)

    Buyer->>API: POST /api/orders (sellerId, campusId, meetingPointId, startsAt, endsAt, paymentMethod)
    API->>DB: BEGIN + set_config(university_id) + statement_timeout=5s
    API->>DB: Valida email_verified, blocked_until y seller_availabilities
    API->>DB: UPDATE products SET stock = stock - qty WHERE stock >= qty (ordenado por product_id)
    alt Stock insuficiente (rowsAffected == 0)
        DB-->>API: ROLLBACK
        API-->>Buyer: 409 Conflict (ProblemDetails)
    else Stock descontado
        API->>DB: INSERT orders + order_items + order_status_history + appointments
        API->>DB: DELETE cart_items comprados + COMMIT
        API-->>Buyer: 201 Created (OrderDetailResponse + Appointment)
    end
```
