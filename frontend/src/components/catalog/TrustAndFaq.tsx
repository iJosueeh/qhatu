import Image from "next/image";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { ScrollReveal } from "@/components/ui/ScrollReveal";
import { FaqAccordion } from "./FaqAccordion";

const FAQS = [
  {
    q: "¿Cuándo y cómo pago mi compra?",
    a: "Pagas recién cuando te encuentras con el vendedor en el campus y revisas que el producto esté tal como se publicó. Puedes pagar por Yape, Plin o efectivo.",
  },
  {
    q: "¿Cobran comisión por publicar o vender?",
    a: "No. Publicar artículos personales en Qhatu es gratis y mantenemos 0% de comisión en las ventas entre estudiantes dentro de la universidad.",
  },
  {
    q: "¿Es seguro encontrarse con otro estudiante?",
    a: "Todas las cuentas pasan por validación con correo universitario .edu y las citas se programan únicamente en puntos públicos y transitados de tu sede.",
  },
  {
    q: "¿Qué pasa si se cruza una clase y no puedo ir a la cita?",
    a: "Puedes cancelar o reprogramar desde la sección Citas antes de la hora acordada para liberar el producto sin penalidad.",
  },
  {
    q: "¿Cómo protegen mi correo .edu y mis datos personales?",
    a: "Tu información se trata conforme a la Ley N.° 29733 únicamente para verificar tu comunidad universitaria y coordinar entregas. Nunca vendemos ni cedemos datos .edu a terceros.",
  },
] as const;

export function TrustAndFaq() {
  return (
    <section
      aria-labelledby="trust-faq-heading"
      className="bg-surface py-14 md:py-20"
    >
      <ScrollReveal className="mx-auto max-w-7xl px-4 md:px-6">
        <div className="grid items-start gap-10 lg:grid-cols-12 lg:gap-12">
        <div className="lg:col-span-5">
          <h2
            id="trust-faq-heading"
            className="display text-3xl font-bold leading-tight text-ink md:text-4xl"
          >
            Por qué comprar en Qhatu y dudas frecuentes
          </h2>
          <p className="mt-4 text-sm leading-6 text-ink-secondary md:text-base">
            Hecho para resolver compras dentro de la universidad sin pagar delivery ni coordinar con
            desconocidos fuera del campus.
          </p>

          <div className="relative mt-6 aspect-[16/10] overflow-hidden rounded-2xl border border-subtle bg-surface-muted shadow-[var(--shadow-float)]">
            <Image
              src="/assets/campus-library.jpg"
              alt="Biblioteca y zona de estudio de campus universitario donde se realizan entregas presenciales de Qhatu"
              fill
              sizes="(max-width: 1024px) 92vw, 40vw"
              className="object-cover"
            />
          </div>

          <div className="mt-6 flex flex-wrap items-center gap-5">
            <Link
              href="/seguridad"
              className="inline-flex items-center gap-2 text-sm font-bold text-[var(--accent-cobalt)] underline decoration-2 underline-offset-4 transition-colors hover:text-ink"
            >
              Leer guía de seguridad
              <Icon name="arrow" className="h-4 w-4" />
            </Link>
            <Link
              href="/reglas"
              className="inline-flex items-center gap-1.5 text-sm font-bold text-ink underline decoration-2 underline-offset-4 transition-colors hover:text-[var(--accent-crimson)]"
            >
              Reglas de uso
            </Link>
            <Link
              href="/privacidad"
              className="inline-flex items-center gap-1.5 text-sm font-bold text-ink-muted underline decoration-2 underline-offset-4 transition-colors hover:text-ink"
            >
              Privacidad
            </Link>
          </div>
        </div>

        <div className="lg:col-span-7">
          <FaqAccordion items={FAQS} />
        </div>
        </div>
      </ScrollReveal>
    </section>
  );
}
