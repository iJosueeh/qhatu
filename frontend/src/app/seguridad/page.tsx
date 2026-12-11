import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";
import { Icon } from "@/components/ui/Icon";

export const metadata: Metadata = {
  title: "Seguridad y entregas",
  description:
    "Reglas de seguridad en Qhatu: correo verificado, puntos de encuentro dentro del campus, código de entrega y pago contraentrega.",
};

const RULES = [
  {
    icon: "shield" as const,
    title: "Solo correos universitarios verificados",
    body: "Cada comprador y vendedor valida su correo institucional antes de operar. Nunca tratas con cuentas anónimas externas.",
  },
  {
    icon: "pin" as const,
    title: "Puntos públicos dentro de la sede",
    body: "Las citas se coordinan en zonas concurridas y conocidas del campus (cafeterías, halls de pabellón o bibliotecas) en horario académico.",
  },
  {
    icon: "qr" as const,
    title: "Revisa el producto antes de pagar",
    body: "En el encuentro verificas el estado físico del artículo, muestras tu código de entrega al vendedor y recién pagas por Yape, Plin o efectivo.",
  },
];

export default function SeguridadPage() {
  return (
    <>
      <main>
        <section className="bg-campus-crimson py-12 text-white md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
            <div className="inline-flex items-center gap-2 rounded-full border border-white/25 bg-surface-elevated px-3 py-1 text-xs font-bold text-[var(--accent-emerald)] shadow-sm">
              Protocolo de campus
            </div>
            <h1 className="display mt-5 text-3xl font-bold leading-tight text-white md:text-5xl">
              Entregas presenciales sin sorpresas
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-rose-100 md:text-lg">
              En Qhatu no pagas por adelantado ni compartes tu dirección de casa. Todo el proceso
              ocurre dentro de tu universidad con confirmación en persona.
            </p>
          </div>
        </section>

        <section className="bg-campus-dark py-12 md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
          <div className="grid gap-5 md:grid-cols-3">
            {RULES.map((rule) => (
              <div
                key={rule.title}
                className="rounded-2xl border border-subtle bg-surface-elevated p-5 text-ink shadow-[var(--shadow-float)]"
              >
                <span className="grid h-10 w-10 place-items-center rounded-xl border border-[var(--badge-emerald-border)] bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]">
                  <Icon name={rule.icon} className="h-5 w-5" />
                </span>
                <h2 className="mt-4 text-base font-bold text-ink">{rule.title}</h2>
                <p className="mt-2 text-sm leading-6 text-ink-secondary">{rule.body}</p>
              </div>
            ))}
          </div>

          <div className="mt-10 rounded-2xl border border-subtle bg-surface-elevated p-6 text-ink shadow-[var(--shadow-float)]">
            <h2 className="display text-xl font-bold text-ink">
              Recomendaciones rápidas para tu cita
            </h2>
            <ul className="mt-4 space-y-2.5 text-sm leading-6 text-ink-secondary">
              <li>• Coordina siempre en horarios entre clases y en espacios iluminados del campus.</li>
              <li>• Prueba calculadoras, cables o accesorios en persona antes de transferir por Yape o Plin.</li>
              <li>• Si no puedes asistir a la cita, cancélala desde Mis citas con anticipación para liberar el stock.</li>
            </ul>
            <div className="mt-6 flex flex-wrap gap-3">
              <Link href="/explorar" className="btn-primary">
                Ir al catálogo
              </Link>
              <Link href="/appointments" className="btn-secondary">
                Ver mis citas
              </Link>
            </div>
          </div>
          </div>
        </section>
      </main>
      <Footer />
    </>
  );
}
