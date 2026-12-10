import Image from "next/image";
import Link from "next/link";
import type { ProductListItemResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";
import { FavoriteButton } from "./FavoriteButton";

export function ProductCard({ product }: { product: ProductListItemResponse }) {
  const initial = product.sellerName.trim().charAt(0).toUpperCase() || "Q";
  const isLastUnit = product.stock === 1;
  const isOutOfStock = product.stock <= 0 || product.status === "OutOfStock";

  return (
    <article className="spotlight-card group relative overflow-hidden rounded-2xl border border-subtle bg-surface-elevated shadow-[var(--shadow-card)] active:scale-[0.99]">
      <div className="relative aspect-[4/3] overflow-hidden border-b border-subtle bg-surface-muted">
        <Image
          src={product.primaryImageUrl || "/assets/product-fallback.svg"}
          alt={product.title}
          fill
          sizes="(max-width: 768px) 50vw, (max-width: 1024px) 33vw, 25vw"
          className="object-cover transition-transform duration-[240ms] [transition-timing-function:var(--ease-out)] [@media(hover:hover)_and_(pointer:fine)]:group-hover:scale-[1.03]"
        />

        <span className="absolute left-2.5 top-2.5 rounded-full bg-[#111827]/85 px-2.5 py-1 text-[10px] font-bold text-white backdrop-blur-sm">
          {product.campusName}
        </span>

        {isOutOfStock ? (
          <span className="absolute bottom-2.5 left-2.5 rounded-full border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] px-2.5 py-1 text-[10px] font-bold text-[var(--badge-crimson-text)] backdrop-blur-sm">
            Agotado
          </span>
        ) : isLastUnit ? (
          <span className="absolute bottom-2.5 left-2.5 rounded-full border border-[var(--badge-amber-border)] bg-[var(--badge-amber-bg)] px-2.5 py-1 text-[10px] font-bold text-[var(--badge-amber-text)] backdrop-blur-sm">
            Última unidad
          </span>
        ) : (
          <span className="absolute bottom-2.5 left-2.5 rounded-full border border-subtle bg-surface-elevated/95 px-2.5 py-1 text-[10px] font-bold text-ink backdrop-blur-sm">
            {product.categoryName}
          </span>
        )}

        <FavoriteButton productId={product.id} className="absolute right-2 top-2 z-20" />
      </div>

      <div className="p-3.5">
        <div className="tabular text-lg font-bold text-[var(--accent-emerald)]">{formatPen(product.price)}</div>
        <h3 className="mt-1 line-clamp-2 min-h-10 text-sm font-semibold leading-5 text-ink">
          <Link
            href={`/products/${product.id}`}
            className="after:absolute after:inset-0 after:z-10"
          >
            {product.title}
          </Link>
        </h3>
        <div className="mt-3 truncate rounded-lg border border-subtle bg-surface-muted/70 px-2.5 py-2 text-[11px] font-semibold text-ink-secondary">
          Stock disponible: {product.stock}
        </div>
        <div className="mt-3 flex items-center gap-2 border-t border-subtle pt-3">
          <span className="grid h-7 w-7 shrink-0 place-items-center rounded-lg border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[10px] font-bold text-[var(--badge-crimson-text)]">
            {initial}
          </span>
          <span className="truncate text-[11px] text-ink-secondary">{product.sellerName}</span>
          <span className="ml-auto shrink-0 text-[11px] font-bold text-[var(--accent-amber)]">
            ★ {product.sellerReputation.toFixed(1)}
          </span>
        </div>
      </div>
    </article>
  );
}
