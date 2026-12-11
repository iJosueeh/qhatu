"use client";

import { useEffect, useState } from "react";
import Image from "next/image";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { SpotlightCard } from "@/components/ui/SpotlightCard";
import { cn } from "@/lib/utils/cn";

const AUTO_STEP_MS = 3200;

const STEPS = [
  {
    id: "verify",
    label: "Elige a un estudiante verificado",
    summary:
      "Todas las cuentas se registran con correo universitario .edu. Antes de reservar ves el nombre, la sede y los horarios del vendedor.",
    badge: "Verificación .edu",
    title: "Cuenta institucional validada",
    meta: "Acceso exclusivo para estudiantes activos",
    highlight: "Sin perfiles anónimos",
  },
  {
    id: "meet",
    label: "Reserva en un punto público del campus",
    summary:
      "Escoges un horario libre entre tus clases y un punto conocido dentro de tu sede, como la cafetería central o la entrada del pabellón.",
    badge: "S/ 0 envío",
    title: "Cafetería o entrada de tu pabellón",
    meta: "Horario elegido entre clases",
    highlight: "Entrega presencial",
  },
  {
    id: "pay",
    label: "Revisa en persona y paga al momento",
    summary:
      "Verificas el estado del producto frente al vendedor, confirmas la entrega con tu código y pagas por Yape, Plin o efectivo.",
    badge: "Contra revisión",
    title: "Confirmación con código de entrega",
    meta: "Yape · Plin · Efectivo",
    highlight: "0% comisión",
  },
] as const;

export function HowItWorks() {
  const [activeIndex, setActiveIndex] = useState(0);
  const [isPaused, setIsPaused] = useState(false);

  useEffect(() => {
    if (isPaused) return;
    if (
      typeof window !== "undefined" &&
      window.matchMedia("(prefers-reduced-motion: reduce)").matches
    ) {
      return;
    }

    const timer = setInterval(() => {
      if (document.visibilityState === "visible") {
        setActiveIndex((prev) => (prev + 1) % STEPS.length);
      }
    }, AUTO_STEP_MS);

    return () => clearInterval(timer);
  }, [isPaused]);

  function handleSelectStep(index: number) {
    setActiveIndex(index);
    setIsPaused(true);
  }

  const current = STEPS[activeIndex];

  return (
    <section
      aria-labelledby="how-heading"
      className="bg-campus-crimson py-16 text-white md:py-20"
    >
      <ScrollReveal className="mx-auto grid max-w-7xl items-center gap-10 px-4 md:px-6 lg:grid-cols-12">
        <div className="lg:col-span-6">
          <h2
            id="how-heading"
            className="display text-3xl font-bold tracking-tight text-white md:text-4xl"
          >
            Cómo compras entre clases
          </h2>
          <p className="mt-3 max-w-xl text-sm leading-6 text-rose-100 md:text-base">
            Coordinas un punto público dentro de tu sede, revisas el producto en persona y pagas
            recién cuando estás conforme.
          </p>

          <ol
            className="mt-7 space-y-3"
            onMouseEnter={() => setIsPaused(true)}
            onFocusCapture={() => setIsPaused(true)}
          >
            {STEPS.map((step, index) => {
              const isSelected = index === activeIndex;
              return (
                <li key={step.id}>
                  <button
                    type="button"
                    aria-pressed={isSelected}
                    onClick={() => handleSelectStep(index)}
                    className={cn(
                      "relative w-full overflow-hidden rounded-2xl border p-4 text-left transition-[border-color,background-color,box-shadow] duration-150 [transition-timing-function:var(--ease-out)]",
                      isSelected
                        ? "border-subtle bg-surface-elevated text-ink shadow-xl"
                        : "border-white/20 bg-crimson-subtle/60 text-white hover:border-white/45 hover:bg-crimson-subtle/85",
                    )}
                  >
                    <div className="flex items-center justify-between gap-3">
                      <h3
                        className={cn(
                          "display text-base font-bold",
                          isSelected ? "text-ink" : "text-white",
                        )}
                      >
                        {index + 1}. {step.label}
                      </h3>
                      <span
                        className={cn(
                          "h-2.5 w-2.5 shrink-0 rounded-full transition-colors",
                          isSelected ? "bg-[#be123c]" : "bg-rose-200/60",
                        )}
                      />
                    </div>
                    <p
                      className={cn(
                        "mt-1.5 text-xs leading-5 md:text-sm",
                        isSelected ? "text-ink-secondary" : "text-rose-100",
                      )}
                    >
                      {step.summary}
                    </p>

                    {isSelected && !isPaused && (
                      <span
                        key={activeIndex}
                        aria-hidden="true"
                        className="step-progress-bar absolute inset-x-0 bottom-0 h-1 bg-[#be123c]"
                      />
                    )}
                  </button>
                </li>
              );
            })}
          </ol>
        </div>

        <div className="lg:col-span-6">
          <SpotlightCard
            spotlightColor="rgba(190, 18, 60, 0.22)"
            className="select-none overflow-hidden rounded-2xl border border-white/15 bg-[#111827] p-5 text-white shadow-xl md:p-6"
          >
            <div className="relative aspect-[16/9] overflow-hidden rounded-xl border border-white/10 bg-slate-800">
              <Image
                src="/assets/campus-meetup.jpg"
                alt="Dos estudiantes universitarios realizando una entrega presencial en la cafetería del campus"
                fill
                sizes="(max-width: 1024px) 92vw, 45vw"
                className="object-cover"
              />
            </div>

            <div key={current.id} className="step-panel-enter mt-5">
              <div className="flex items-center justify-between gap-2">
                <span className="inline-flex items-center gap-1.5 rounded-full border border-[#10b981]/40 bg-[#10b981]/15 px-3 py-1 text-xs font-bold text-[#34d399]">
                  {current.badge}
                </span>
                <span className="text-xs font-semibold text-slate-300">
                  Paso {activeIndex + 1} de {STEPS.length}
                </span>
              </div>

              <div className="mt-4 rounded-xl border border-slate-700/70 bg-slate-800/80 p-4">
                <div className="flex items-start justify-between gap-4">
                  <div>
                    <p className="display text-lg font-bold text-white">{current.title}</p>
                    <p className="mt-1 text-xs text-slate-300 md:text-sm">{current.meta}</p>
                  </div>
                  <span className="grid h-10 w-10 shrink-0 place-items-center rounded-xl border border-[#10b981]/30 bg-[#10b981]/15 text-[#34d399]">
                    <Icon
                      name={activeIndex === 0 ? "shield" : activeIndex === 1 ? "pin" : "qr"}
                      className="h-5 w-5"
                    />
                  </span>
                </div>

                <div className="mt-4 flex items-center justify-between border-t border-slate-700/70 pt-3 text-xs">
                  <span className="text-slate-300">En tu campus</span>
                  <span className="tabular font-bold text-[#fbbf24]">{current.highlight}</span>
                </div>
              </div>
            </div>

            <div className="mt-4 grid grid-cols-3 gap-2 text-center text-[11px] font-medium text-slate-300">
              <div className="rounded-xl border border-slate-700/70 bg-slate-800/60 px-2 py-2">
                Cafetería central
              </div>
              <div className="rounded-xl border border-slate-700/70 bg-slate-800/60 px-2 py-2">
                Entrada del pabellón
              </div>
              <div className="rounded-xl border border-slate-700/70 bg-slate-800/60 px-2 py-2">
                Biblioteca
              </div>
            </div>
          </SpotlightCard>
        </div>
      </ScrollReveal>
    </section>
  );
}
