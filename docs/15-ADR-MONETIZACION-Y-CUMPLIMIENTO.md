# 15 — ADR-BIZ-01: Estrategia de Monetización Ética, Unit Economics y Cumplimiento Legal-Tributario (Perú)

> Documento de decisión arquitectónica, financiera y regulatoria (Diátaxis: *Explanation* + *Reference* + *ADR*). Define cómo **Qhatu** financia y escala su operación manteniendo **0% de comisión P2P** para el estudiante común, cumpliendo el marco legal y tributario peruano (**Código Civil**, **SUNAT**, **INDECOPI** y **Ley N.° 29733**).

---

## Metadatos del ADR

- **ID:** `ADR-BIZ-01`
- **Estado:** `Accepted`
- **Fecha:** `2026-12-09`
- **Autores:** Estrategia de Producto, Finanzas & Cumplimiento Legal — Qhatu
- **Relacionado con:** [01-VISION-NEGOCIO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/01-VISION-NEGOCIO.md), [10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/10-SEGURIDAD-CRIPTOGRAFIA-Y-CUMPLIMIENTO.md), [13-ADR-PASARELA-PAGOS-FASE2.md](file:///home/ijosueeh/Documentos/Proyectos/qhatu/docs/13-ADR-PASARELA-PAGOS-FASE2.md)

---

## Contexto

Qhatu opera como un marketplace universitario hiperlocal *Zero-Delivery* en Perú con tickets promedio entre **S/ 5 y S/ 25** y pago directo contra revisión (`Yape`, `Plin`, `Cash`) en puntos públicos del campus (`MeetingPoint`).

Si se introdujera una comisión porcentual sobre transacciones P2P básicas entre estudiantes, el margen del vendedor caería por debajo de cero o lo expulsaría de regreso a grupos gratuitos de WhatsApp/Facebook Marketplace, destruyendo la liquidez por sede. Al mismo tiempo, Qhatu debe cubrir costos fijos/variables de infraestructura (Next.js en Vercel, .NET 10 API en Render, PostgreSQL 17, Upstash Redis, Cloudflare R2, Resend y dominio `.pe`) y operar dentro del marco jurídico peruano.

---

## Decisión

Adoptar una estrategia de **Monetización Periférica sin Fricción P2P**, respaldada por las siguientes reglas vinculantes:

1. **Garantía 0% P2P:** Publicar bienes personales usados/académicos dentro del límite orgánico, coordinar citas en `MeetingPoint` y cobrar por Yape/Plin/Efectivo contra entrega tendrá siempre **0% de comisión**.
2. **Fuentes de ingreso aprobadas (activación progresiva post-masa crítica):**
   - **Alianzas B2B Locales (`Campus Sponsors`):** Espacios patrocinados geolocalizados por sede (librerías técnicas, fotocopiadoras, academias, cafés), S/ 150 – S/ 400/mes por sede.
   - **Emprendimientos Estudiantiles (`Qhatu Tienda`):** Suscripción mensual opcional (S/ 19.90 – S/ 29.90/mes) para vendedores recurrentes con catálogo ampliado, variantes y analítica por sede.
   - **Visibilidad Opcional (`Boosts Transparentes`):** Micro-pagos (S/ 2 – S/ 5) etiquetados explícitamente como `"Destacado"` sin degradar ni ocultar publicaciones orgánicas.
   - **Fase 2 Opcional (`ADR-PAY-01`):** Pago con tarjeta vía Culqi/Stripe **exclusivamente opcional** para tickets altos o reserva garantizada, respetando estrictamente `paymentId`, `requestId` y ledger ACID en PostgreSQL.
3. **Prácticas prohibidas (Lista Negra):**
   - Dark patterns o comisiones sorpresa en el checkout/cita.
   - Bloqueo artificial de chats, citas o puntos de encuentro.
   - Shadow-banning de publicaciones orgánicas gratuitas.
   - Venta o cesión de correos `.edu` o datos personales estudiantiles a terceros.
   - Captación o retención de fondos tipo *wallet* sin pasarela regulada.

---

## Consecuencias y Reglas Operativas

### 1. Gate Metrics antes de monetizar una sede
No se activarán cobros a estudiantes (`Qhatu Tienda`, `Boosts`) en una sede hasta validar en PostgreSQL:
- **Oferta activa:** >= 80–120 productos activos de >= 25 vendedores distintos.
- **Tasa de citas completadas (*Fulfillment Rate*):** >= 70%.
- **Tiempo a primera cita:** mediana < 72 horas desde publicación.
- **Recurrencia de vendedores:** >= 15% con >= 3 órdenes completadas en 30 días.
- **Tasa de *No-Show*:** < 10%.

### 2. Break-Even por Sede
- **Costo mínimo etapa tracción (1 sede):** ~USD $10–$29/mes (~S/ 38 – S/ 110/mes). Cubierto con **1 alianza B2B** (S/ 150/mes) o **6 tiendas estudiantiles** (S/ 19.90/mes).
- **Costo escala temprana (1–3 sedes):** ~USD $97–$105/mes (~S/ 365 – S/ 395/mes). Cubierto holgadamente con un mix por sede madura de **2 alianzas B2B + 8 tiendas estudiantiles + 20 boosts semanales** (~S/ 799/mes).

### 3. Cumplimiento Legal y Tributario (Perú)
- **Rol Jurídico (Código Civil Art. 1529):** Qhatu es un **intermediario tecnológico / plataforma de clasificados verificados**, no vendedor directo, depositario ni transportista. La compraventa se perfecciona presencialmente entre pares tras la inspección física del bien.
- **Tributación (SUNAT):**
  - El estudiante que vende bienes personales usados ocasionalmente no genera renta empresarial ni IGV.
  - Al iniciar cobros propios (auspicios B2B con Factura, suscripciones/boosts con Boleta Electrónica), Qhatu formalizará RUC bajo **Régimen MYPE Tributario (RMT)** (evitando Nuevo RUS porque impide emitir facturas a empresas B2B) e integrará emisión electrónica (SEE-SOL inicial → OSE/PSE al escalar).
- **Protección al Consumidor (INDECOPI):** Transparencia total de precios en Soles (IGV incluido) y habilitación obligatoria del **Libro de Reclamaciones Virtual** (D.S. N.° 011-2011-PCM, plazo de respuesta 15 días hábiles) antes de procesar cualquier cobro comercial a consumidores finales.
- **Datos Personales (Ley N.° 29733):** Consentimiento informado (`acceptPrivacyPolicy`, `terms_version = "1.0"`), declaración de flujo transfronterizo hacia proveedores cloud en US-East, derechos ARCO implementados (`GET /api/account/export`, `PATCH /api/account/profile`, `DELETE /api/account` con anonimización irreversible), stripping de EXIF en cliente y futura purga asíncrona de objetos en Cloudflare R2 asociados a cuentas eliminadas.
