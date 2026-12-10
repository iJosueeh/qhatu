"use client";

import { useRef } from "react";
import Image from "next/image";
import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import type { ProductListItemResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";
import { FavoriteButton } from "./FavoriteButton";
import { ProductCard } from "./ProductCard";

function FeaturedBentoItem({
  product,
  large = false,
}: {
  product: ProductListItemResponse;
  large?: boolean;
}) {
  return (
    <article
      className={`spotlight-card group relative overflow-hidden rounded-2xl border border-subtle bg-surface-elevated shadow-[var(--shadow-card)] active:scale-[0.99] ${
        large
          ? "flex flex-col lg:col-span-6 lg:row-span-2"
          : "grid grid-cols-[120px_1fr] sm:grid-cols-[160px_1fr] lg:col-span-6"
      }`}
    >
      <div
        className={`relative overflow-hidden bg-surface-muted ${
          large
            ? "aspect-[16/10] w-full flex-1 border-b border-subtle"
            : "h-full min-h-[144px] border-r border-subtle"
        }`}
      >
        <Image
          src={product.primaryImageUrl || "/assets/product-fallback.svg"}
          alt={product.title}
          fill
          sizes={large ? "(max-width: 1024px) 100vw, 50vw" : "160px"}
          className="object-cover transition-transform duration-[240ms] [transition-timing-function:var(--ease-out)] [@media(hover:hover)_and_(pointer:fine)]:group-hover:scale-[1.03]"
        />
        <span className="absolute left-2.5 top-2.5 rounded-full bg-[#111827]/85 px-2.5 py-1 text-[10px] font-bold text-white backdrop-blur-sm">
          {product.campusName}
        </span>
        <FavoriteButton productId={product.id} className="absolute right-2.5 top-2.5 z-20" />
      </div>

      <div className="flex flex-col justify-between p-4 sm:p-5">
        <div>
          <span className="inline-block rounded-full border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] px-2.5 py-0.5 text-[10px] font-bold text-[var(--badge-crimson-text)]">
            {product.categoryName}
          </span>
          <h3
            className={`display mt-2 font-bold text-ink ${
              large ? "text-xl leading-snug" : "line-clamp-2 text-sm leading-5"
            }`}
          >
            <Link
              href={`/products/${product.id}`}
              className="after:absolute after:inset-0 after:z-10"
            >
              {product.title}
            </Link>
          </h3>
        </div>

        <div className="mt-4 flex items-end justify-between gap-2 border-t border-subtle pt-3">
          <div>
            <div className="tabular text-lg font-bold text-[var(--accent-emerald)]">
              {formatPen(product.price)}
            </div>
            <div className="text-[11px] font-medium text-ink-secondary">
              {product.sellerName} · ★ {product.sellerReputation.toFixed(1)}
            </div>
          </div>
          <span className="rounded-lg border border-subtle bg-canvas px-3 py-1 text-xs font-bold text-ink">
            Ver
          </span>
        </div>
      </div>
    </article>
  );
}

export function CatalogShowcase({ products }: { products: ProductListItemResponse[] }) {
  const trackRef = useRef<HTMLDivElement>(null);

  const featured = products.slice(0, 3);
  const carouselItems = products.slice(3);

  function scrollTrack(direction: -1 | 1) {
    if (!trackRef.current) return;
    trackRef.current.scrollBy({ left: direction * 340, behavior: "smooth" });
  }

  return (
    <div className="mt-7 space-y-8">
      <div className="grid gap-4 lg:grid-cols-12">
        {featured[0] && <FeaturedBentoItem product={featured[0]} large />}
        {featured[1] && <FeaturedBentoItem product={featured[1]} />}
        {featured[2] && <FeaturedBentoItem product={featured[2]} />}
      </div>

      {carouselItems.length > 0 && (
        <div>
          <div className="mb-4 flex items-center justify-between gap-3">
            <h3 className="display text-lg font-bold text-ink">Más en tu campus</h3>
            <div className="hidden items-center gap-2 sm:flex">
              <button
                type="button"
                aria-label="Anterior"
                onClick={() => scrollTrack(-1)}
                className="grid h-10 w-10 place-items-center rounded-xl border border-subtle bg-surface-elevated text-ink shadow-sm transition-[background-color,transform] duration-150 hover:bg-surface-muted active:scale-[0.95]"
              >
                <Icon name="arrow" className="h-4 w-4 rotate-180" />
              </button>
              <button
                type="button"
                aria-label="Siguiente"
                onClick={() => scrollTrack(1)}
                className="grid h-10 w-10 place-items-center rounded-xl border border-subtle bg-surface-elevated text-ink shadow-sm transition-[background-color,transform] duration-150 hover:bg-surface-muted active:scale-[0.95]"
              >
                <Icon name="arrow" className="h-4 w-4" />
              </button>
            </div>
          </div>

          <div
            ref={trackRef}
            className="no-scrollbar flex snap-x snap-mandatory gap-4 overflow-x-auto pb-2"
          >
            {carouselItems.map((product) => (
              <div
                key={product.id}
                className="w-[74vw] shrink-0 snap-start sm:w-[270px] lg:w-[285px]"
              >
                <ProductCard product={product} />
              </div>
            ))}
          </div>
        </div>
      )}
    </div>
  );
}
