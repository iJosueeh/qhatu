<div align="center">

# Qhatu

**Mercado universitario directo, sin delivery ni envíos**  
*Compra y vende entre estudiantes dentro de tu campus, con citas en puntos públicos y pago contra revisión.*

[![CI](https://github.com/iJosueeh/qhatu/actions/workflows/ci.yml/badge.svg)](https://github.com/iJosueeh/qhatu/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)
![Next.js 15](https://img.shields.io/badge/Next.js-15-000000?logo=nextdotjs&logoColor=white)
![TypeScript](https://img.shields.io/badge/TypeScript-5.8-3178C6?logo=typescript&logoColor=white)
![Tailwind CSS v4](https://img.shields.io/badge/Tailwind_CSS-v4-06B6D4?logo=tailwindcss&logoColor=white)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)

</div>

---

> **Qhatu** (del quechua *"mercado"*) moderniza e integra el ecosistema universitario en un círculo de confianza validado con correo institucional, eliminando costos de envío y coordinación informal en chats sueltos mediante citas por sede y bloques horarios entre clases.

## Propósito y Pilares Diferenciadores

El comercio informal universitario en WhatsApp y Facebook Marketplace sufre de fricción logística, perfiles sin validar y costos de envío inviables frente a tickets bajos (`S/ 5 – S/ 25`). **Qhatu** lo resuelve sobre 4 pilares:

1. **Entregas en persona dentro del campus (`Campus` + `Appointment`):** reservas en bloques horarios entre clases (`SellerAvailability`) y puntos públicos conocidos (`MeetingPoint`), con `S/ 0` de envío.
2. **Círculo de Confianza Verificado:** acceso validado mediante correo institucional (`@utp.edu.pe` en el MVP) y perfil estudiantil verificado (`StudentProfile`).
3. **Ecosistema Mixto:** productos físicos, guías/materiales de laboratorio, componentes de ingeniería y tutorías entre ciclos con `0%` de comisión por venta.
4. **Asistente IA Contextualizado (Fase 2):** recomendador académico y de presupuesto por sede.

> **Estrategia Multi-Universidad:** Qhatu está diseñado como plataforma **Multi-Tenant por Universidad**; la **Fase 1 (MVP)** opera inicialmente con la **UTP (`@utp.edu.pe`)** para concentrar liquidez en campus reales.

---

## Arquitectura del Sistema

```mermaid
flowchart LR
  User["Estudiante (Claro / Oscuro)"] --> Web["Next.js 15 App Router<br/>Tailwind v4 · BFF /api/*"]
  Web --> Api["Qhatu.Api (.NET 10)<br/>REPR Minimal APIs"]
  Api --> Pg["PostgreSQL 17<br/>RLS · xmin · pg_trgm"]
  Api --> Redis["Redis<br/>Caché & Refresh Tokens"]
  Api --> R2["Cloudflare R2<br/>Presigned URLs"]
```

---

## Stack Tecnológico e Infraestructura

| Componente | Tecnología | Justificación Principal |
| :--- | :--- | :--- |
| **Backend API** | **.NET 10 (Minimal APIs)** | ~70–120 MB RAM en reposo (`aspnet:10.0-noble-chiseled`), patrón **REPR / Vertical Slice** (`IEndpoint`) y RFC 9457 `ProblemDetails`. |
| **Frontend Web** | **Next.js 15 + TypeScript + Tailwind v4** | Renderizado híbrido (SSR para catálogo público + SPA para carrito/citas) y sistema de tokens semánticos Claro/Oscuro ([DESIGN.md](frontend/DESIGN.md)). |
| **Base de Datos** | **PostgreSQL 17 (Neon / Supabase)** | Relacional ACID, concurrencia optimista nativa con `xmin`, búsqueda GIN (`pg_trgm`/`tsvector`) y conexión vía Pooler. |
| **Caché & Tokens** | **Redis (Upstash)** | Caché de catálogo, rate limiting y rotación segura de Refresh Tokens. |
| **Storage Media** | **Cloudflare R2** | 10 GB sin costo de *egress*; subida directa desde cliente con **Presigned URLs**. |
| **Región Cloud** | **US-East (Virginia / Ohio)** | Render, Neon/Supabase y Upstash en US-East para minimizar latencia hacia Lima, Perú. |

---

## Estructura del Repositorio

```text
qhatu/
├── .github/workflows/ci.yml                # CI paralelo: Backend (.NET 10), Frontend (Next.js 15) y Docker
├── compose.yaml                            # Stack local: PostgreSQL 17, Redis, Mailpit
├── render.yaml                             # Blueprint de despliegue para Render
├── docs/                                   # Documentación Diátaxis (01–16) y DDL SQL-First (docs/sql/)
├── backend/
│   ├── Qhatu.sln
│   ├── Directory.Build.props               # net10.0, Nullable, TreatWarningsAsErrors
│   ├── Qhatu.Api/                          # Minimal APIs REPR, Domain/, Features/, Infrastructure/
│   └── Qhatu.Tests/                        # Unit, Integration (Testcontainers PG17/Redis) & Security
└── frontend/
    ├── DESIGN.md                           # Guía oficial de tokens semánticos Claro/Oscuro y contraste
    ├── package.json                        # Next.js 15, React 19, Tailwind CSS v4, Radix UI
    └── src/
        ├── app/                            # App Router: /, /explorar, /products/[id], /cart, /orders, /seller/*
        ├── components/                     # catalog/, layout/, ui/, cart/, orders/, seller/
        ├── hooks/                          # Sincronización en tiempo real
        └── lib/                            # API client/server, store, utilidades
```

---

## Guía de Inicio Rápido

### Prerrequisitos
- **.NET SDK 10.0+**
- **Node.js 22 LTS+** y `npm`
- **Podman / Docker** (para PostgreSQL 17, Redis y Testcontainers)

### 1. Infraestructura y Base de Datos
```bash
docker compose up -d
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/001_schema_qhatu.sql
psql "postgresql://postgres:postgres@localhost:5432/qhatu_db" -f docs/sql/002_seed_utp.sql
```

### 2. Backend (.NET 10 + Scalar UI)
```bash
cd backend
dotnet restore Qhatu.sln
dotnet test Qhatu.sln --no-restore
dotnet run --project Qhatu.Api
# OpenAPI / Scalar UI disponible en /scalar/v1 (Development)
```

### 3. Frontend (Next.js 15)
```bash
cd frontend
npm ci
npm run dev
# Checks de calidad: npm run typecheck && npm run lint && npm run build
```

---

## Documentación del Proyecto

| Documento | Propósito (Diátaxis) | Contenido Principal |
| :--- | :--- | :--- |
| [01-VISION-NEGOCIO.md](docs/01-VISION-NEGOCIO.md) | *Explanation* | Naming Qhatu, pilares del producto, estrategia Multi-Universidad y alcance MVP vs Fase 2. |
| [02-ARQUITECTURA.md](docs/02-ARQUITECTURA.md) | *Explanation & ADRs* | Stack .NET 10 + Next.js, patrón REPR (`IEndpoint`), ADRs 001–005 y topología US-East. |
| [03-CUELLOS-BOTELLA-Y-BLINDAJE.md](docs/03-CUELLOS-BOTELLA-Y-BLINDAJE.md) | *Reference & How-to* | Pooler PostgreSQL, `xmin` en stock/citas, Presigned URLs R2, índices GIN y control de No-Shows. |
| [04-DOMINIO-Y-MODELO-DATOS.md](docs/04-DOMINIO-Y-MODELO-DATOS.md) | *Reference* | Diagrama ER y esquema PostgreSQL 17 completo. |
| [05-REQUERIMIENTOS-Y-CASOS-DE-USO.md](docs/05-REQUERIMIENTOS-Y-CASOS-DE-USO.md) | *Reference* | Actores, `RF-01..20`, `RNF-01..10`, Casos de Uso y máquinas de estado. |
| [06-CONTRATOS-API.md](docs/06-CONTRATOS-API.md) | *Reference* | Contratos HTTP REPR, `sealed record` DTOs y `ProblemDetails` RFC 9457. |
| [07-DISENO-UI-UX-Y-FLUJOS.md](docs/07-DISENO-UI-UX-Y-FLUJOS.md) | *Reference & Explanation* | Mapa de rutas Next.js App Router, BFF Proxy `/api/[...path]` y UX móvil. |
| [08-ESTRATEGIA-DE-PRUEBAS.md](docs/08-ESTRATEGIA-DE-PRUEBAS.md) | *How-to & Reference* | Pruebas de integración PG17/Redis (Testcontainers) y estrategia E2E. |
| [09-GUIA-DESARROLLO-LOCAL.md](docs/09-GUIA-DESARROLLO-LOCAL.md) | *Tutorial & How-to* | Paso a paso para levantar PostgreSQL 17, Redis, Mailpit, API y Frontend. |
| [10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md](docs/10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md) | *Explanation & Reference* | ISO 27001, OWASP ASVS/API Top 10, Ley N.° 29733 y Argon2id/AES-GCM. |
| [11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md](docs/11-OBSERVABILIDAD-ERRORES-Y-DEPENDENCIAS.md) | *Reference & ADRs* | Observabilidad ≤ 120 MB RAM, catálogo RFC 9457 y matriz NuGet .NET 10. |
| [12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md](docs/12-TIEMPO-REAL-Y-FLUJO-DE-DATOS.md) | *Reference* | Sincronización en tiempo real y flujo de eventos entre pestañas. |
| [14-FRONTEND-DATA-FLOW-Y-CACHE.md](docs/14-FRONTEND-DATA-FLOW-Y-CACHE.md) | *Reference* | Caché de datos en Next.js App Router y revalidación. |
| [15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md](docs/15-ADR-MONETIZACION-Y-CUMPLIMIENTO.md) | *ADR* | Modelo de monetización con 0% comisión entre estudiantes y cumplimiento tributario. |
| [16-ADR-SUSCRIPCION-QHATU-TIENDA.md](docs/16-ADR-SUSCRIPCION-QHATU-TIENDA.md) | *ADR* | Arquitectura de planes `Estudiante`, `Qhatu Tienda` y `Campus Pro`. |
| [frontend/DESIGN.md](frontend/DESIGN.md) | *Reference* | Sistema de tokens semánticos Claro/Oscuro, contraste WCAG y componentes UI. |
