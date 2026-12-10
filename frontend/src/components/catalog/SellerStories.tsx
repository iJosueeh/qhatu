"use client";

import { useState, type KeyboardEvent } from "react";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { cn } from "@/lib/utils/cn";

interface SellerStory {
  id: string;
  role: string;
  name: string;
  campus: string;
  planLabel: string;
  schedule: string;
  quote: string;
  highlight: string;
}

const STORIES: readonly SellerStory[] = [
  {
    id: "snacks",
    role: "Emprendimiento de snacks",
    name: "Lucía Fernández",
    campus: "Facultad de Administración · Sede Central",
    planLabel: "Qhatu Tienda",
    schedule: "Lun a Vie · 12:30 – 13:30 en Cafetería",
    quote:
      "Antes perdía pedidos entre decenas de mensajes en grupos de WhatsApp. Ahora mis compañeros reservan el sabor que quieren, llegan con su código y me pagan directo por Yape sin perder un sol en comisiones.",
    highlight: "Horarios recurrentes y variantes",
  },
  {
    id: "engineering",
    role: "Estudiante de Ingeniería",
    name: "Rodrigo Salcedo",
    campus: "Pabellón B · Ingeniería Mecatrónica",
    planLabel: "Plan Estudiante (S/ 0)",
    schedule: "Cambios de clase · Entrada de Pabellón",
    quote:
      "Publiqué mi calculadora gráfica y tres libros de ciclos pasados en cinco minutos. Al día siguiente ya los había entregado en la entrada del pabellón entre clases, después de que el comprador los probara en persona.",
    highlight: "Venta directa sin costo de envío",
  },
  {
    id: "print3d",
    role: "Impresión 3D y maquetas",
    name: "Taller Campus 3D",
    campus: "Facultad de Arquitectura",
    planLabel: "Qhatu Tienda",
    schedule: "Mar y Jue · 16:00 – 18:00 en Explanada",
    quote:
      "Poder mostrar tiempos reales de entrega dentro de la misma universidad nos dio confianza frente a clientes nuevos. Validar la cuenta con correo .edu marca la diferencia desde la primera reserva.",
    highlight: "Comunidad verificada .edu",
  },
] as const;

export function SellerStories() {
  const [activeIndex, setActiveIndex] = useState(0);
  const current = STORIES[activeIndex];

  function handleKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    if (e.key === "ArrowRight") {
      e.preventDefault();
      setActiveIndex((prev) => (prev + 1) % STORIES.length);
    } else if (e.key === "ArrowLeft") {
      e.preventDefault();
      setActiveIndex((prev) => (prev - 1 + STORIES.length) % STORIES.length);
    }
  }

  return (
    <section aria-labelledby="stories-heading" className="bg-campus-mint py-14 md:py-20">
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
          <div className="max-w-2xl">
            <h2
              id="stories-heading"
              className="display text-3xl font-bold tracking-tight text-ink md:text-4xl"
            >
              Así venden estudiantes y emprendimientos en su sede
            </h2>
            <p className="mt-2.5 text-sm leading-6 text-ink-secondary md:text-base">
              Desde liberar libros de ciclos anteriores hasta organizar entregas diarias entre
              clases.
            </p>
          </div>

          <span className="inline-flex w-fit items-center gap-1.5 rounded-full border border-subtle bg-surface-elevated px-3 py-1 text-[11px] font-semibold text-ink-muted shadow-sm">
            Casos ilustrativos de uso en campus
          </span>
        </div>

        <div className="mt-8 grid items-stretch gap-6 lg:grid-cols-12">
          <div
            role="tablist"
            aria-label="Perfiles de vendedores"
            onKeyDown={handleKeyDown}
            className="flex flex-col gap-3 lg:col-span-4"
          >
            {STORIES.map((story, idx) => {
              const isSelected = idx === activeIndex;
              return (
                <button
                  key={story.id}
                  type="button"
                  role="tab"
                  aria-selected={isSelected}
                  onClick={() => setActiveIndex(idx)}
                  className={cn(
                    "rounded-2xl border p-4 text-left transition-[background-color,border-color,box-shadow,transform] duration-150 [transition-timing-function:var(--ease-out)] active:scale-[0.99]",
                    isSelected
                      ? "border-[#be123c]/30 bg-surface-elevated shadow-[var(--shadow-float)] ring-1 ring-[#be123c]/15 dark:border-white/20 dark:ring-white/10"
                      : "border-subtle bg-surface-elevated/60 hover:bg-surface-elevated",
                  )}
                >
                  <div className="text-xs font-bold text-[var(--accent-crimson)]">{story.role}</div>
                  <div className="display mt-1 text-base font-bold text-ink">{story.name}</div>
                  <div className="mt-0.5 text-xs text-ink-muted">{story.campus}</div>
                </button>
              );
            })}
          </div>

          <article
            key={current.id}
            className="step-panel-enter flex flex-col justify-between rounded-2xl border border-subtle bg-surface-elevated p-6 shadow-[var(--shadow-float)] md:p-8 lg:col-span-8"
          >
            <div>
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className="inline-flex items-center gap-1.5 rounded-full bg-[var(--badge-crimson-bg)] px-3 py-1 text-xs font-bold text-[var(--badge-crimson-text)]">
                  {current.planLabel}
                </span>
                <span className="inline-flex items-center gap-1.5 text-xs font-semibold text-ink-secondary">
                  <Icon name="clock" className="h-3.5 w-3.5 text-[var(--accent-emerald)]" />
                  {current.schedule}
                </span>
              </div>

              <blockquote className="display mt-6 text-xl font-semibold leading-relaxed text-ink md:text-2xl">
                “{current.quote}”
              </blockquote>
            </div>

            <div className="mt-8 flex flex-wrap items-center justify-between gap-4 border-t border-subtle pt-5">
              <div>
                <div className="text-sm font-bold text-ink">{current.name}</div>
                <div className="text-xs text-ink-muted">{current.campus}</div>
              </div>

              <span className="inline-flex items-center gap-1.5 rounded-full bg-[var(--badge-emerald-bg)] px-3 py-1 text-xs font-bold text-[var(--badge-emerald-text)]">
                <Icon name="shield" className="h-3.5 w-3.5" />
                {current.highlight}
              </span>
            </div>
          </article>
        </div>
      </ScrollReveal>
    </section>
  );
}
