## Resumen

<!-- Describe brevemente el cambio y el slice/módulo afectado -->

## Checklist de Arquitectura y Seguridad (`GEMINI.md`)

### Estándares (.NET 10 / Vertical Slice / REPR)
- [ ] **1 archivo = 1 endpoint** bajo `Features/<Module>/Endpoints/` implementando `IEndpoint` (sin Controllers MVC).
- [ ] Endpoints solo manejan transporte HTTP (`TypedResults`, `ProblemDetails` RFC 9457), sin `QhatuDbContext` ni transacciones directas.
- [ ] DTOs declarados como `sealed record` con comentarios XML `<summary>` para OpenAPI.
- [ ] Fechas en `DateTimeOffset` / `timestamptz` (sin `DateTime`) y montos en `decimal` / `numeric(10,2)`.
- [ ] `CancellationToken ct` propagado en handlers, EF Core, Dapper y Redis.

### Blindaje Multi-Tenant y Reglas Defensivas
- [ ] Consultas de lectura usan `.AsNoTracking().Select(...)` y filtran explícitamente por `university_id` / RLS (`qhatu_app`).
- [ ] Sin subida de binarios al backend (solo Presigned URLs a Cloudflare R2).
- [ ] Stock descontado únicamente al confirmar `Order` de forma atómica (`xmin` / condición de stock).

## Verificación
- [ ] `dotnet test backend/Qhatu.sln -c Release` (unitarios + Testcontainers PG17/Redis) en verde.
- [ ] `dotnet list ... package --vulnerable --include-transitive` sin vulnerabilidades.
- [ ] `docker compose -f compose.yaml config --quiet` válido.
