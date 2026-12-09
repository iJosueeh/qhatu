-- ============================================================================
-- Qhatu — Seed Inicial UTP (MVP Fase 1) + Rol Runtime qhatu_app
-- Idempotente: seguro para re-ejecutar en desarrollo local y staging.
-- ============================================================================

BEGIN;

-- 1. Rol runtime de mínimo privilegio (solo si no existe — entorno local)
DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'qhatu_app') THEN
        CREATE ROLE qhatu_app WITH LOGIN PASSWORD 'qhatu_dev_pass' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
    END IF;
END
$$;

GRANT USAGE ON SCHEMA public TO qhatu_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO qhatu_app;
REVOKE UPDATE, DELETE ON security_audit_logs FROM qhatu_app;

-- 2. Universidad Tecnológica del Perú (UTP) — Único tenant activo en MVP
INSERT INTO universities (id, name, acronym, allowed_domains, is_active)
VALUES (
    '01930000-0000-7000-8000-000000000001',
    'Universidad Tecnológica del Perú',
    'UTP',
    '["utp.edu.pe"]'::jsonb,
    true
)
ON CONFLICT (id) DO NOTHING;

-- Contexto RLS obligatorio para insertar en campuses y meeting_points
SELECT set_config('app.current_university_id', '01930000-0000-7000-8000-000000000001', true);

-- 3. Sedes UTP (Lima Centro, Lima Norte, Arequipa)
INSERT INTO campuses (id, university_id, name, address, is_active)
VALUES
    ('01930000-0000-7000-8100-000000000001', '01930000-0000-7000-8000-000000000001', 'Lima Centro', 'Av. Arequipa 265, Cercado de Lima', true),
    ('01930000-0000-7000-8100-000000000002', '01930000-0000-7000-8000-000000000001', 'Lima Norte', 'Av. Alfredo Mendiola 6377, Los Olivos', true),
    ('01930000-0000-7000-8100-000000000003', '01930000-0000-7000-8000-000000000001', 'Arequipa', 'Av. Tacna y Arica 160, Arequipa', true)
ON CONFLICT (id) DO NOTHING;

-- 4. Puntos de Encuentro Seguros dentro de Campus
INSERT INTO meeting_points (id, university_id, campus_id, code, name, reference, is_active)
VALUES
    ('01930000-0000-7000-8200-000000000001', '01930000-0000-7000-8000-000000000001', '01930000-0000-7000-8100-000000000001', 'LC-BIB', 'Biblioteca Central — Piso 1', 'Frente al módulo de atención, Torre Arequipa', true),
    ('01930000-0000-7000-8200-000000000002', '01930000-0000-7000-8000-000000000001', '01930000-0000-7000-8100-000000000001', 'LC-PAT', 'Patio Principal Torre Petit Thouars', 'Junto a las mesas de estudio del primer nivel', true),
    ('01930000-0000-7000-8200-000000000003', '01930000-0000-7000-8000-000000000001', '01930000-0000-7000-8100-000000000002', 'LN-CAF', 'Cafetería Central — Piso 1', 'Zona de mesas frente al ingreso principal', true),
    ('01930000-0000-7000-8200-000000000004', '01930000-0000-7000-8000-000000000001', '01930000-0000-7000-8100-000000000002', 'LN-BIB', 'Biblioteca Lima Norte', 'Ingreso principal del pabellón B', true),
    ('01930000-0000-7000-8200-000000000005', '01930000-0000-7000-8000-000000000001', '01930000-0000-7000-8100-000000000003', 'AQ-HAL', 'Hall Principal Sede Arequipa', 'Recepción del pabellón central', true)
ON CONFLICT (id) DO NOTHING;

-- 5. Categorías del Ecosistema Mixto (Product, Academic, Service)
INSERT INTO categories (id, name, slug, type)
VALUES
    ('01930000-0000-7000-8300-000000000001', 'Electrónica y Componentes', 'electronica-y-componentes', 'Product'),
    ('01930000-0000-7000-8300-000000000002', 'Snacks y Bebidas', 'snacks-y-bebidas', 'Product'),
    ('01930000-0000-7000-8300-000000000003', 'Accesorios y Tecnología', 'accesorios-y-tecnologia', 'Product'),
    ('01930000-0000-7000-8300-000000000004', 'Guías y Libros', 'guias-y-libros', 'Academic'),
    ('01930000-0000-7000-8300-000000000005', 'Materiales de Laboratorio', 'materiales-de-laboratorio', 'Academic'),
    ('01930000-0000-7000-8300-000000000006', 'Asesorías y Tutorías', 'asesorias-y-tutorias', 'Service')
ON CONFLICT (id) DO NOTHING;

COMMIT;
