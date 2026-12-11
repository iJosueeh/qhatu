"use client";

import { useState, type KeyboardEvent } from "react";
import Image from "next/image";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { cn } from "@/lib/utils/cn";

interface CampusSpot {
  id: string;
  name: string;
  peakHours: string;
  traffic: string;
  description: string;
  commonItems: readonly string[];
  image: string;
  imageAlt: string;
}

const SPOTS: readonly CampusSpot[] = [
  {
    id: "cafeteria",
    name: "Cafetería Central",
    peakHours: "12:30 – 14:15",
    traffic: "Afluencia alta · zona techada",
    description:
      "Ideal para recoger almuerzos, snacks y pedidos rápidos entre turnos. Mesas amplias y visibilidad total.",
    commonItems: ["Almuerzos y snacks", "Postres caseros", "Bebidas y café"],
    image: "/assets/campus-meetup.jpg",
    imageAlt: "Estudiantes realizando una entrega en la cafetería del campus",
  },
  {
    id: "hall",
    name: "Entrada de Pabellón",
    peakHours: "09:45 – 10:15 · 15:45 – 16:15",
    traffic: "Cambio de clase · acceso directo",
    description:
      "Punto rápido a la salida de aulas para entregar sin desviarte de tu siguiente clase.",
    commonItems: ["Calculadoras", "Guías impresas", "Kits de electrónica"],
    image: "/assets/campus-study-desk.jpg",
    imageAlt: "Materiales académicos y calculadora científica listos para entregar",
  },
  {
    id: "biblioteca",
    name: "Biblioteca",
    peakHours: "11:00 – 13:00 · 17:00 – 19:00",
    traffic: "Zona tranquila · mesas de estudio",
    description:
      "Perfecto para revisar libros página por página, probar dispositivos o verificar ediciones académicas.",
    commonItems: ["Libros universitarios", "Tablets y accesorios", "Apuntes"],
    image: "/assets/campus-library.jpg",
    imageAlt: "Zona de estudio y biblioteca universitaria del campus",
  },
  {
    id: "explanada",
    name: "Explanada Principal",
    peakHours: "13:00 – 15:00",
    traffic: "Espacio abierto · alto tránsito",
    description:
      "Punto amplio y céntrico para entregas de artículos voluminosos, maquetas o indumentaria.",
    commonItems: ["Maquetas y planos", "Mandiles y ropa", "Mochilas y estuches"],
    image: "/assets/campus-meetup.jpg",
    imageAlt: "Punto de encuentro abierto en el campus universitario",
  },
] as const;

export function CampusMeetupSpots() {
  const [activeIndex, setActiveIndex] = useState(0);
  const current = SPOTS[activeIndex];

  function handleKeyDown(e: KeyboardEvent<HTMLDivElement>) {
    if (e.key === "ArrowRight") {
      e.preventDefault();
      setActiveIndex((prev) => (prev + 1) % SPOTS.length);
    } else if (e.key === "ArrowLeft") {
      e.preventDefault();
      setActiveIndex((prev) => (prev - 1 + SPOTS.length) % SPOTS.length);
    }
  }

  return (
    <section aria-labelledby="spots-heading" className="bg-campus-mint py-14 md:py-20">
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
          <div className="max-w-2xl">
            <h2
              id="spots-heading"
              className="display text-3xl font-bold tracking-tight text-ink md:text-4xl"
            >
              Puntos públicos dentro de tu sede
            </h2>
            <p className="mt-2.5 text-sm leading-6 text-ink-secondary md:text-base">
              Todas las citas se coordinan en zonas transitadas del campus. Elige el punto que te
              quede de paso entre clases.
            </p>
          </div>

          <Link
            href="/seguridad"
            className="inline-flex items-center gap-1.5 text-sm font-bold text-[var(--accent-emerald)] underline decoration-2 underline-offset-4 hover:text-ink"
          >
            Ver protocolo de seguridad
            <Icon name="arrow" className="h-4 w-4" />
          </Link>
        </div>

        <div
          role="tablist"
          aria-label="Puntos de encuentro del campus"
          onKeyDown={handleTabKeyDown(handleKeyDown)}
          className="mt-8 flex flex-wrap gap-2.5"
        >
          {SPOTS.map((spot, idx) => {
            const isSelected = idx === activeIndex;
            return (
              <button
                key={spot.id}
                type="button"
                role="tab"
                aria-selected={isSelected}
                onClick={() => setActiveIndex(idx)}
                className={cn(
                  "inline-flex items-center gap-2 rounded-xl px-4 py-2.5 text-xs font-bold transition-[background-color,color,transform,box-shadow] duration-150 [transition-timing-function:var(--ease-out)] active:scale-[0.98] sm:text-sm",
                  isSelected
                    ? "bg-ink text-canvas shadow-md"
                    : "border border-subtle bg-surface-elevated text-ink-secondary shadow-sm hover:bg-surface-muted hover:text-ink",
                )}
              >
                <Icon
                  name="pin"
                  className={cn(
                    "h-4 w-4",
                    isSelected ? "text-[#fb7185] dark:text-[#be123c]" : "text-[var(--accent-emerald)]",
                  )}
                />
                {spot.name}
              </button>
            );
          })}
        </div>

        <div className="mt-6 grid items-center gap-8 rounded-2xl border border-subtle bg-surface-elevated p-5 shadow-[var(--shadow-float)] md:p-7 lg:grid-cols-12">
          <div className="relative aspect-[16/10] overflow-hidden rounded-xl bg-surface-muted lg:col-span-6">
            <Image
              src={current.image}
              alt={current.imageAlt}
              fill
              sizes="(max-width: 1024px) 92vw, 46vw"
              className="object-cover"
            />
            <div className="absolute bottom-3 left-3 right-3 flex flex-wrap items-center justify-between gap-2 rounded-xl border border-subtle bg-surface-elevated/90 px-3.5 py-2.5 backdrop-blur-md shadow-[var(--shadow-float)]">
              <span className="inline-flex items-center gap-1.5 text-xs font-bold text-ink">
                <Icon name="clock" className="h-4 w-4 text-[var(--accent-crimson)]" />
                <span className="tabular">{current.peakHours}</span>
              </span>
              <span className="rounded-full bg-[var(--badge-emerald-bg)] px-2.5 py-0.5 text-[11px] font-bold text-[var(--badge-emerald-text)]">
                {current.traffic}
              </span>
            </div>
          </div>

          <div key={current.id} className="step-panel-enter lg:col-span-6">
            <h3 className="display text-2xl font-bold text-ink">{current.name}</h3>
            <p className="mt-3 text-sm leading-6 text-ink-secondary md:text-base">
              {current.description}
            </p>

            <div className="mt-6">
              <p className="text-xs font-bold uppercase tracking-wider text-ink-muted">
                Entregas habituales aquí
              </p>
              <div className="mt-3 flex flex-wrap gap-2">
                {current.commonItems.map((item) => (
                  <span
                    key={item}
                    className="inline-flex items-center gap-1.5 rounded-full border border-subtle bg-canvas px-3 py-1.5 text-xs font-semibold text-ink"
                  >
                    <Icon name="check" className="h-3.5 w-3.5 text-[var(--accent-emerald)]" />
                    {item}
                  </span>
                ))}
              </div>
            </div>
          </div>
        </div>
      </ScrollReveal>
    </section>
  );
}

function handleTabKeyDown(handler: (e: KeyboardEvent<HTMLDivElement>) => void) {
  return handler;
}
