"use client";

import { useState, type KeyboardEvent, type TouchEvent } from "react";
import Image from "next/image";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { cn } from "@/lib/utils/cn";

interface FeaturedItem {
  id: string;
  title: string;
  category: string;
  verifiedLabel: string;
  seller: string;
  campus: string;
  description: string;
  payments: string;
  rating: string;
  price: string;
  image: string;
  imageAlt: string;
}

const FEATURED_ITEMS: readonly FeaturedItem[] = [
  {
    id: "calc-casio",
    title: "Calculadora Casio fx-991LAX ClassWiz",
    category: "Electrónica",
    verifiedLabel: "Verificada .edu",
    seller: "Mateo Quispe",
    campus: "Sede Central",
    description:
      "Impecable para Cálculo, Física y Estadística. Incluye tapa protectora y pila nueva lista para exámenes.",
    payments: "Yape · Plin · Efectivo",
    rating: "4.9",
    price: "S/ 75.00",
    image: "/assets/campus-study-desk.jpg",
    imageAlt: "Calculadora científica y cuadernos sobre escritorio universitario",
  },
  {
    id: "pack-libros",
    title: "Pack Cálculo + Física Universitaria Sears",
    category: "Libros",
    verifiedLabel: "Tienda Verificada",
    seller: "Valeria Mendoza",
    campus: "Pabellón B",
    description:
      "Edición completa sin subrayados con solucionario digital incluido. Entrega inmediata en biblioteca o cafetería.",
    payments: "Yape · Plin · Efectivo",
    rating: "4.8",
    price: "S/ 62.00",
    image: "/assets/campus-library.jpg",
    imageAlt: "Libros universitarios en mesa de biblioteca del campus",
  },
  {
    id: "kit-lab",
    title: "Kit Arduino Uno + Protoboard y Sensores",
    category: "Laboratorio",
    verifiedLabel: "Verificada .edu",
    seller: "Diego Paredes",
    campus: "Facultad Ingeniería",
    description:
      "Probado en taller de Electrónica. Trae cables jumper, resistencias, LEDs y sensor ultrasónico en estuche.",
    payments: "Yape · Plin · Efectivo",
    rating: "5.0",
    price: "S/ 89.00",
    image: "/assets/campus-meetup.jpg",
    imageAlt: "Estudiantes coordinando entrega de materiales en el campus",
  },
  {
    id: "bata-quimica",
    title: "Mandil de Laboratorio + Lentes de Seguridad",
    category: "Indumentaria",
    verifiedLabel: "Tienda Verificada",
    seller: "Camila Rojas",
    campus: "Campus Salud",
    description:
      "Tela drill gruesa talla M, limpio y sin manchas. Ideal para prácticas de Química General y Biología.",
    payments: "Yape · Plin · Efectivo",
    rating: "4.7",
    price: "S/ 38.00",
    image: "/assets/campus-study-desk.jpg",
    imageAlt: "Materiales universitarios preparados para entrega en campus",
  },
];

function FeaturedCard({
  item,
  position,
  onFocusCard,
  isActiveMobile = false,
  disableMotion = false,
}: {
  item: FeaturedItem;
  position: "left" | "center" | "right" | "outside" | "mobile";
  onFocusCard?: () => void;
  isActiveMobile?: boolean;
  disableMotion?: boolean;
}) {
  const isCenter = position === "center";
  const isSide = position === "left" || position === "right";
  const isOutside = position === "outside";

  return (
    <article
      aria-hidden={isOutside || undefined}
      inert={isOutside || undefined}
      onClick={isSide ? onFocusCard : undefined}
      className={cn(
        "flex h-full flex-col justify-between rounded-2xl border bg-surface-elevated p-4 will-change-transform motion-reduce:transition-none motion-reduce:transform-none sm:p-5",
        disableMotion
          ? "transition-none"
          : "transition-[transform,opacity,filter,background-color,border-color,box-shadow] duration-[360ms] [transition-timing-function:var(--ease-out)]",
        isCenter &&
          "relative z-20 scale-100 border-[#be123c]/35 opacity-100 blur-0 shadow-2xl ring-1 ring-[#be123c]/15 dark:border-white/20 dark:ring-white/10",
        isSide &&
          "z-10 cursor-pointer scale-[0.86] border-subtle opacity-80 blur-0 shadow-[var(--shadow-card)] [@media(hover:hover)_and_(pointer:fine)]:hover:scale-[0.89] [@media(hover:hover)_and_(pointer:fine)]:hover:opacity-95 [@media(hover:hover)_and_(pointer:fine)]:hover:shadow-[var(--shadow-float)]",
        isOutside &&
          "pointer-events-none z-0 scale-[0.80] border-subtle opacity-0 blur-[2px]",
        position === "mobile" &&
          (isActiveMobile
            ? "scale-100 border-subtle opacity-100 shadow-[var(--shadow-float)]"
            : "scale-[0.90] border-subtle opacity-75 shadow-[var(--shadow-card)]"),
      )}
    >
      <div>
        <div className="relative aspect-[16/10] w-full overflow-hidden rounded-xl bg-surface-muted">
          <Image
            src={item.image}
            alt={item.imageAlt}
            fill
            sizes="(max-width: 1024px) 84vw, 32vw"
            className="object-cover"
          />

          <div className="absolute inset-x-2.5 top-2.5 flex items-center justify-between gap-2">
            <span className="rounded-full bg-[#111827]/85 px-2.5 py-1 text-[11px] font-bold text-white backdrop-blur-md">
              {item.category}
            </span>
            <span className="inline-flex items-center gap-1 rounded-full border border-subtle bg-surface-elevated/95 px-2.5 py-1 text-[11px] font-bold text-[var(--accent-emerald)] shadow-sm backdrop-blur-md">
              <Icon name="shield" className="h-3 w-3" />
              {item.verifiedLabel}
            </span>
          </div>
        </div>

        <div className="mt-4 flex items-start justify-between gap-3">
          <div className="min-w-0">
            <h3 className="display line-clamp-1 text-base font-bold text-ink sm:text-lg">
              {item.title}
            </h3>
            <p className="mt-0.5 truncate text-xs font-semibold text-ink-muted">
              {item.seller} · {item.campus}
            </p>
          </div>

          <span className="tabular inline-flex shrink-0 items-center gap-1 rounded-full bg-[var(--badge-amber-bg)] px-2 py-0.5 text-xs font-bold text-[var(--badge-amber-text)]">
            <Icon name="star" className="h-3.5 w-3.5 fill-amber-400 text-amber-500" />
            {item.rating}
          </span>
        </div>

        <p className="mt-2.5 line-clamp-2 text-xs leading-5 text-ink-secondary sm:text-sm">
          {item.description}
        </p>

        <p className="mt-3 text-[11px] font-semibold text-[var(--accent-emerald)]">{item.payments}</p>
      </div>

      <div className="mt-4 flex items-center justify-between gap-3 border-t border-subtle pt-3.5">
        <span className="tabular display text-xl font-bold text-ink">{item.price}</span>
        <Link
          href="/explorar"
          className="inline-flex h-10 items-center gap-1.5 rounded-xl bg-[#be123c] px-4 text-xs font-bold text-white shadow-sm transition-[transform,background-color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.98] [@media(hover:hover)_and_(pointer:fine)]:hover:bg-[#9f1239]"
        >
          Ver en catálogo
          <Icon name="arrow" className="h-3.5 w-3.5" />
        </Link>
      </div>
    </article>
  );
}

const DESKTOP_TRACK = [
  FEATURED_ITEMS[FEATURED_ITEMS.length - 2],
  FEATURED_ITEMS[FEATURED_ITEMS.length - 1],
  ...FEATURED_ITEMS,
  FEATURED_ITEMS[0],
  FEATURED_ITEMS[1],
] as const;

export function FeaturedCarousel() {
  const total = FEATURED_ITEMS.length;
  // Índice dentro de DESKTOP_TRACK: los ítems reales viven en [2 .. total + 1]
  const [slot, setSlot] = useState(3);
  const [isSnapping, setIsSnapping] = useState(false);
  const [touchStartX, setTouchStartX] = useState<number | null>(null);

  const activeIndex = (((slot - 2) % total) + total) % total;

  function goPrev() {
    setIsSnapping(false);
    setSlot((prev) => (prev <= 1 ? total + 1 : prev - 1));
  }

  function goNext() {
    setIsSnapping(false);
    setSlot((prev) => (prev >= total + 2 ? 2 : prev + 1));
  }

  function goToIndex(idx: number) {
    setIsSnapping(false);
    setSlot(idx + 2);
  }

  function handleTrackTransitionEnd() {
    if (slot >= total + 2) {
      setIsSnapping(true);
      setSlot(2);
      requestAnimationFrame(() => {
        requestAnimationFrame(() => setIsSnapping(false));
      });
    } else if (slot <= 1) {
      setIsSnapping(true);
      setSlot(total + 1);
      requestAnimationFrame(() => {
        requestAnimationFrame(() => setIsSnapping(false));
      });
    }
  }

  function handleKeyDown(e: KeyboardEvent<HTMLElement>) {
    if (e.key === "ArrowLeft") {
      e.preventDefault();
      goPrev();
    } else if (e.key === "ArrowRight") {
      e.preventDefault();
      goNext();
    }
  }

  function handleTouchStart(e: TouchEvent<HTMLDivElement>) {
    setTouchStartX(e.touches[0]?.clientX ?? null);
  }

  function handleTouchEnd(e: TouchEvent<HTMLDivElement>) {
    if (touchStartX === null) return;
    const endX = e.changedTouches[0]?.clientX ?? touchStartX;
    const delta = endX - touchStartX;
    if (delta > 40) goPrev();
    if (delta < -40) goNext();
    setTouchStartX(null);
  }

  return (
    <section
      aria-labelledby="featured-heading"
      aria-roledescription="carousel"
      onKeyDown={handleKeyDown}
      className="bg-campus-mint py-14 md:py-20"
    >
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
          <div className="max-w-2xl">
            <h2
              id="featured-heading"
              className="display text-3xl font-bold tracking-tight text-ink md:text-4xl"
            >
              Destacados en tu campus hoy
            </h2>
            <p className="mt-2.5 text-sm leading-6 text-ink-secondary md:text-base">
              Publicaciones recientes de estudiantes verificados listas para entregar entre clases.
            </p>
          </div>

          <Link
            href="/explorar"
            className="inline-flex items-center gap-1.5 text-sm font-bold text-[var(--accent-crimson)] underline decoration-2 underline-offset-4 transition-colors hover:text-ink"
          >
            Explorar todo el catálogo
            <Icon name="arrow" className="h-4 w-4" />
          </Link>
        </div>

        {/* Desktop: Pista horizontal continua con desplazamiento lateral unificado */}
        <div className="mt-6 -mx-2 hidden overflow-hidden py-4 lg:block">
          <div
            onTransitionEnd={(e) => {
              if (e.target === e.currentTarget && e.propertyName === "transform") {
                handleTrackTransitionEnd();
              }
            }}
            className={cn(
              "flex items-stretch will-change-transform motion-reduce:transition-none",
              isSnapping
                ? "transition-none"
                : "transition-transform duration-[360ms] [transition-timing-function:var(--ease-out)]",
            )}
            style={{
              transform: `translate3d(-${(slot - 1) * (100 / 3)}%, 0, 0)`,
            }}
          >
            {DESKTOP_TRACK.map((item, idx) => {
              const position: "left" | "center" | "right" | "outside" =
                idx === slot
                  ? "center"
                  : idx === slot - 1
                    ? "left"
                    : idx === slot + 1
                      ? "right"
                      : "outside";

              const onFocusCard =
                position === "left" ? goPrev : position === "right" ? goNext : undefined;

              return (
                <div key={`${item.id}-${idx}`} className="w-1/3 shrink-0 px-2">
                  <FeaturedCard
                    item={item}
                    position={position}
                    onFocusCard={onFocusCard}
                    disableMotion={isSnapping}
                  />
                </div>
              );
            })}
          </div>
        </div>

        {/* Mobile / Tablet: 1 card centrada con peek lateral y swipe táctil */}
        <div
          className="mt-8 overflow-hidden px-5 sm:px-14 lg:hidden"
          onTouchStart={handleTouchStart}
          onTouchEnd={handleTouchEnd}
        >
          <div
            className="flex transition-transform duration-[360ms] [transition-timing-function:var(--ease-out)] motion-reduce:transition-none"
            style={{ transform: `translate3d(-${activeIndex * 100}%, 0, 0)` }}
          >
            {FEATURED_ITEMS.map((item, idx) => (
              <div key={item.id} className="w-full shrink-0 px-2">
                <FeaturedCard
                  item={item}
                  position="mobile"
                  isActiveMobile={idx === activeIndex}
                />
              </div>
            ))}
          </div>
        </div>

        {/* Controles accesibles + Dots */}
        <div className="mt-8 flex items-center justify-center gap-4">
          <button
            type="button"
            onClick={goPrev}
            aria-label="Producto anterior"
            className="grid h-10 w-10 place-items-center rounded-full border border-subtle bg-surface-elevated text-ink shadow-sm transition-[transform,background-color,box-shadow] duration-150 [transition-timing-function:var(--ease-out)] active:scale-[0.95] [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:shadow"
          >
            <Icon name="chevron" className="h-4 w-4 rotate-90" />
          </button>

          <div className="flex items-center gap-2" role="tablist" aria-label="Seleccionar destacado">
            {FEATURED_ITEMS.map((item, idx) => {
              const isSelected = idx === activeIndex;
              return (
                <button
                  key={item.id}
                  type="button"
                  role="tab"
                  aria-selected={isSelected}
                  aria-label={`Ver ${item.title}`}
                  onClick={() => goToIndex(idx)}
                  className={cn(
                    "h-2.5 rounded-full transition-[width,background-color] duration-200 [transition-timing-function:var(--ease-out)] motion-reduce:transition-none",
                    isSelected ? "w-7 bg-[#be123c]" : "w-2.5 bg-strong hover:bg-ink-muted",
                  )}
                />
              );
            })}
          </div>

          <button
            type="button"
            onClick={goNext}
            aria-label="Siguiente producto"
            className="grid h-10 w-10 place-items-center rounded-full border border-subtle bg-surface-elevated text-ink shadow-sm transition-[transform,background-color,box-shadow] duration-150 [transition-timing-function:var(--ease-out)] active:scale-[0.95] [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:shadow"
          >
            <Icon name="chevron" className="h-4 w-4 -rotate-90" />
          </button>
        </div>
      </ScrollReveal>
    </section>
  );
}
