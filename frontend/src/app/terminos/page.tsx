import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";

export const metadata: Metadata = {
  title: "Términos y Condiciones",
  description:
    "Términos y Condiciones de uso de Qhatu (versión 1.0): rol de intermediario tecnológico, 0% de comisión entre estudiantes, entregas en campus y limitación de responsabilidad.",
};

const SECTIONS = [
  {
    title: "1. Naturaleza de Qhatu (Intermediario Tecnológico)",
    body: "Qhatu opera exclusivamente como una plataforma tecnológica de clasificados universitarios verificados y agendamiento de citas presenciales dentro del campus. Qhatu no es propietario, poseedor, depositario, fabricante ni vendedor directo de los bienes o servicios publicados por los estudiantes. Conforme al artículo 1529 del Código Civil peruano, la compraventa se perfecciona directamente entre comprador y vendedor en el punto de encuentro acordado.",
  },
  {
    title: "2. Promesa de 0% de Comisión entre Estudiantes",
    body: "Publicar bienes personales usados o materiales académicos dentro del límite orgánico de cuenta, coordinar citas en puntos públicos del campus y realizar el pago presencial contra revisión mediante Yape, Plin o efectivo tiene 0% de comisión para el estudiante. Qhatu no cobra tarifas ocultas ni retiene dinero de las ventas directas entre estudiantes.",
  },
  {
    title: "3. Pago Contra Revisión y Ausencia de Garantía sobre Bienes Usados",
    body: "El comprador debe inspeccionar físicamente el estado, funcionamiento y autenticidad del producto antes de efectuar el pago y mostrar el código de confirmación de la cita. La verificación mediante correo institucional (.edu) acredita únicamente pertenencia a la comunidad universitaria, pero no constituye garantía comercial de Qhatu sobre la calidad o vicios ocultos de bienes usados intercambiados entre pares.",
  },
  {
    title: "4. Artículos y Conductas Prohibidas",
    body: "Está estrictamente prohibido publicar o intercambiar bienes ilícitos, robados, falsificados, piratería, exámenes o trabajos académicos fraudulentos, armas, sustancias controladas o contenido que vulnere derechos de terceros. Qhatu se reserva la facultad de suspender o dar de baja cuentas que incumplan estas normas.",
  },
  {
    title: "5. Sistema de Citas y Penalizaciones por Inasistencia (No-Show)",
    body: "Al confirmar una cita en un punto de encuentro del campus, ambas partes asumen el compromiso de asistir en el bloque horario acordado. Las inasistencias injustificadas registradas en el sistema reducen la reputación del usuario y pueden activar bloqueos temporales automáticos para proteger la confiabilidad de la comunidad.",
  },
  {
    title: "6. Obligaciones Tributarias de Vendedores Habituales",
    body: "La venta ocasional de bienes muebles personales usados entre estudiantes no constituye actividad empresarial. Sin embargo, los usuarios que utilicen la plataforma para comercializar productos o alimentos de forma habitual son exclusivamente responsables de cumplir sus propias obligaciones tributarias ante la SUNAT y las normas sanitarias aplicables.",
  },
];

export default function TerminosPage() {
  return (
    <>
      <main>
        <section className="bg-campus-crimson py-12 text-white md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
            <div className="inline-flex items-center gap-2 rounded-full border border-white/25 bg-surface-elevated px-3 py-1 text-xs font-bold text-[var(--accent-emerald)] shadow-sm">
              Versión 1.0 · Vigente
            </div>
            <h1 className="display mt-5 text-3xl font-bold leading-tight text-white md:text-5xl">
              Términos y Condiciones de Uso
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-rose-100 md:text-lg">
              Reglas claras para comprar y vender dentro de tu universidad sin comisiones ni
              intermediarios ocultos.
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
              Consulta también nuestra{" "}
              <Link href="/privacidad" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                Política de Privacidad
              </Link>{" "}
              y las{" "}
              <Link href="/reglas" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                Reglas de convivencia en campus
              </Link>
              .
            </p>
            <Link
              href="/auth/register"
              className="btn-primary"
            >
              Crear cuenta
            </Link>
          </div>
          </div>
        </section>
      </main>
      <Footer />
    </>
  );
}
