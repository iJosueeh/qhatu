"use client";

import { useEffect, useRef, useState, type KeyboardEvent } from "react";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { cn } from "@/lib/utils/cn";

type BillingCycle = "monthly" | "annual";

interface PlanItem {
  id: string;
  name: string;
  badge: string;
  monthlyPrice: number;
  annualMonthlyPrice: number;
  annualTotal: number;
  annualSavings: number;
  periodFree?: string;
  description: string;
  features: readonly string[];
  variant: "free" | "recommended" | "pro";
}

const PLANS: readonly PlanItem[] = [
  {
    id: "free",
    name: "Estudiante",
    badge: "Activo hoy",
    monthlyPrice: 0,
    annualMonthlyPrice: 0,
    annualTotal: 0,
    annualSavings: 0,
    periodFree: "/ siempre",
    description:
      "Para estudiantes que venden libros, calculadoras o artículos personales entre clases.",
    features: [
      "Hasta 8 publicaciones activas simultáneas",
      "0% comisión por venta entre estudiantes",
      "Citas en puntos públicos del campus",
      "Pago contra revisión (Yape, Plin o efectivo)",
    ],
    variant: "free",
  },
  {
    id: "campus_shop",
    name: "Qhatu Tienda",
    badge: "Recomendado",
    monthlyPrice: 19.9,
    annualMonthlyPrice: 15.9,
    annualTotal: 190.8,
    annualSavings: 48.0,
    description:
      "Para emprendimientos estudiantiles recurrentes (comida, papelería, 3D, ropa). Sigue con 0% comisión.",
    features: [
      "Hasta 50 publicaciones activas simultáneas",
      "Variantes y combos (talla, sabor, color)",
      "Horarios semanales recurrentes en tu sede",
      "Badge de Emprendimiento Verificado",
      "Estadísticas de visitas y reservas en tu sede",
    ],
    variant: "recommended",
  },
  {
    id: "campus_pro",
    name: "Campus Pro / Negocios",
    badge: "Factura incluida",
    monthlyPrice: 79.0,
    annualMonthlyPrice: 63.2,
    annualTotal: 758.4,
    annualSavings: 189.6,
    description:
      "Para tiendas de alto volumen y negocios locales alrededor de la sede (librerías, fotocopiadoras, academias).",
    features: [
      "Publicaciones activas ilimitadas",
      "4 publicaciones destacadas incluidas al mes",
      "Cupones exclusivos para correos .edu",
      "Factura Electrónica (SUNAT RMT)",
    ],
    variant: "pro",
  },
] as const;

const COUNT_DURATION_MS = 420;

function AnimatedSoles({
  value,
  triggerCount,
}: {
  value: number;
  triggerCount: number;
}) {
  const [displayValue, setDisplayValue] = useState(value);
  const rafRef = useRef<number | null>(null);

  useEffect(() => {
    if (rafRef.current !== null) {
      cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }

    if (
      triggerCount === 0 ||
      value === 0 ||
      (typeof window !== "undefined" &&
        window.matchMedia("(prefers-reduced-motion: reduce)").matches)
    ) {
      setDisplayValue(value);
      return;
    }

    const startTime = performance.now();

    const tick = (now: number) => {
      const elapsed = now - startTime;
      const progress = Math.min(elapsed / COUNT_DURATION_MS, 1);
      // Curva cúbica ease-out equivalente a cubic-bezier(0.23, 1, 0.32, 1)
      const eased = 1 - Math.pow(1 - progress, 3);
      setDisplayValue(value * eased);

      if (progress < 1) {
        rafRef.current = requestAnimationFrame(tick);
      } else {
        setDisplayValue(value);
        rafRef.current = null;
      }
    };

    setDisplayValue(0);
    rafRef.current = requestAnimationFrame(tick);

    return () => {
      if (rafRef.current !== null) {
        cancelAnimationFrame(rafRef.current);
        rafRef.current = null;
      }
    };
  }, [value, triggerCount]);

  return <>S/ {displayValue.toFixed(2)}</>;
}

export function PricingSection({ showHeading = true }: { showHeading?: boolean }) {
  const [billingCycle, setBillingCycle] = useState<BillingCycle>("monthly");
  const [triggerCount, setTriggerCount] = useState(0);

  const isAnnual = billingCycle === "annual";

  function handleSelectCycle(next: BillingCycle) {
    if (next === billingCycle) return;
    setBillingCycle(next);
    setTriggerCount((c) => c + 1);
  }

  function handleTabKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    if (e.key === "ArrowRight" || e.key === "ArrowLeft") {
      e.preventDefault();
      handleSelectCycle(isAnnual ? "monthly" : "annual");
    }
  }

  return (
    <section
      aria-labelledby={showHeading ? "pricing-heading" : undefined}
      className="bg-campus-crimson py-14 text-white md:py-16"
    >
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="flex flex-col gap-6 lg:flex-row lg:items-end lg:justify-between">
          {showHeading ? (
            <div className="max-w-2xl">
              <h2
                id="pricing-heading"
                className="display text-3xl font-bold tracking-tight text-white md:text-4xl"
              >
                Empieza gratis, escala solo si emprendes
              </h2>
              <p className="mt-3 text-sm leading-6 text-rose-100 md:text-base">
                Vender entre estudiantes siempre tiene 0% de comisión. Si manejas un emprendimiento
                recurrente, puedes escalar con herramientas pensadas para tu sede.
              </p>
            </div>
          ) : (
            <div />
          )}

          <div
            role="tablist"
            aria-label="Ciclo de facturación"
            onKeyDown={handleTabKeyDown}
            className="inline-flex w-fit shrink-0 items-center gap-1 rounded-full border border-white/15 bg-crimson-subtle/85 p-1 shadow-sm backdrop-blur-sm"
          >
            <button
              type="button"
              role="tab"
              aria-selected={!isAnnual}
              onClick={() => handleSelectCycle("monthly")}
              className={cn(
                "rounded-full px-4 py-2 text-xs font-bold transition-[background-color,color,transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] active:scale-[0.98] sm:text-sm",
                !isAnnual
                  ? "bg-surface-elevated text-ink shadow-sm"
                  : "text-rose-100 hover:text-white",
              )}
            >
              Mensual
            </button>

            <button
              type="button"
              role="tab"
              aria-selected={isAnnual}
              onClick={() => handleSelectCycle("annual")}
              className={cn(
                "inline-flex items-center gap-2 rounded-full px-4 py-2 text-xs font-bold transition-[background-color,color,transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] active:scale-[0.98] sm:text-sm",
                isAnnual
                  ? "bg-surface-elevated text-ink shadow-sm"
                  : "text-rose-100 hover:text-white",
              )}
            >
              Anual
              <span
                className={cn(
                  "rounded-full px-2 py-0.5 text-[10px] font-bold tracking-wide",
                  isAnnual
                    ? "bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]"
                    : "bg-[#fbbf24] text-[#111827]",
                )}
              >
                -20%
              </span>
            </button>
          </div>
        </div>

        <div className="mt-10 grid items-stretch gap-6 lg:grid-cols-3 lg:items-center">
          {PLANS.map((plan) => {
            const isPro = plan.variant === "pro";
            const isRecommended = plan.variant === "recommended";
            const isPaid = plan.monthlyPrice > 0;
            const activePrice = isAnnual ? plan.annualMonthlyPrice : plan.monthlyPrice;

            return (
              <article
                key={plan.id}
                className={
                  isPro
                    ? "flex flex-col justify-between rounded-2xl border border-white/15 bg-[#0b1120]/95 p-6 text-white shadow-lg transition-[transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] motion-reduce:transition-none [@media(hover:hover)_and_(pointer:fine)]:hover:-translate-y-1 [@media(hover:hover)_and_(pointer:fine)]:hover:shadow-xl"
                    : isRecommended
                      ? "relative z-10 flex flex-col justify-between rounded-2xl border border-white bg-surface-elevated p-6 text-ink shadow-[0_24px_56px_-12px_rgba(17,24,39,0.45)] ring-2 ring-white/80 transition-[transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] motion-reduce:transition-none dark:border-white/15 dark:ring-white/15 lg:-my-4 lg:p-8 [@media(hover:hover)_and_(pointer:fine)]:hover:-translate-y-1"
                      : "flex flex-col justify-between rounded-2xl border border-white/30 bg-surface-elevated/95 p-6 text-ink shadow-lg transition-[transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] motion-reduce:transition-none dark:border-white/10 [@media(hover:hover)_and_(pointer:fine)]:hover:-translate-y-1 [@media(hover:hover)_and_(pointer:fine)]:hover:shadow-xl"
                }
              >
                <div>
                  <div className="flex items-center justify-between gap-2">
                    <h3
                      className={
                        isPro
                          ? "display text-xl font-bold text-white"
                          : "display text-xl font-bold text-ink"
                      }
                    >
                      {plan.name}
                    </h3>
                    <span
                      className={
                        isPro
                          ? "rounded-full border border-slate-600 bg-slate-800 px-3 py-1 text-[11px] font-bold text-slate-200"
                          : isRecommended
                            ? "rounded-full bg-[#be123c] px-3 py-1 text-[11px] font-bold text-white shadow-sm"
                            : "rounded-full bg-[var(--badge-emerald-bg)] px-3 py-1 text-[11px] font-bold text-[var(--badge-emerald-text)]"
                      }
                    >
                      {plan.badge}
                    </span>
                  </div>

                  <div className="mt-4 flex flex-wrap items-baseline gap-x-2 gap-y-1">
                    {isPaid && isAnnual && (
                      <span
                        className={cn(
                          "tabular text-sm font-semibold line-through",
                          isPro ? "text-slate-400" : "text-ink-muted",
                        )}
                      >
                        S/ {plan.monthlyPrice.toFixed(2)}
                      </span>
                    )}
                    <span
                      className={
                        isPro
                          ? "tabular display text-4xl font-bold text-white"
                          : isRecommended
                            ? "tabular display text-4xl font-bold text-ink lg:text-[42px]"
                            : "tabular display text-4xl font-bold text-ink"
                      }
                    >
                      <AnimatedSoles value={activePrice} triggerCount={triggerCount} />
                    </span>
                    <span
                      className={
                        isPro
                          ? "text-xs font-semibold text-slate-300"
                          : "text-xs font-semibold text-ink-muted"
                      }
                    >
                      {plan.periodFree ?? "/ mes (incluye IGV)"}
                    </span>
                  </div>

                  {isPaid && isAnnual && (
                    <div className="mt-2.5 flex flex-wrap items-center gap-2">
                      <span
                        className={cn(
                          "tabular inline-flex items-center rounded-full px-2.5 py-0.5 text-[11px] font-bold",
                          isPro
                            ? "bg-[#10b981]/20 text-[#6ee7b7]"
                            : "bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]",
                        )}
                      >
                        Ahorras <AnimatedSoles value={plan.annualSavings} triggerCount={triggerCount} />
                        /año
                      </span>
                      <span
                        className={cn(
                          "tabular text-[11px] font-medium",
                          isPro ? "text-slate-300" : "text-ink-muted",
                        )}
                      >
                        Facturado <AnimatedSoles value={plan.annualTotal} triggerCount={triggerCount} /> al año
                      </span>
                    </div>
                  )}

                  <p
                    className={
                      isPro
                        ? "mt-3 text-sm leading-6 text-slate-300"
                        : "mt-3 text-sm leading-6 text-ink-secondary"
                    }
                  >
                    {plan.description}
                  </p>

                  <ul
                    className={
                      isPro
                        ? "mt-6 space-y-2.5 border-t border-slate-800 pt-5"
                        : "mt-6 space-y-2.5 border-t border-subtle pt-5"
                    }
                  >
                    {plan.features.map((feat) => (
                      <li
                        key={feat}
                        className={
                          isPro
                            ? "flex items-start gap-2 text-sm text-slate-200"
                            : "flex items-start gap-2 text-sm text-ink-secondary"
                        }
                      >
                        <span
                          className={
                            isPro
                              ? "mt-0.5 grid h-4 w-4 shrink-0 place-items-center rounded-full bg-[#be123c]/35 text-[#fecdd3]"
                              : "mt-0.5 grid h-4 w-4 shrink-0 place-items-center rounded-full bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]"
                          }
                        >
                          <Icon name="check" className="h-3 w-3" />
                        </span>
                        <span>{feat}</span>
                      </li>
                    ))}
                  </ul>
                </div>

                {plan.variant === "free" ? (
                  <Link href="/seller/products/new" className="btn-secondary mt-8 w-full">
                    Publicar gratis
                    <Icon name="arrow" className="h-4 w-4" />
                  </Link>
                ) : isRecommended ? (
                  <div className="mt-8">
                    <Link href="/seller/plan" className="btn-primary w-full">
                      Elegir Qhatu Tienda
                      <Icon name="arrow" className="h-4 w-4" />
                    </Link>
                    <p className="mt-2.5 text-center text-[11px] font-semibold text-ink-muted">
                      Sin permanencia ni comisiones por venta. Cancela en 1 clic.
                    </p>
                  </div>
                ) : (
                  <div className="mt-8">
                    <Link
                      href="/seller/plan"
                      className="inline-flex min-h-11 w-full items-center justify-center gap-2 rounded-xl border border-white/20 bg-white/10 px-4 text-sm font-bold text-white transition-[background-color,transform,border-color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.98] [@media(hover:hover)_and_(pointer:fine)]:hover:border-white/35 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-white/15"
                    >
                      Ver plan Campus Pro
                      <Icon name="arrow" className="h-4 w-4" />
                    </Link>
                    <p className="mt-2.5 text-center text-[11px] font-semibold text-slate-300">
                      Sin permanencia ni comisiones por venta. Cancela en 1 clic.
                    </p>
                  </div>
                )}
              </article>
            );
          })}
        </div>
      </ScrollReveal>
    </section>
  );
}
