import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";

export const metadata: Metadata = {
  title: "Reglas de uso en campus",
  description:
    "Reglas de convivencia, puntualidad y seguridad para entregas presenciales Zero-Delivery en los puntos de encuentro de tu universidad.",
};

const RULES = [
  {
    title: "1. Solo puntos públicos y horarios académicos",
    body: "Todas las entregas deben coordinarse en los puntos de encuentro habilitados dentro de la sede (cafeterías, rotondas, halls de pabellón o bibliotecas). Nunca pactes entregas fuera del campus ni en zonas aisladas.",
  },
  {
    title: "2. Puntualidad y respeto al bloque horario",
    body: "Si no puedes asistir a una cita confirmada, cancélala con anticipación desde la plataforma. Dos inasistencias injustificadas (No-Show) reducen tu reputación y bloquean temporalmente nuevas citas.",
  },
  {
    title: "3. Verificación física antes de transferir",
    body: "Revisa el producto en persona frente al vendedor antes de yapear, plinear o entregar efectivo. Una vez conforme, muestra tu código OTP/QR de entrega para cerrar la orden.",
  },
  {
    title: "4. Publicaciones honestas y precios reales",
    body: "Usa fotos reales del artículo que entregas y publica el precio final exacto en Soles. No publiques anuncios engañosos, spam repetitivo ni productos prohibidos.",
  },
];

export default function ReglasPage() {
  return (
    <>
      <main>
        <section className="bg-campus-crimson py-12 text-white md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
            <div className="inline-flex items-center gap-2 rounded-full border border-white/25 bg-surface-elevated px-3 py-1 text-xs font-bold text-[var(--accent-emerald)] shadow-sm">
              Comunidad Qhatu
            </div>
            <h1 className="display mt-5 text-3xl font-bold leading-tight text-white md:text-5xl">
              Reglas de uso y convivencia en campus
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-rose-100 md:text-lg">
              Normas simples para mantener transacciones rápidas, seguras y confiables entre
              estudiantes.
            </p>
          </div>
        </section>

        <section className="bg-campus-dots py-12 md:py-16">
          <div className="mx-auto max-w-4xl space-y-5 px-4 md:px-6">
          {RULES.map((rule) => (
            <article
              key={rule.title}
              className="rounded-2xl border border-subtle bg-surface-elevated p-6 shadow-[var(--shadow-card)]"
            >
              <h2 className="text-lg font-bold text-ink">{rule.title}</h2>
              <p className="mt-2 text-sm leading-6 text-ink-secondary">{rule.body}</p>
            </article>
          ))}

          <div className="flex flex-wrap items-center justify-between gap-4 rounded-2xl border border-subtle bg-canvas p-5">
            <p className="text-xs text-ink-secondary">
              Consulta también nuestros{" "}
              <Link href="/terminos" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                Términos y Condiciones
              </Link>{" "}
              y{" "}
              <Link href="/seguridad" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                Protocolo de seguridad
              </Link>
              .
            </p>
            <Link
              href="/explorar"
              className="btn-primary"
            >
              Explorar catálogo
            </Link>
          </div>
          </div>
        </section>
      </main>
      <Footer />
    </>
  );
}
