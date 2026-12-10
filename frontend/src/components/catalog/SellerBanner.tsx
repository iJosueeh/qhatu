import Image from "next/image";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";

export function SellerBanner() {
  return (
    <section aria-labelledby="seller-heading" className="bg-campus-mint py-16 md:py-20">
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
      <div className="grid overflow-hidden rounded-3xl bg-[#111827] text-white shadow-xl ring-1 ring-white/10 lg:grid-cols-2">
        <div className="p-7 md:p-12">
          <h2 id="seller-heading" className="display text-3xl font-bold leading-tight md:text-4xl">
            Vende tus libros, materiales de lab o productos de tu emprendimiento
          </h2>
          <p className="mt-4 max-w-xl text-sm leading-6 text-slate-300 md:text-base">
            Sube fotos desde tu celular, define en qué horarios estás libre en tu sede y recibe el
            pago completo al entregar, con 0% de comisión.
          </p>
          <div className="mt-7 flex flex-wrap items-center gap-4">
            <Link
              href="/seller/products/new"
              className="inline-flex min-h-12 items-center gap-2 rounded-xl bg-[#be123c] px-5 text-sm font-bold text-white shadow-sm transition-[background-color,transform] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] hover:bg-[#9f1239] active:scale-[0.98]"
            >
              Publicar un producto
              <Icon name="arrow" className="h-4 w-4" />
            </Link>
            <Link
              href="/reglas"
              className="text-xs font-semibold text-slate-300 underline underline-offset-4 transition-colors hover:text-white"
            >
              Ver reglas de publicación
            </Link>
          </div>
        </div>

        <div className="relative min-h-[320px] border-t border-slate-800 bg-slate-900 lg:min-h-full lg:border-l lg:border-t-0">
          <Image
            src="/assets/campus-study-desk.jpg"
            alt="Calculadora científica, libros universitarios y cuaderno listos para publicar en Qhatu"
            fill
            sizes="(max-width: 1024px) 92vw, 45vw"
            className="object-cover"
          />

          <div className="absolute inset-x-4 bottom-4 rounded-xl border border-subtle bg-surface-elevated/90 p-3.5 text-ink backdrop-blur-md shadow-[var(--shadow-float)] sm:inset-x-6 sm:bottom-6">
            <div className="flex items-center justify-between gap-3">
              <div>
                <div className="text-[11px] font-bold uppercase tracking-wide text-[var(--accent-crimson)]">
                  Publicación gratuita
                </div>
                <div className="mt-0.5 text-sm font-bold">
                  Calculadora científica Casio fx-991LAX
                </div>
              </div>
              <div className="shrink-0 rounded-lg bg-[var(--badge-emerald-bg)] px-2.5 py-1.5 text-right">
                <div className="text-[10px] font-semibold text-[var(--badge-emerald-text)]">Comisión</div>
                <div className="tabular text-sm font-bold text-[var(--badge-emerald-text)]">S/ 0.00</div>
              </div>
            </div>
          </div>
        </div>
      </div>
      </ScrollReveal>
    </section>
  );
}
