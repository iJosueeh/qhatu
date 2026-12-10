import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";
import { Icon, type IconName } from "@/components/ui/Icon";

export const metadata: Metadata = {
  title: "Qhatu Tienda — Emprendimientos en campus",
  description:
    "Qué es Qhatu Tienda, beneficios para emprendedores universitarios y guía paso a paso para vender en tu sede con 0% de comisión por venta.",
};

const BENEFITS: readonly { icon: IconName; title: string; detail: string }[] = [
  {
    icon: "bag",
    title: "Catálogo ampliado con variantes",
    detail:
      "Publica hasta 50 productos activos con sabores, tallas, colores o combos académicos sin saturar grupos de chat.",
  },
  {
    icon: "clock",
    title: "Horarios semanales recurrentes",
    detail:
      "Define tus ventanas fijas entre clases (por ejemplo, lunes a viernes de 12:30 a 14:00 en Cafetería Central) sin recrearlas cada semana.",
  },
  {
    icon: "shield",
    title: "Insignia de Emprendimiento Verificado",
    detail:
      "Destaca como proyecto estudiantil validado con correo .edu dentro de tu sede, manteniendo el 0% de comisión sobre cada venta.",
  },
  {
    icon: "check",
    title: "Cobro directo e inmediato",
    detail:
      "A diferencia de apps de delivery que retienen hasta 25% por pedido, en Qhatu entregas en el campus y cobras el 100% por Yape, Plin o efectivo.",
  },
];

const GUIDE_STEPS = [
  {
    title: "Publica tus productos desde tu cuenta .edu",
    detail:
      "Empieza hoy gratis con hasta 8 productos activos para validar demanda real en tu sede, usando fotos reales y precio final en Soles.",
  },
  {
    title: "Configura tus puntos de entrega y bloques horarios",
    detail:
      "Elige los puntos públicos del campus donde entregas entre clases y los horarios en que puedes atender reservas.",
  },
  {
    title: "Recibe pedidos ordenados sin perder chats",
    detail:
      "Cada estudiante reserva su unidad, elige tu bloque disponible y recibe un código de entrega, evitando mensajes perdidos en WhatsApp.",
  },
  {
    title: "Entrega, valida el código y cobra al 100%",
    detail:
      "El comprador revisa el pedido en el punto acordado, te muestra su código OTP/QR y paga directo por Yape, Plin o efectivo.",
  },
];

const COMPARISON = [
  {
    aspect: "Comisión por venta",
    casual: "0%",
    tienda: "0%",
    pro: "0%",
  },
  {
    aspect: "Publicaciones activas",
    casual: "Hasta 8",
    tienda: "Hasta 50",
    pro: "Ilimitadas",
  },
  {
    aspect: "Variantes y horarios fijos",
    casual: "Básico por producto",
    tienda: "Incluido",
    pro: "Incluido",
  },
  {
    aspect: "Boosts «Destacado»",
    casual: "Opcional por unidad",
    tienda: "Opcional por unidad",
    pro: "4 incluidos al mes",
  },
  {
    aspect: "Comprobante tributario",
    casual: "Uso personal",
    tienda: "Boleta / Factura por suscripción",
    pro: "Factura Electrónica B2B",
  },
];

export default function SellerPlanPage() {
  return (
    <>
      <main>
        <section className="bg-pixel-grid py-12 md:py-16">
          <div className="mx-auto max-w-5xl px-4 md:px-6">
            <h1 className="display text-3xl font-bold leading-tight text-ink md:text-5xl">
              Tu emprendimiento universitario, ordenado y sin comisiones por venta
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-ink-secondary md:text-lg">
              Qhatu Tienda está diseñado para estudiantes que venden comida, papelería, impresión 3D,
              ropa o accesorios de forma recurrente dentro de su universidad.
            </p>
            <div className="mt-7 flex flex-wrap items-center gap-3">
              <Link href="/seller/products/new" className="btn-primary h-12 px-6">
                Empezar gratis hoy
                <Icon name="arrow" className="h-4 w-4" />
              </Link>
              <Link href="/reglas" className="btn-secondary h-12 px-6">
                Ver reglas de publicación
              </Link>
            </div>
          </div>
        </section>

        <section
          aria-labelledby="benefits-heading"
          className="bg-campus-dots py-12 md:py-16"
        >
          <div className="mx-auto max-w-5xl px-4 md:px-6">
          <h2 id="benefits-heading" className="display text-2xl font-bold text-ink md:text-3xl">
            Qué resuelve una tienda en Qhatu
          </h2>
          <p className="mt-2 max-w-2xl text-sm leading-6 text-ink-secondary md:text-base">
            Mantienes el trato directo en tu sede, pero con herramientas pensadas para vender todas
            las semanas sin perder pedidos.
          </p>

          <div className="mt-7 grid gap-5 sm:grid-cols-2">
            {BENEFITS.map((item) => (
              <article
                key={item.title}
                className="rounded-2xl border border-subtle bg-surface-elevated p-6 shadow-[var(--shadow-card)]"
              >
                <span className="grid h-10 w-10 place-items-center rounded-xl border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[var(--badge-crimson-text)]">
                  <Icon name={item.icon} className="h-5 w-5" />
                </span>
                <h3 className="mt-4 text-base font-bold text-ink">{item.title}</h3>
                <p className="mt-2 text-sm leading-6 text-ink-secondary">{item.detail}</p>
              </article>
            ))}
          </div>
          </div>
        </section>

        <section
          aria-labelledby="guide-heading"
          className="bg-campus-mint py-12 md:py-16"
        >
          <div className="mx-auto max-w-5xl px-4 md:px-6">
            <h2 id="guide-heading" className="display text-2xl font-bold text-ink md:text-3xl">
              Cómo funciona paso a paso
            </h2>
            <p className="mt-2 max-w-2xl text-sm leading-6 text-ink-secondary md:text-base">
              Desde tu primera publicación gratuita hasta gestionar entregas semanales como tienda en tu sede.
            </p>

            <ol className="mt-8 grid gap-4 md:grid-cols-2">
              {GUIDE_STEPS.map((step, index) => (
                <li
                  key={step.title}
                  className="rounded-2xl border border-subtle bg-surface-elevated p-5 shadow-[var(--shadow-card)]"
                >
                  <div className="flex items-center gap-3">
                    <span className="tabular display grid h-7 w-7 shrink-0 place-items-center rounded-lg bg-ink text-xs font-bold text-canvas">
                      {index + 1}
                    </span>
                    <h3 className="text-base font-bold text-ink">{step.title}</h3>
                  </div>
                  <p className="mt-2.5 text-sm leading-6 text-ink-secondary">{step.detail}</p>
                </li>
              ))}
            </ol>
          </div>
        </section>

        <section
          aria-labelledby="compare-heading"
          className="bg-campus-crimson py-12 text-white md:py-16"
        >
          <div className="mx-auto max-w-5xl px-4 md:px-6">
          <h2 id="compare-heading" className="display text-2xl font-bold text-white md:text-3xl">
            Comparativa rápida por nivel
          </h2>
          <p className="mt-2 max-w-2xl text-sm leading-6 text-rose-100 md:text-base">
            Empieza gratis con tu cuenta .edu y escala cuando tu volumen de pedidos lo necesite, sin
            permanencia y con cancelación en 1 clic.
          </p>

          <div className="mt-7 overflow-x-auto rounded-2xl border border-subtle bg-surface-elevated text-ink shadow-[var(--shadow-float)]">
            <table className="w-full min-w-[540px] border-collapse text-left text-sm">
              <thead>
                <tr className="border-b border-subtle bg-surface-muted/80">
                  <th className="px-4 py-3 font-bold text-ink">Capacidad</th>
                  <th className="px-4 py-3 font-bold text-ink">Estudiante P2P (S/ 0)</th>
                  <th className="px-4 py-3 font-bold text-[var(--accent-crimson)]">Qhatu Tienda (S/ 19.90/mes)</th>
                  <th className="px-4 py-3 font-bold text-ink">Campus Pro / B2B (S/ 79/mes)</th>
                </tr>
              </thead>
              <tbody>
                {COMPARISON.map((row) => (
                  <tr key={row.aspect} className="border-t border-subtle">
                    <td className="px-4 py-3 font-semibold text-ink">{row.aspect}</td>
                    <td className="px-4 py-3 text-ink-secondary">{row.casual}</td>
                    <td className="px-4 py-3 font-semibold text-ink">{row.tienda}</td>
                    <td className="px-4 py-3 text-ink-secondary">{row.pro}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="mt-8 flex flex-wrap items-center justify-between gap-4 rounded-[2px] border border-white/15 bg-[#111827] p-6 text-white shadow-[6px_6px_0_rgba(17,24,39,0.45)]">
            <div>
              <h3 className="display text-lg font-bold">¿Ya vendes en tu universidad?</h3>
              <p className="mt-1 text-sm text-slate-300">
                Publica tus primeros productos gratis hoy y define tus horarios de entrega en sede.
              </p>
            </div>
            <div className="flex flex-wrap gap-3">
              <Link
                href="/seller/availabilities"
                className="rounded-[2px] border-2 border-slate-500 px-4 py-2.5 text-xs font-bold text-white transition hover:border-white"
              >
                Configurar horarios
              </Link>
              <Link
                href="/seller/products/new"
                className="rounded-[2px] border-2 border-[#fb7185] bg-[#be123c] px-4 py-2.5 text-xs font-bold text-white transition hover:bg-[#9f1239]"
              >
                Publicar producto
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
