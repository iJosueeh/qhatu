import type { Metadata } from "next";
import Link from "next/link";
import { Footer } from "@/components/layout/Footer";
import { Icon } from "@/components/ui/Icon";

export const metadata: Metadata = {
  title: "Nosotros",
  description:
    "Conoce por qué creamos Qhatu: el marketplace universitario Zero-Delivery para comprar y vender entre clases.",
};

const PRINCIPLES = [
  {
    num: "01",
    title: "Comunidad cerrada con correo institucional",
    desc: "Solo estudiantes verificados de tu universidad pueden publicar o reservar productos. Sabes con quién quedas antes de encontrarte.",
  },
  {
    num: "02",
    title: "Zero-Delivery real dentro del campus",
    desc: "Sin couriers ni tarifas de envío. Los intercambios ocurren en puntos conocidos de tu sede entre una clase y otra.",
  },
  {
    num: "03",
    title: "0% comisión por publicar o vender",
    desc: "Publicar libros de ciclos pasados, calculadoras o materiales de laboratorio es gratis. Lo que acuerdas es lo que recibes.",
  },
];

export default function NosotrosPage() {
  return (
    <>
      <main>
        <section className="bg-campus-crimson py-12 text-white md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
            <div className="inline-flex items-center gap-2 rounded-full border border-white/25 bg-surface-elevated px-3 py-1 text-xs font-bold text-[var(--accent-crimson)] shadow-sm">
              Acerca de Qhatu
            </div>
            <h1 className="display mt-5 text-3xl font-bold leading-tight text-white md:text-5xl">
              Un mercado universitario pensado para la vida entre clases
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-7 text-rose-100 md:text-lg">
              Qhatu nace de un problema cotidiano en la universidad: pagar envío por una calculadora
              o una guía que otro alumno del mismo campus ya no usa. Conectamos a estudiantes de la
              misma sede para intercambiar en persona de forma segura.
            </p>
          </div>
        </section>

        <section className="bg-campus-dots py-12 md:py-16">
          <div className="mx-auto max-w-4xl px-4 md:px-6">
          <h2 className="display text-2xl font-bold text-ink md:text-3xl">
            Cómo entendemos la confianza en el campus
          </h2>
          <div className="mt-7 space-y-4">
            {PRINCIPLES.map((item) => (
              <div
                key={item.num}
                className="flex flex-col gap-3 rounded-2xl border border-subtle bg-surface-elevated p-5 shadow-[var(--shadow-card)] sm:flex-row sm:items-start sm:gap-5"
              >
                <span className="display inline-grid h-10 w-10 shrink-0 place-items-center rounded-xl border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-sm font-bold text-[var(--badge-crimson-text)]">
                  {item.num}
                </span>
                <div>
                  <h3 className="text-base font-bold text-ink">{item.title}</h3>
                  <p className="mt-1 text-sm leading-6 text-ink-secondary">{item.desc}</p>
                </div>
              </div>
            ))}
          </div>

          <div className="mt-10 flex flex-col gap-3 rounded-[2px] border-2 border-[#111827] bg-[#111827] p-6 text-white shadow-[6px_6px_0_#be123c] sm:flex-row sm:items-center sm:justify-between md:p-8">
            <div>
              <h2 className="display text-xl font-bold md:text-2xl">
                ¿Listo para comprar o publicar en tu sede?
              </h2>
              <p className="mt-1 text-sm text-slate-300">
                Revisa qué hay disponible hoy o sube tu primer artículo en menos de un minuto.
              </p>
            </div>
            <div className="flex flex-wrap gap-3">
              <Link
                href="/explorar"
                className="inline-flex min-h-11 items-center gap-2 rounded-[2px] border-2 border-[#fb7185] bg-[#be123c] px-4 text-sm font-bold text-white transition hover:bg-[#9f1239]"
              >
                Explorar catálogo
                <Icon name="arrow" className="h-4 w-4" />
              </Link>
              <Link
                href="/seller/products/new"
                className="inline-flex min-h-11 items-center gap-2 rounded-[2px] border-2 border-white bg-transparent px-4 text-sm font-bold text-white transition hover:bg-white/10"
              >
                Publicar gratis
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
