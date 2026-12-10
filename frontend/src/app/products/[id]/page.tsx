import Image from "next/image";
import Link from "next/link";
import { notFound } from "next/navigation";
import { FavoriteButton } from "@/components/catalog/FavoriteButton";
import { ProductActions } from "@/components/catalog/ProductActions";
import { Badge } from "@/components/ui/Badge";
import { Card, CardBody } from "@/components/ui/Card";
import { Icon } from "@/components/ui/Icon";
import { serverApiFetch } from "@/lib/api/server";
import type { ProductDetailResponse, SellerAvailabilityResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";

const DAY_NAMES = ["", "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom"];

export default async function ProductDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;

  const product = await serverApiFetch<ProductDetailResponse>(`/products/${id}`, {
    cache: "no-store",
  });

  if (!product || product.status === "Deleted") {
    notFound();
  }

  const availabilities =
    (await serverApiFetch<SellerAvailabilityResponse[]>(
      `/sellers/${product.sellerId}/availabilities?campusId=${product.campusId}`,
      { cache: "no-store" },
    )) ?? [];

  const activeSlots = availabilities.filter((a) => a.isActive);
  const sortedImages = [...product.images].sort((a, b) => a.sortOrder - b.sortOrder);
  const mainImage = sortedImages.find((img) => img.isPrimary) ?? sortedImages[0];
  const sellerInitial = product.sellerName.trim().charAt(0).toUpperCase() || "Q";

  return (
    <main className="mx-auto max-w-7xl px-4 py-7 md:px-6 md:py-10">
      <nav aria-label="Breadcrumb" className="mb-6 flex items-center gap-2 text-xs text-ink-muted">
        <Link href="/" className="hover:text-ink">
          Inicio
        </Link>
        <span>/</span>
        <span>{product.categoryName}</span>
        <span>/</span>
        <span className="truncate text-ink">{product.title}</span>
      </nav>

      <div className="grid gap-8 lg:grid-cols-12">
        <div className="lg:col-span-7">
          <div className="relative aspect-[4/3] overflow-hidden rounded-2xl border border-subtle bg-surface-elevated">
            {mainImage ? (
              <Image
                src={mainImage.publicUrl}
                alt={product.title}
                fill
                priority
                sizes="(max-width: 1024px) 100vw, 58vw"
                className="object-cover"
              />
            ) : (
              <div className="grid h-full w-full place-items-center text-sm text-ink-muted">
                Sin imágenes cargadas
              </div>
            )}
          </div>

          {sortedImages.length > 1 && (
            <div className="mt-3 grid grid-cols-4 gap-3">
              {sortedImages.map((img) => (
                <div
                  key={img.id}
                  className="relative aspect-[4/3] overflow-hidden rounded-xl border border-subtle bg-surface-elevated"
                >
                  <Image
                    src={img.publicUrl}
                    alt={product.title}
                    fill
                    sizes="150px"
                    className="object-cover"
                  />
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="space-y-5 lg:col-span-5">
          <div className="flex items-start justify-between gap-3">
            <div>
              {product.stock <= 0 || product.status === "OutOfStock" ? (
                <Badge variant="danger">Sin stock disponible</Badge>
              ) : product.stock === 1 ? (
                <Badge variant="amber">Última unidad</Badge>
              ) : (
                <Badge variant="emerald">{product.campusName}</Badge>
              )}
              <h1 className="display mt-3 text-3xl font-bold leading-tight text-ink">
                {product.title}
              </h1>
            </div>
            <FavoriteButton productId={product.id} className="shrink-0 border border-subtle" />
          </div>

          <div className="tabular text-3xl font-bold text-ink">
            {formatPen(product.price)}
          </div>

          <p className="whitespace-pre-line text-sm leading-6 text-ink-secondary">
            {product.description}
          </p>

          <Card>
            <CardBody className="flex items-center gap-3">
              <span className="grid h-12 w-12 shrink-0 place-items-center rounded-full bg-[var(--badge-emerald-bg)] font-bold text-[var(--badge-emerald-text)]">
                {sellerInitial}
              </span>
              <div className="min-w-0 flex-1">
                <div className="flex items-center gap-1.5 font-bold text-ink">
                  <span className="truncate">{product.sellerName}</span>
                  <Icon name="shield" className="h-4 w-4 shrink-0 text-[var(--accent-emerald)]" />
                </div>
                <p className="text-xs text-ink-muted">Sede {product.campusName}</p>
              </div>
              <div className="text-right">
                <div className="text-sm font-bold text-[var(--accent-amber)]">
                  ★ {product.sellerReputation.toFixed(1)}
                </div>
                <div className="text-[10px] text-ink-muted">Reputación</div>
              </div>
            </CardBody>
          </Card>

          <Card>
            <CardBody>
              <div className="flex items-center justify-between">
                <h2 className="text-sm font-bold text-ink">Horarios en {product.campusName}</h2>
                <span className="text-xs font-semibold text-[var(--accent-emerald)]">
                  {activeSlots.length} franjas
                </span>
              </div>
              {activeSlots.length > 0 ? (
                <div className="mt-3 flex flex-wrap gap-2">
                  {activeSlots.map((slot) => (
                    <span
                      key={slot.id}
                      className="rounded-full bg-[var(--badge-emerald-bg)] px-3 py-1.5 text-xs font-semibold text-[var(--badge-emerald-text)] ring-1 ring-[var(--badge-emerald-border)]"
                    >
                      {DAY_NAMES[slot.dayOfWeek] ?? `Día ${slot.dayOfWeek}`} ·{" "}
                      {slot.startTime.slice(0, 5)}–{slot.endTime.slice(0, 5)}
                    </span>
                  ))}
                </div>
              ) : (
                <p className="mt-2 text-xs text-ink-muted">
                  El vendedor aún no registró franjas activas en esta sede.
                </p>
              )}
            </CardBody>
          </Card>

          <ProductActions
            productId={product.id}
            stock={product.stock}
            status={product.status}
          />
        </div>
      </div>
    </main>
  );
}
