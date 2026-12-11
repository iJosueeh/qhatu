import Image from "next/image";
import Link from "next/link";
import { Icon, type IconName } from "@/components/ui/Icon";

function CampusBadge({
  icon,
  title,
  sub,
  tone = "emerald",
  className = "",
}: {
  icon: IconName;
  title: string;
  sub: string;
  tone?: "emerald" | "amber" | "cobalt";
  className?: string;
}) {
  const iconTone =
    tone === "amber"
      ? "bg-[var(--badge-amber-bg)] text-[var(--badge-amber-text)]"
      : tone === "cobalt"
        ? "bg-[var(--badge-cobalt-bg)] text-[var(--badge-cobalt-text)]"
        : "bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]";

  const subTone =
    tone === "amber"
      ? "font-semibold text-[var(--accent-emerald)]"
      : tone === "cobalt"
        ? "font-semibold text-[var(--accent-cobalt)]"
        : "text-ink-secondary";

  return (
    <div
      className={`flex items-center gap-2.5 rounded-xl border border-subtle bg-surface-elevated/90 p-2.5 backdrop-blur-md shadow-[var(--shadow-float)] sm:p-3 ${className}`}
    >
      <span
        className={`grid h-8 w-8 shrink-0 place-items-center rounded-lg sm:h-9 sm:w-9 ${iconTone}`}
      >
        <Icon name={icon} className="h-4 w-4 sm:h-5 sm:w-5" />
      </span>
      <div className="min-w-0">
        <div className="truncate text-[11px] font-bold text-ink sm:text-xs">{title}</div>
        <div className={`truncate text-[10px] sm:text-[11px] ${subTone}`}>{sub}</div>
      </div>
    </div>
  );
}

const TRUST_PILLS = [
  "Cuentas validadas con .edu",
  "Puntos públicos del campus",
  "0% comisión por venta",
];

export function Hero() {
  return (
    <section
      aria-labelledby="hero-heading"
      className="bg-pixel-grid relative overflow-hidden"
    >
      <div className="relative mx-auto grid max-w-[1400px] grid-cols-1 items-center gap-8 px-4 py-10 sm:px-6 md:py-14 lg:min-h-[calc(100svh-7.5rem)] lg:grid-cols-12 lg:gap-10 lg:px-10 lg:py-16">
        <div className="relative z-10 lg:col-span-6">
          <div className="hero-reveal inline-flex items-center gap-2 rounded-full border border-[var(--badge-cobalt-border)] bg-[var(--badge-cobalt-bg)] px-3.5 py-1.5 text-xs font-bold text-[var(--badge-cobalt-text)]">
            <span className="h-2 w-2 rounded-full bg-[var(--accent-cobalt)]" />
            Solo con correo universitario .edu
          </div>

          <h1
            id="hero-heading"
            className="hero-reveal hero-reveal-delay-1 display mt-5 max-w-2xl text-[32px] font-bold leading-[1.14] tracking-[-0.02em] text-ink sm:text-5xl xl:text-[54px]"
          >
            Compra y vende en tu campus,{" "}
            <span className="text-[var(--accent-crimson)] underline decoration-[var(--accent-crimson)]/35 decoration-4 underline-offset-4">
              sin delivery ni esperas
            </span>
          </h1>

          <p className="hero-reveal hero-reveal-delay-2 mt-5 max-w-xl text-base leading-7 text-ink-secondary md:text-lg">
            Libros, calculadoras y materiales de laboratorio de estudiantes de tu misma universidad.
            Quedan en la cafetería o en la entrada de tu pabellón entre clases, revisas el producto y pagas al momento
            por Yape, Plin o efectivo.
          </p>

          <div className="hero-reveal hero-reveal-delay-2 mt-7 flex flex-col gap-3 sm:flex-row sm:items-center">
            <Link href="/explorar" className="btn-primary h-12 px-6 text-sm">
              Ver catálogo de hoy
              <Icon name="arrow" className="h-4 w-4" />
            </Link>
            <Link href="/seller/products/new" className="btn-secondary h-12 px-6 text-sm">
              <Icon name="plus" className="h-4 w-4 text-[var(--accent-crimson)]" />
              Publicar gratis
            </Link>
          </div>

          <div className="mt-7 flex flex-wrap gap-x-5 gap-y-2 text-[11px] font-semibold text-ink-secondary md:text-xs">
            {TRUST_PILLS.map((label) => (
              <span key={label} className="flex items-center gap-1.5">
                <span className="grid h-4 w-4 place-items-center rounded-full bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]">
                  <Icon name="check" className="h-3 w-3" />
                </span>
                {label}
              </span>
            ))}
          </div>
        </div>

        <div className="relative mx-auto w-full max-w-[460px] lg:col-span-6 lg:max-w-[540px]">
          <div className="hero-stage relative overflow-hidden rounded-3xl border border-subtle shadow-[var(--shadow-float)]">
            <div className="relative h-[320px] w-full sm:h-[420px] lg:h-[460px]">
              <Image
                src="/assets/qhatu-student.png"
                alt="Estudiante verificado de Qhatu"
                fill
                priority
                sizes="(max-width: 640px) 92vw, (max-width: 1024px) 75vw, 45vw"
                className="object-contain object-bottom pt-4"
              />
            </div>
          </div>

          {/* Badges posicionados en esquinas externas para nunca cubrir el rostro ni el sujeto */}
          <div className="mt-4 grid grid-cols-1 gap-2.5 sm:mt-0">
            <CampusBadge
              icon="shield"
              title="Correo .edu verificado"
              sub="Solo comunidad universitaria"
              tone="cobalt"
              className="sm:pointer-events-none sm:absolute sm:-left-6 sm:top-6 sm:z-20 sm:max-w-[225px]"
            />
            <CampusBadge
              icon="pin"
              title="Puntos públicos"
              sub="Cafetería, pabellón o biblioteca"
              tone="amber"
              className="sm:pointer-events-none sm:absolute sm:-right-6 sm:bottom-24 sm:z-20 sm:max-w-[225px]"
            />
            <CampusBadge
              icon="qr"
              title="Pago contra revisión"
              sub="Yape, Plin o efectivo"
              tone="emerald"
              className="sm:pointer-events-none sm:absolute sm:-bottom-4 sm:-left-4 sm:z-20 sm:max-w-[225px]"
            />
          </div>
        </div>
      </div>
    </section>
  );
}
