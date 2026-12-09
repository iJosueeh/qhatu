# 01 — Visión de Negocio y Alcance del Producto

> Documento fundacional de producto (Diátaxis: *Explanation*). Define la identidad, problemática, propuesta de valor, estrategia Multi-Universidad y fronteras estrictas entre el MVP y la Fase 2.

---

## 1. Rebranding y Estrategia de Naming: De `utp-market-2.0` a **Qhatu**

El proyecto nace como la modernización integral del sistema legado `utp-market-2.0`. Para viabilizar su lanzamiento comercial, operativo y legal, se adopta la marca **Qhatu** (del quechua *"mercado"*).

### Justificación del Rebranding
1. **Propiedad Intelectual y Marcas Registradas:** Evitar el uso no autorizado de siglas o marcas registradas institucionales en el nombre comercial, dominio web, repositorios públicos y tiendas de aplicaciones.
2. **Cumplimiento en Pasarelas de Pago y Bancos:** Las pasarelas de pago (Culqi, Stripe, Niubiz) y proveedores cloud bloquean o rechazan comercios que aparentan afiliación oficial o representación legal de una universidad sin autorización societaria.
3. **Identidad Propia Escalable:** *Qhatu* evoca intercambio comunitario cercano en el contexto peruano y habilita una arquitectura **Multi-Tenant por Universidad** preparada para escalar a nivel nacional en fases posteriores.

### Enfoque Multi-Universidad vs. Lanzamiento Focalizado (MVP)
- **Visión Nacional (Arquitectura Multi-Tenant):** El modelo de datos y la capa de autenticación soportan múltiples universidades mediante la entidad `University` (`allowed_domains`, `Campus`, aislamiento de catálogo con RLS).
- **Ejecución Fase 1 (MVP Exclusivo UTP):** Para concentrar liquidez en un solo ecosistema y validar el modelo *Zero-Delivery* en un campus real sin dispersar oferta y demanda, la **Fase 1 opera exclusivamente con la Universidad Tecnológica del Perú (`@utp.edu.pe`)**, exigiendo verificación real de correo institucional.

---

## 2. Problemática Real (Dolores del Estudiante)

Actualmente, el comercio entre estudiantes universitarios ocurre de manera informal en grupos de WhatsApp, Telegram o Facebook Marketplace, generando cuatro fricciones críticas:

1. **Fricción Logística y Pérdida de Tiempo:** Coordinar manualmente por chat dónde y a qué hora encontrarse entre pabellones, cambios de aula y horarios de clase consume tiempo y provoca cancelaciones de último minuto.
2. **Desconfianza y Riesgo de Estafa:** Los perfiles anónimos en redes abiertas impiden verificar si la contraparte pertenece realmente a la comunidad universitaria, exponiendo a los estudiantes a suplantaciones, productos defectuosos o inasistencias.
3. **Sobrecosto Inviable del Delivery Tradicional:** El ticket promedio universitario (cuadernos, guías impresas, componentes electrónicos, snacks) oscila entre **S/ 5 y S/ 25**. Pagar S/ 10 de delivery motorizado por un producto de S/ 15 destruye la economía de la transacción; la entrega natural es **mano a mano dentro del campus**.
4. **Dispersión de Emprendimientos y Materiales Académicos:** Las publicaciones útiles (guías de laboratorio, calculadoras, componentes de ingeniería, tutorías entre ciclos) se pierden rápidamente entre memes, spam o anuncios irrelevantes en chats masivos.

---

## 3. Propósito y Objetivo Principal

- **Propósito:** Democratizar y formalizar el comercio confiable entre pares (P2P) dentro de ecosistemas universitarios, convirtiendo cada campus en un mercado seguro, ágil y sin costos de envío.
- **Objetivo Principal:** Centralizar productos físicos, materiales académicos y servicios estudiantiles en una plataforma verificada que automatiza la coordinación de encuentros presenciales en campus mediante citas y asiste la compra con inteligencia artificial.

---

## 4. Los 4 Pilares Diferenciadores (Por qué Qhatu NO es un Marketplace Genérico)

| Pilar | Descripción Operativa | Impacto en el Negocio |
| :--- | :--- | :--- |
| **1. Logística Hiperlocal "Zero-Delivery" (`Campus` + `Appointment`)** | El checkout no pide dirección domiciliaria ni calcula tarifas de courier. Gira en torno a **bloques horarios entre clases** (`SellerAvailability`) y **puntos de encuentro seguros dentro del campus** (`MeetingPoint`: cafeterías, rotondas, bibliotecas, pabellones), reservables en un clic. | Elimina el 100% del costo de envío y reduce la fricción de coordinación por chat. |
| **2. Círculo de Confianza Verificado** | Acceso restringido a usuarios con correo institucional verificado (`@utp.edu.pe` en MVP). El perfil expone carrera, sede habitual, historial de cumplimiento y reputación real (`StudentProfile`). | Minimiza estafas, suplantaciones y *No-Shows* mediante trazabilidad académica. |
| **3. Ecosistema Mixto (Bienes Físicos + Economía Académica)** | Soporte nativo para tres verticales en un mismo catálogo: **Productos** (bienes físicos, electrónica, indumentaria), **Académico** (guías, libros, kits de laboratorio, componentes de ingeniería) y **Servicios** (tutorías entre ciclos, asesorías). | Aumenta la recurrencia semanal del estudiante más allá de compras puntuales. |
| **4. Asistente Inteligente Contextualizado (IA de Campus — Fase 2)** | Evolución de `GeminiService` hacia un recomendador contextualizado por sede, ciclo, carrera y presupuesto disponible del estudiante. | Reduce el tiempo de búsqueda en necesidades académicas complejas (ej. *"¿Qué necesito para Laboratorio de Física II en Sede Lima Centro con S/ 60?"*). |

---

## 5. Alcance: Fase 1 (MVP) vs. Fase 2 (Post-MVP)

El MVP está acotado estrictamente a **3 a 4 semanas de desarrollo** para validar tracción real con **15–20 vendedores semilla** y **60–80 productos activos en el día 1**.

### Matriz Comparativa de Alcance

| Capacidad / Módulo | Fase 1: MVP (3–4 semanas) | Fase 2: Evolución Post-MVP |
| :--- | :--- | :--- |
| **Tenancy / Universidades** | Arquitectura Multi-Universidad lista en BD; **únicamente UTP (`@utp.edu.pe`) activa** vía seed data. | Onboarding de nuevas universidades nacionales (`UNI`, `UNMSM`, `PUCP`, etc.) con catálogos aislados o configurables. |
| **Autenticación y Seguridad** | Registro/Login `@utp.edu.pe` con **verificación real por correo institucional**, JWT + Refresh Tokens en cookies `HttpOnly` (rotación en Redis). | SSO institucional (OAuth2 / Microsoft Entra ID universitario si aplica) y 2FA opcional. |
| **Perfil de Usuario** | Perfil comprador/vendedor (`StudentProfile`: `student_code`, `full_name`, `career`, `default_campus_id`, `reputation_score`). | Insignias de vendedor destacado, estadísticas de ventas y verificación avanzada. |
| **Catálogo y Búsqueda** | Catálogo paginado SSR, filtros por sede/categoría/tipo, búsqueda optimizada en PostgreSQL (GIN), `Favorites` y detalle de producto. | Recomendaciones personalizadas y filtros avanzados por ciclo/curso. |
| **Multimedia** | Subida directa de imágenes (máx. 5 por producto, máx. 5 MB c/u) desde Next.js a **Cloudflare R2** mediante Presigned URLs (`ProductImage`). | Compresión automática / variantes WebP en edge y moderación automática de contenido. |
| **Carrito y Pedidos** | Carrito persistente (`Cart`, sin reserva de stock), creación de `Order` single-seller/campus con descuento atómico de stock (`xmin`), `OrderStatusHistory` y recálculo server-side. | Cupones estudiantiles, pedidos recurrentes y carrito multi-vendedor con citas agrupadas. |
| **Logística / Citas** | Reserva de `Appointment` por `Campus`, `MeetingPoint` y bloque `SellerAvailability`; validación presencial con **código OTP/QR** y penalización (`UserPenalty`: `-0.50` + bloqueo 7 días tras 2 *No-Shows*). | Reprogramación asistida y alertas automáticas previas al bloque horario. |
| **Pagos** | **Pago contraentrega coordinado (Yape / Plin / Efectivo)** validado con código OTP/QR de la cita (0% comisión de pasarela). | Pasarela de pagos con tarjeta (**Culqi / Stripe**) para tickets mayores o reservas anticipadas. |
| **Notificaciones** | Confirmaciones transaccionales básicas (correo / estado en UI). | Notificaciones en tiempo real con **SignalR (WebSockets)** y push notifications. |
| **IA y Analítica** | Documentación **OpenAPI** nativa y endpoint `/healthz`. | **Chatbot recomendador con Gemini AI**, panel administrativo de analítica avanzada y **respuestas anidadas en `Review`**. |
