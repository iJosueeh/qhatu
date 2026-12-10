import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";

export const metadata: Metadata = {
  title: "Política de Privacidad",
  description:
    "Política de Privacidad y Protección de Datos Personales de Qhatu conforme a la Ley N.° 29733 (Perú): finalidad, minimización, flujo transfronterizo y derechos ARCO.",
};

const SECTIONS = [
  {
    title: "1. Marco Legal y Responsable del Tratamiento",
    body: "Qhatu trata los datos personales de sus usuarios en estricto cumplimiento de la Ley N.° 29733 (Ley de Protección de Datos Personales de Perú) y su Reglamento. Al registrarte con tu correo institucional y aceptar esta política, otorgas tu consentimiento previo, informado, expreso e inequívoco para las finalidades descritas en este documento.",
  },
  {
    title: "2. Datos Recolectados y Principio de Minimización",
    body: "Solicitamos únicamente los datos indispensables para operar el círculo de confianza universitario: correo institucional (.edu), código de estudiante, nombre completo, carrera profesional, sede habitual, historial de órdenes/citas e imágenes de productos publicadas. No solicitamos DNI, dirección domiciliaria, teléfono personal ni datos de tarjetas.",
  },
  {
    title: "3. Finalidad del Tratamiento y Prohibición de Venta de Datos",
    body: "Tus datos se utilizan exclusivamente para: (a) verificar tu pertenencia a la comunidad universitaria, (b) mostrar tu perfil y reputación dentro de tu sede, (c) coordinar citas presenciales en puntos públicos del campus y (d) prevenir fraudes o inasistencias reiteradas. Qhatu nunca vende, alquila ni cede correos .edu o datos personales a terceros con fines comerciales.",
  },
  {
    title: "4. Almacenamiento Multimedia y Flujo Transfronterizo",
    body: "Las fotografías de productos se procesan en tu navegador para eliminar metadatos EXIF/GPS antes de almacenarse en Cloudflare R2. La infraestructura tecnológica de Qhatu (Vercel, Render, PostgreSQL gestionado, Upstash Redis, Cloudflare R2 y Resend) opera bajo cifrado TLS 1.3 y cifrado en reposo en centros de datos ubicados en Estados Unidos (US-East), lo que implica un flujo transfronterizo de datos necesario para la prestación del servicio.",
  },
  {
    title: "5. Derechos ARCO (Acceso, Rectificación, Cancelación y Oposición)",
    body: "Puedes ejercer tus derechos ARCO directamente desde la plataforma: exportar tus datos en formato JSON (Acceso/Portabilidad), actualizar tu nombre, carrera o sede (Rectificación) o ejecutar el cierre definitivo de cuenta (Cancelación/Oposición), el cual anonimiza de forma irreversible tus datos identificables y revoca tus sesiones activas, sujeto únicamente a no mantener citas u órdenes activas pendientes. Para consultas adicionales puedes escribir a privacidad@qhatu.pe.",
  },
  {
    title: "6. Plazos de Retención",
    body: "Los tokens de verificación expirados o usados se purgan periódicamente tras 7 días. Los registros de auditoría de seguridad se conservan durante 12 meses con direcciones IP pseudonimizadas. Las órdenes históricas tras una eliminación de cuenta se conservan desvinculadas de datos personales identificables para integridad operativa de la contraparte.",
  },
];

export default function PrivacidadPage() {
  return (
    <>
      <main>
        <section className="bg-campus-crimson py-12 text-white md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
            <div className="inline-flex items-center gap-2 rounded-full border border-white/25 bg-surface-elevated px-3 py-1 text-xs font-bold text-[var(--accent-emerald)] shadow-sm">
              Ley N.° 29733 · Versión 1.0
            </div>
            <h1 className="display mt-5 text-3xl font-bold leading-tight text-white md:text-5xl">
              Política de Privacidad
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-rose-100 md:text-lg">
              Cómo protegemos tu correo universitario, tus publicaciones y tus derechos ARCO en
              Qhatu.
            </p>
          </div>
        </section>

        <section className="bg-campus-dots py-12 md:py-16">
          <div className="mx-auto max-w-4xl space-y-5 px-4 md:px-6">
          {SECTIONS.map((sec) => (
            <article
              key={sec.title}
              className="rounded-2xl border border-subtle bg-surface-elevated p-6 shadow-[var(--shadow-card)]"
            >
              <h2 className="text-lg font-bold text-ink">{sec.title}</h2>
              <p className="mt-2 text-sm leading-6 text-ink-secondary">{sec.body}</p>
            </article>
          ))}

          <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-subtle bg-canvas p-5">
            <p className="text-xs text-ink-secondary">
              Revisa también nuestros{" "}
              <Link href="/terminos" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                Términos y Condiciones
              </Link>
              .
            </p>
            <Link
              href="/auth/register"
              className="btn-primary"
            >
              Volver al registro
            </Link>
          </div>
          </div>
        </section>
      </main>
      <Footer />
    </>
  );
}
