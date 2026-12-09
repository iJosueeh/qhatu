# 09 — Guía de Desarrollo Local (Podman PG17 + .NET 10 + Next.js)

> Guía práctica de entorno local (Diátaxis: *Tutorial / How-to*). Permite levantar la infraestructura completa de **Qhatu** en tu máquina Linux antes y durante las fases de desarrollo A–F.

---

## 1. Prerrequisitos

- **Podman** (y `podman-compose` o `podman compose`) para PostgreSQL 17 y Redis 7.
- **.NET SDK 10.0+** (`dotnet --version`).
- **Node.js 22 LTS+** y `npm` (`node -v`).
- **Cliente PostgreSQL** (`psql`) para ejecutar DDL y seeds manualmente o verificar RLS.

---

## 2. Paso 1: Levantar PostgreSQL 17 y Redis 7 (Fase A)

En la raíz del repositorio (`compose.yaml`, a crear en Fase A):
- **PostgreSQL 17** (`postgres:17-alpine`) expuesto en `localhost:5432` con base `qhatu_db`.
- **Redis 7** (`redis:7-alpine`) expuesto en `localhost:6379` (emula Upstash Redis en local).

```bash
podman compose up -d
podman ps
```

---

## 3. Paso 2: Aplicar Esquema SQL y Seed UTP

Ejecuta el esquema DDL y el seed inicial de UTP (creación del rol `qhatu_app` sin `BYPASSRLS`, universidad UTP activa, sedes Lima Centro/Lima Norte/Arequipa, `meeting_points` y `categories`):

```bash
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/001_schema_qhatu.sql
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/002_seed_utp.sql
```

### Verificación Rápida de RLS en `psql`
Conéctate como el rol de aplicación `qhatu_app` (sin `SUPERUSER` ni `BYPASSRLS`) y verifica que sin variable de sesión no devuelve datos:
```sql
-- Debe retornar 0 filas (RLS activo)
SELECT count(*) FROM campuses;

-- Dentro de transacción con tenant UTP, debe retornar las sedes de UTP
BEGIN;
SELECT set_config('app.current_university_id', '<UTP_UUID>', true);
SELECT id, name FROM campuses;
COMMIT;
```

---

## 4. Paso 3: Configurar Variables de Entorno

### Backend (`backend/Qhatu.Api/appsettings.Development.json` o `dotnet user-secrets`)
- `ConnectionStrings__DefaultConnection`: `Host=localhost;Port=5432;Database=qhatu_db;Username=qhatu_app;Password=...;Maximum Pool Size=15;Max Auto Prepare=0;`
- `Redis__ConnectionString`: `localhost:6379`
- `Jwt__SigningKey`: clave HMAC >= 32 bytes para desarrollo.
- `Jwt__Issuer`: `https://qhatu.local` | `Jwt__Audience`: `qhatu-web`
- `Email__Provider`: `Console` (o `Mailpit` en local) y `Resend` (`Email__ResendApiKey`) en staging/producción.
- `R2__AccountId`, `R2__AccessKeyId`, `R2__SecretAccessKey`, `R2__BucketName`, `R2__PublicBaseUrl`: credenciales de bucket de desarrollo en Cloudflare R2.
- `OTEL_EXPORTER_OTLP_ENDPOINT` *(opcional)*: endpoint OTLP/HTTP (ej. `http://localhost:4318` para Aspire Dashboard o Jaeger local); si se omite, no se exportan trazas/métricas externas.

### Frontend (`frontend/qhatu-web/.env.local`)
- `API_BASE_URL=http://localhost:5000` (usado por SSR y por `/api/[...path]/route.ts`)
- `NEXT_PUBLIC_API_URL=/api`

---

## 5. Paso 4: Ejecutar Backend, Frontend y Pruebas

```bash
# Terminal 1: Backend (.NET 10 Minimal APIs)
cd backend/Qhatu.Api
dotnet watch run

# Terminal 2: Frontend (Next.js App Router)
cd frontend/qhatu-web
npm install
npm run dev

# Terminal 3: Pruebas de Integración y E2E
dotnet test
cd frontend/qhatu-web && npx playwright test
# Auditoría SCA de dependencias NuGet (obligatoria antes de PR)
dotnet list backend/Qhatu.Api/Qhatu.Api.csproj package --vulnerable --include-transitive
```

- **OpenAPI local:** `http://localhost:5000/openapi/v1.json` (y UI **Scalar** en `http://localhost:5000/scalar/v1`)
- **Liveness / Readiness:** `http://localhost:5000/healthz` y `http://localhost:5000/readyz`
- **Frontend:** `http://localhost:3000`
