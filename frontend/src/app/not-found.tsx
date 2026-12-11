import Link from "next/link";

export default function NotFound() {
  return (
    <main className="mx-auto flex min-h-[calc(100vh-12rem)] max-w-xl flex-col items-center justify-center px-4 py-16 text-center">
      <span className="inline-block rounded-full border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] px-3 py-1 text-xs font-bold text-[var(--badge-crimson-text)]">
        404 · Página no encontrada
      </span>
      <h1 className="display mt-5 text-3xl font-bold text-ink md:text-4xl">
        No encontramos esta página en tu campus
      </h1>
      <p className="mt-3 text-sm leading-6 text-ink-secondary">
        Es posible que el enlace haya cambiado o el producto ya no esté disponible.
      </p>
      <div className="mt-7 flex flex-wrap justify-center gap-3">
        <Link href="/" className="btn-primary">
          Volver al inicio
        </Link>
        <Link href="/explorar" className="btn-secondary">
          Explorar catálogo
        </Link>
      </div>
    </main>
  );
}
