import Link from "next/link";
import { redirect } from "next/navigation";
import { ProductCard } from "@/components/catalog/ProductCard";
import { serverApiFetch } from "@/lib/api/server";
import type { PagedResponse, ProductListItemResponse } from "@/lib/api/types";

export const dynamic = "force-dynamic";

export default async function FavoritesPage() {
  const data = await serverApiFetch<PagedResponse<ProductListItemResponse>>(
    "/favorites?page=1&pageSize=40",
    { requireAuth: true, cache: "no-store" },
  );

  if (!data) {
    redirect("/auth/login");
  }

  return (
    <main className="mx-auto max-w-7xl px-4 py-8 md:px-6">
      <div className="flex items-end justify-between gap-4">
        <div>
          <span className="eyebrow">Guardados</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink md:text-3xl">
            Tus favoritos
          </h1>
        </div>
        <Link href="/#productos" className="btn-secondary">
          Explorar más
        </Link>
      </div>

      {data.items.length === 0 ? (
        <div className="mt-8 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
          <p className="font-bold text-ink">Aún no guardaste productos</p>
          <p className="mt-1 text-xs text-ink-muted">
            Toca el corazón en cualquier publicación para seguirla de cerca.
          </p>
        </div>
      ) : (
        <div className="mt-7 grid grid-cols-2 gap-3 md:grid-cols-3 md:gap-5 lg:grid-cols-4">
          {data.items.map((product) => (
            <ProductCard key={product.id} product={product} />
          ))}
        </div>
      )}
    </main>
  );
}
