import Link from "next/link";
import { redirect } from "next/navigation";
import { Badge } from "@/components/ui/Badge";
import { Card, CardBody } from "@/components/ui/Card";
import { serverApiFetch } from "@/lib/api/server";
import type { CurrentUserResponse, PagedResponse, ProductListItemResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";

export const dynamic = "force-dynamic";

export default async function SellerProductsPage() {
  const me = await serverApiFetch<CurrentUserResponse>("/auth/me", {
    requireAuth: true,
    cache: "no-store",
  });

  if (!me) {
    redirect("/auth/login?next=/seller/products");
  }

  const catalog = await serverApiFetch<PagedResponse<ProductListItemResponse>>(
    "/products?page=1&pageSize=100",
    { requireAuth: true, cache: "no-store" },
  );

  const mine = (catalog?.items ?? []).filter((p) => p.sellerId === me.userId);

  return (
    <main className="mx-auto max-w-5xl px-4 py-8 md:px-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <span className="eyebrow">Panel vendedor</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink md:text-3xl">
            Mis publicaciones
          </h1>
        </div>
        <div className="flex gap-2">
          <Link href="/seller/plan" className="btn-secondary">
            Plan
          </Link>
          <Link href="/seller/availabilities" className="btn-secondary">
            Horarios
          </Link>
          <Link href="/seller/products/new" className="btn-primary">
            Nueva publicación
          </Link>
        </div>
      </div>

      {mine.length === 0 ? (
        <div className="mt-8 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
          <p className="font-bold text-ink">Aún no tienes publicaciones activas</p>
        </div>
      ) : (
        <div className="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {mine.map((product) => (
            <Card key={product.id}>
              <CardBody className="space-y-3">
                <div className="flex items-center justify-between">
                  <Badge variant={product.status === "Active" ? "emerald" : "amber"}>
                    {product.status}
                  </Badge>
                  <span className="text-xs text-ink-muted">Stock: {product.stock}</span>
                </div>
                <h2 className="line-clamp-2 text-sm font-bold text-ink">{product.title}</h2>
                <div className="tabular text-base font-bold text-ink">
                  {formatPen(product.price)}
                </div>
                <Link
                  href={`/seller/products/${product.id}/edit`}
                  className="btn-secondary w-full"
                >
                  Editar y fotos
                </Link>
              </CardBody>
            </Card>
          ))}
        </div>
      )}
    </main>
  );
}
