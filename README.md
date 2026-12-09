# Qhatu

**Plataforma P2P hiperlocal de comercio universitario "Zero-Delivery".**  
Modernización y rebranding integral del sistema legado `utp-market-2.0`.

> **Qhatu** (del quechua *"mercado"*) centraliza bienes físicos, materiales académicos y servicios estudiantiles dentro de un círculo de confianza verificado por correo institucional, automatizando la coordinación de entregas presenciales en campus mediante citas por sede y horarios entre clases.

---

## Propósito y Pilares Diferenciadores

El comercio informal universitario en WhatsApp y Facebook Marketplace sufre de fricción logística, desconfianza ante perfiles anónimos, costos de envío inviables frente a tickets bajos (S/ 5 – S/ 25) y dispersión de ofertas académicas. **Qhatu** resuelve esto sobre 4 pilares:

1. **Logística Hiperlocal "Zero-Delivery" (`Campus` + `Appointment`):** Checkout basado en bloques horarios entre clases (`SellerAvailability`) y puntos seguros dentro del campus (`MeetingPoint`), sin costos de envío.
2. **Círculo de Confianza Verificado:** Acceso validado mediante correo institucional (`@utp.edu.pe` en el MVP) y perfil verificado (`StudentProfile` con carrera, campus habitual y reputación real).
3. **Ecosistema Mixto:** Convivencia nativa de productos físicos, guías/materiales de laboratorio, componentes de ingeniería y tutorías entre ciclos.
4. **Asistente IA Contextualizado (Fase 2):** Recomendador académico y de presupuesto por sede (evolución de `GeminiService`).

> **Estrategia Multi-Universidad:** Qhatu está diseñado como una plataforma **Multi-Tenant por Universidad** a nivel nacional, pero la **Fase 1 (MVP)** opera exclusivamente con la **UTP (`@utp.edu.pe`)** para concentrar liquidez inicial (15–20 vendedores semilla, 60–80 productos activos día 1) y validar el modelo en campus reales.

---

## Stack Tecnológico e Infraestructura

| Componente | Tecnología | Justificación Principal |
| :--- | :--- | :--- |
| **Backend API** | **.NET 10 (Minimal APIs, JIT estándar)** | ~70–120 MB RAM en reposo (`aspnet:10.0-noble-chiseled`), alta concurrencia en Kestrel, compatibilidad total con EF Core. Patrón **REPR / Vertical Slice** (`IEndpoint`). |
| **Frontend Web** | **Next.js (App Router) + TypeScript + Tailwind CSS** | Renderizado híbrido (SSR para SEO en catálogo público y SPA fluida para carrito/citas). Desplegado en **Vercel**. |
| **Base de Datos** | **PostgreSQL (Neon / Supabase)** | Relacional ACID, concurrencia optimista nativa con `xmin`, búsqueda GIN (`pg_trgm`/`tsvector`) y conexión obligatoria vía Pooler (`PgBouncer`/`Supavisor`). |
| **Caché & Tokens** | **Upstash Redis** | Caché serverless de catálogo y almacenamiento de Refresh Tokens con rotación. |
| **Storage Media** | **Cloudflare R2** | 10 GB gratuitos sin costo de *egress*. Subida directa desde cliente vía **Presigned URLs**. |
| **Región Cloud** | **US-East (Virginia / Ohio)** | Render, Neon/Supabase y Upstash aprovisionados en US-East para minimizar latencia hacia Lima, Perú. |

---

## Estructura del Repositorio

```text
qhatu/
├── GEMINI.md                               # Reglas permanentes y arquitectura para agentes CLI
├── README.md                               # Presentación ejecutiva y guía de inicio
├── docs/
│   ├── 01-VISION-NEGOCIO.md                # Problemática, pilares, naming y alcance MVP vs Fase 2
│   ├── 02-ARQUITECTURA.md                  # Diagnóstico legado, stack, REPR/IEndpoint, ADRs y cloud
│   ├── 03-CUELLOS-BOTELLA-Y-BLINDAJE.md    # Riesgos técnicos/negocio y reglas defensivas obligatorias
│   ├── 04-DOMINIO-Y-MODELO-DATOS.md        # Modelo relacional PostgreSQL 17, índices y máquinas de estado
│   ├── 05-REQUERIMIENTOS-Y-CASOS-DE-USO.md # Actores, RF, RNF, Casos de Uso y máquinas de estado Order/Product
│   ├── 06-CONTRATOS-API.md                 # Contratos REST REPR, DTOs sealed record y RFC 9457
│   ├── 07-DISENO-UI-UX-Y-FLUJOS.md         # Mapa de rutas Next.js, BFF Proxy, SSR vs Client y UX móvil
│   ├── 08-ESTRATEGIA-DE-PRUEBAS.md         # Pirámide de pruebas, integración PG17/RLS y E2E Playwright
│   ├── 09-GUIA-DESARROLLO-LOCAL.md         # Guía local Podman PG17, Redis, Seed UTP y arranque
│   ├── 10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md # ISO 27001, OWASP ASVS/API Top 10, Ley 29733 y KMS
│   ├── 11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md # Telemetría <=120MB, RFC 9457, validaciones y matriz NuGet
│   └── sql/
│       ├── 001_schema_qhatu.sql            # DDL ejecutable PostgreSQL 17 (RLS, índices, constraints)
│       └── 002_seed_utp.sql                # Seed idempotente UTP + rol runtime qhatu_app
├── backend/
│   ├── Qhatu.sln
│   ├── Directory.Build.props               # net10.0, Nullable, TreatWarningsAsErrors, GenerateDocumentationFile
│   ├── Qhatu.Api/
│   │   ├── Program.cs                      # Composición declarativa (<= 45 líneas)
│   │   ├── Extensions/                     # Database, Auth, JsonAndValidation, RateLimiting, Observability, HealthChecks, OpenApi
│   │   ├── Options/                        # Opciones tipadas con ValidateOnStart()
│   │   ├── Common/                         # IEndpoint.cs, EndpointExtensions.cs, PagedResponse.cs
│   │   ├── Middleware/                     # CorrelationIdMiddleware.cs, GlobalExceptionHandler.cs (RFC 9457)
│   │   ├── Domain/                         # Enums/, ValueObjects/, Exceptions/, Entities/ (Identity, Tenancy, Catalog, Ordering)
│   │   ├── Features/                       # Auth, Account, Universities, Campuses, MeetingPoints, Categories, Products, Favorites, Cart, SellerAvailabilities, Orders, Appointments
│   │   └── Infrastructure/                 # Data/, Caching/, Storage/, Email/, Security/, Observability/
│   └── Qhatu.Tests/                        # Fixtures/, Unit/, Integration/, Security/
└── frontend/
    └── qhatu-web/                          # Next.js App Router + TypeScript + Tailwind CSS
```

---

## Documentación Fundacional

| Documento | Propósito (Diátaxis) | Contenido Principal |
| :--- | :--- | :--- |
| [01-VISION-NEGOCIO.md](docs/01-VISION-NEGOCIO.md) | *Explanation* | Rebranding `utp-market-2.0` -> Qhatu, dolores del estudiante, pilares, estrategia Multi-Universidad y alcance MVP vs Fase 2. |
| [02-ARQUITECTURA.md](docs/02-ARQUITECTURA.md) | *Explanation & ADRs* | Diagnóstico del monolito Java legado, stack .NET 10 + Next.js, patrón REPR (`IEndpoint`), ADRs 001–005 y topología US-East. |
| [03-CUELLOS-BOTELLA-Y-BLINDAJE.md](docs/03-CUELLOS-BOTELLA-Y-BLINDAJE.md) | *Reference & How-to* | Mitigación de cold starts, pooler PostgreSQL, `xmin` en stock/citas, Presigned URLs R2, índices GIN y control de No-Shows. |
| [04-DOMINIO-Y-MODELO-DATOS.md](docs/04-DOMINIO-Y-MODELO-DATOS.md) | *Reference* | Diagrama ER, esquema PostgreSQL 17 completo (`University`, `User`, `StudentProfile`, `Campus`, `Product`, `Order`, `Appointment`, etc.). |
| [05-REQUERIMIENTOS-Y-CASOS-DE-USO.md](docs/05-REQUERIMIENTOS-Y-CASOS-DE-USO.md) | *Reference* | Actores, `RF-01..20`, `RNF-01..10`, Casos de Uso (`CU-01..09`) y máquinas de estado de `Order` y `Product`. |
| [06-CONTRATOS-API.md](docs/06-CONTRATOS-API.md) | *Reference* | Contratos HTTP REPR, `sealed record` DTOs, `TypedResults`, `ProblemDetails` RFC 9457 y diagramas de secuencia. |
| [07-DISENO-UI-UX-Y-FLUJOS.md](docs/07-DISENO-UI-UX-Y-FLUJOS.md) | *Reference & Explanation* | Mapa de rutas Next.js App Router, BFF Proxy `/api/[...path]`, SSR vs Client Components y flujo de citas `America/Lima`. |
| [08-ESTRATEGIA-DE-PRUEBAS.md](docs/08-ESTRATEGIA-DE-PRUEBAS.md) | *How-to & Reference* | Matriz de pruebas de integración PG17 real (RLS, `xmin`, `23P01`, Redis) y suite E2E Playwright. |
| [09-GUIA-DESARROLLO-LOCAL.md](docs/09-GUIA-DESARROLLO-LOCAL.md) | *Tutorial & How-to* | Paso a paso para levantar Podman PG17 + Redis, aplicar DDL/seed UTP, configurar `.env` y ejecutar API/Web. |
| [10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md](docs/10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md) | *Explanation & Reference* | Controles ISO 27001, OWASP ASVS/API Top 10, Ley N.° 29733, Argon2id/AES-GCM y matriz STRIDE. |
| [11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md](docs/11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md) | *Reference & ADRs* | Observabilidad ≤ 120 MB RAM, catálogo RFC 9457, validaciones en 3 capas y matriz NuGet .NET 10. |

---

## Guía de Inicio Rápido (Planificada)

> **Estado actual:** Fase de documentación fundacional completada. Los proyectos `backend/Qhatu.Api` y `frontend/qhatu-web` se inicializarán en la siguiente etapa.

### Prerrequisitos
- **.NET SDK 10.0+**
- **Node.js 22 LTS+** y `npm` / `pnpm`
- **Podman / Docker** (para PostgreSQL 17 y Redis locales o imagen *chiseled*)
- Cuentas cloud en región **US-East**: Neon/Supabase, Upstash Redis, Cloudflare R2, Render y Vercel.

### Variables de Entorno Clave
- **Backend (`Qhatu.Api`):**
  - `ConnectionStrings__DefaultConnection` (URL del Pooler PostgreSQL con `Maximum Pool Size=15`)
  - `Redis__ConnectionString` (Upstash Redis)
  - `R2__AccountId`, `R2__AccessKeyId`, `R2__SecretAccessKey`, `R2__BucketName`, `R2__PublicBaseUrl`
  - `Jwt__SigningKey`, `Jwt__Issuer`, `Jwt__Audience`
- **Frontend (`qhatu-web`):**
  - `API_BASE_URL` (URL interna del backend en Render usada por SSR y el Route Handler Proxy `/api/[...path]`)
  - `NEXT_PUBLIC_API_URL` (ruta relativa `/api` para el cliente o `https://api.qhatu.pe` con dominio raíz compartido)

### Comandos Planificados (Esquema *SQL-First*)
> La fuente de verdad del esquema de base de datos es `docs/sql/001_schema_qhatu.sql` (con `FORCE ROW LEVEL SECURITY`, `pg_trgm` y `EXCLUDE USING gist`). EF Core mapea contra este esquema sin ejecutar `EnsureCreated()` ni migraciones automáticas.

```bash
# Infraestructura local + DDL/Seed UTP
podman compose up -d
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/001_schema_qhatu.sql
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/002_seed_utp.sql

# Backend (.NET 10 Minimal APIs)
cd backend/Qhatu.Api
dotnet restore
dotnet run

# Frontend (Next.js App Router)
cd frontend/qhatu-web
npm install
npm run dev
```

### Skills Recomendados para Desarrollo Posterior
Al iniciar la codificación, puedes descubrir o actualizar skills especializados con `npx skills`:
- `npx skills find ef core` (optimización EF Core / PostgreSQL)
- `npx skills find cloudflare r2` (presigned URLs y almacenamiento)
- `npx skills find nextjs app router` (patrones RSC y BFF proxy)
