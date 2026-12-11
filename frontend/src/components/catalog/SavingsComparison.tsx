"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { cn } from "@/lib/utils/cn";

const MIN_AMOUNT = 15;
const MAX_AMOUNT = 250;
const TWEEN_DURATION_MS = 300;

const PRESETS = [
  { label: "Snacks", amount: 25 },
  { label: "Libros", amount: 60 },
  { label: "Calculadora", amount: 120 },
] as const;

const COMPARISON_ROWS = [
  {
    feature: "Comisión por venta",
    qhatu: "0% siempre",
    delivery: "~22% por pedido",
    chats: "0% (sin orden)",
  },
  {
    feature: "Costo de envío",
    qhatu: "S/ 0 (en campus)",
    delivery: "S/ 6 a S/ 12",
    chats: "A coordinar",
  },
  {
    feature: "Quiénes participan",
    qhatu: "Solo estudiantes con correo universitario",
    delivery: "Público abierto",
    chats: "Perfiles sin validar",
  },
  {
    feature: "Gestión de entregas",
    qhatu: "Horarios fijos y código de entrega",
    delivery: "Repartidor externo",
    chats: "Mensajes sueltos",
  },
] as const;

export function SavingsComparison() {
  const [saleAmount, setSaleAmount] = useState(60);
  const [displayAmount, setDisplayAmount] = useState(60);
  const [isDragging, setIsDragging] = useState(false);

  const rafRef = useRef<number | null>(null);
  const currentDisplayRef = useRef(60);

  useEffect(() => {
    return () => {
      if (rafRef.current !== null) {
        cancelAnimationFrame(rafRef.current);
      }
    };
  }, []);

  function animateTo(target: number) {
    if (rafRef.current !== null) {
      cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }

    setSaleAmount(target);

    if (
      typeof window !== "undefined" &&
      window.matchMedia("(prefers-reduced-motion: reduce)").matches
    ) {
      currentDisplayRef.current = target;
      setDisplayAmount(target);
      return;
    }

    const from = currentDisplayRef.current;
    if (Math.abs(target - from) < 0.01) {
      currentDisplayRef.current = target;
      setDisplayAmount(target);
      return;
    }

    const startTime = performance.now();

    const tick = (now: number) => {
      const elapsed = now - startTime;
      const progress = Math.min(elapsed / TWEEN_DURATION_MS, 1);
      // Curva cúbica ease-out equivalente a cubic-bezier(0.23, 1, 0.32, 1)
      const eased = 1 - Math.pow(1 - progress, 3);
      const next = from + (target - from) * eased;

      currentDisplayRef.current = next;
      setDisplayAmount(next);

      if (progress < 1) {
        rafRef.current = requestAnimationFrame(tick);
      } else {
        currentDisplayRef.current = target;
        setDisplayAmount(target);
        rafRef.current = null;
      }
    };

    rafRef.current = requestAnimationFrame(tick);
  }

  function handleSliderChange(next: number) {
    if (rafRef.current !== null) {
      cancelAnimationFrame(rafRef.current);
      rafRef.current = null;
    }
    setSaleAmount(next);
    currentDisplayRef.current = next;
    setDisplayAmount(next);
  }

  const deliveryFeeRate = 0.22;
  const deliveryNet = displayAmount * (1 - deliveryFeeRate);
  const directSavings = displayAmount * deliveryFeeRate;
  const sliderProgress = Math.min(
    1,
    Math.max(0, (displayAmount - MIN_AMOUNT) / (MAX_AMOUNT - MIN_AMOUNT)),
  );

  return (
    <section aria-labelledby="comparison-heading" className="bg-surface py-14 md:py-20">
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="max-w-2xl">
          <h2
            id="comparison-heading"
            className="display text-3xl font-bold tracking-tight text-ink md:text-4xl"
          >
            Quédate con el 100% de cada venta
          </h2>
          <p className="mt-3 text-sm leading-6 text-ink-secondary md:text-base">
            Simula cuánto recibes en Qhatu frente a una app de delivery tradicional (referencial
            ~22% de comisión) y compáralo con coordinar por chats sueltos.
          </p>
        </div>

        <div className="mt-10 grid items-start gap-8 lg:grid-cols-12">
          {/* Simulador de ganancia neta */}
          <div className="flex flex-col justify-between rounded-2xl border border-subtle bg-canvas p-6 shadow-[var(--shadow-card)] lg:col-span-5">
            <div>
              <div className="flex items-center justify-between gap-3">
                <label
                  htmlFor="sale-amount-range"
                  className="text-sm font-bold text-ink"
                >
                  Monto de tu venta
                </label>
                <span className="tabular display text-2xl font-bold text-[var(--accent-crimson)]">
                  S/ {displayAmount.toFixed(2)}
                </span>
              </div>

              {/* Slider sincronizado con pista GPU + thumb accesible */}
              <div className="relative mt-4 flex h-7 items-center select-none">
                <div className="relative h-2 w-full overflow-hidden rounded-full bg-surface-muted">
                  <div
                    className="h-full w-full origin-left rounded-full bg-[#be123c] will-change-transform"
                    style={{ transform: `scaleX(${sliderProgress})` }}
                  />
                </div>

                <div
                  aria-hidden="true"
                  className={cn(
                    "pointer-events-none absolute top-1/2 h-5 w-5 -translate-x-1/2 -translate-y-1/2 rounded-full border-2 border-white bg-[#be123c] shadow-md transition-[transform,box-shadow] duration-150 [transition-timing-function:var(--ease-out)] dark:border-slate-900",
                    isDragging ? "scale-115 ring-4 ring-[#be123c]/25" : "scale-100",
                  )}
                  style={{ left: `${sliderProgress * 100}%` }}
                />

                <input
                  id="sale-amount-range"
                  type="range"
                  min={MIN_AMOUNT}
                  max={MAX_AMOUNT}
                  step={5}
                  value={saleAmount}
                  onPointerDown={() => setIsDragging(true)}
                  onPointerUp={() => setIsDragging(false)}
                  onPointerCancel={() => setIsDragging(false)}
                  onBlur={() => setIsDragging(false)}
                  onChange={(e) => handleSliderChange(Number(e.target.value))}
                  className="absolute inset-0 h-full w-full cursor-pointer opacity-0"
                />
              </div>

              <div className="mt-4 flex flex-wrap gap-2">
                {PRESETS.map((preset) => {
                  const isActive = saleAmount === preset.amount;
                  return (
                    <button
                      key={preset.label}
                      type="button"
                      aria-pressed={isActive}
                      onClick={() => animateTo(preset.amount)}
                      className={cn(
                        "rounded-full border px-3 py-1.5 text-xs font-bold transition-[background-color,color,border-color,transform,box-shadow] duration-200 [transition-timing-function:var(--ease-out)] active:scale-[0.97]",
                        isActive
                          ? "border-ink bg-ink text-canvas shadow-sm"
                          : "border-subtle bg-surface-elevated text-ink-secondary hover:border-strong hover:bg-surface-muted",
                      )}
                    >
                      {preset.label} · S/ {preset.amount}
                    </button>
                  );
                })}
              </div>

              <div className="mt-6 space-y-3">
                <div className="flex items-center justify-between rounded-xl border border-[var(--badge-emerald-border)] bg-surface-elevated p-4 shadow-sm">
                  <div>
                    <div className="text-xs font-bold text-[var(--accent-emerald)]">Recibes en Qhatu</div>
                    <div className="text-[11px] font-medium text-ink-muted">
                      0% comisión · S/ 0 envío
                    </div>
                  </div>
                  <div className="tabular display text-2xl font-bold text-ink">
                    S/ {displayAmount.toFixed(2)}
                  </div>
                </div>

                <div className="flex items-center justify-between rounded-xl border border-subtle bg-surface-elevated/70 p-4">
                  <div>
                    <div className="text-xs font-bold text-ink-secondary">En app de delivery</div>
                    <div className="text-[11px] font-medium text-ink-muted">
                      Descuento referencial ~22%
                    </div>
                  </div>
                  <div className="tabular display text-xl font-bold text-ink-muted">
                    S/ {deliveryNet.toFixed(2)}
                  </div>
                </div>
              </div>
            </div>

            <div className="mt-6 flex flex-wrap items-center justify-between gap-3 border-t border-subtle pt-4">
              <span className="tabular inline-flex items-center gap-1.5 rounded-full bg-[var(--badge-emerald-bg)] px-3 py-1 text-xs font-bold text-[var(--badge-emerald-text)]">
                + S/ {directSavings.toFixed(2)} más para ti
              </span>
              <Link
                href="/seller/products/new"
                className="inline-flex items-center gap-1.5 text-xs font-bold text-[var(--accent-crimson)] underline decoration-2 underline-offset-4 hover:text-ink"
              >
                Publicar gratis
                <Icon name="arrow" className="h-3.5 w-3.5" />
              </Link>
            </div>
          </div>

          {/* Tabla comparativa */}
          <div className="self-start overflow-hidden rounded-2xl border border-subtle bg-surface-elevated shadow-[var(--shadow-float)] lg:col-span-7">
            <div className="overflow-x-auto">
              <table className="w-full min-w-[520px] border-collapse text-left">
                <thead>
                  <tr className="border-b border-subtle bg-surface-muted/80">
                    <th className="px-5 py-4 text-xs font-bold uppercase tracking-wider text-ink-muted">
                      Criterio
                    </th>
                    <th className="bg-[var(--badge-crimson-bg)] px-5 py-4 text-xs font-bold uppercase tracking-wider text-[var(--badge-crimson-text)]">
                      Qhatu
                    </th>
                    <th className="px-5 py-4 text-xs font-bold uppercase tracking-wider text-ink-secondary">
                      Apps delivery
                    </th>
                    <th className="px-5 py-4 text-xs font-bold uppercase tracking-wider text-ink-secondary">
                      Chats / Grupos
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-subtle text-sm">
                  {COMPARISON_ROWS.map((row) => (
                    <tr key={row.feature}>
                      <td className="px-5 py-4 font-semibold text-ink">{row.feature}</td>
                      <td className="bg-[var(--badge-crimson-bg)]/45 px-5 py-4 font-bold text-[var(--accent-emerald)]">
                        <span className="inline-flex items-center gap-1.5">
                          <Icon name="check" className="h-4 w-4 shrink-0" />
                          {row.qhatu}
                        </span>
                      </td>
                      <td className="px-5 py-4 text-ink-secondary">{row.delivery}</td>
                      <td className="px-5 py-4 text-ink-secondary">{row.chats}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </div>
      </ScrollReveal>
    </section>
  );
}
