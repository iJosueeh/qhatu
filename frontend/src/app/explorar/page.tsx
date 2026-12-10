import { Suspense } from "react";
import type { Metadata } from "next";
import Link from "next/link";
import { CatalogShowcase } from "@/components/catalog/CatalogShowcase";
import { CategoryBar } from "@/components/catalog/CategoryBar";
import { Footer } from "@/components/layout/Footer";
import { ProductCardSkeleton } from "@/components/ui/Skeleton";
import { serverApiFetch } from "@/lib/api/server";
import type {
  CampusResponse,
  CategoryResponse,
  PagedResponse,
  ProductListItemResponse,
} from "@/lib/api/types";

export const metadata: Metadata = {
  title: "Explorar catálogo",
  description:
    "Explora calculadoras, guías, libros y materiales publicados por estudiantes de tu campus.",
};

interface UniversitySummary {
  id: string;
  name: string;
  acronym: string;
}

async function ExploreGrid({
  campusId,
  categoryId,
  search,
  page,
}: {
  campusId?: string;
  categoryId?: string;
  search?: string;
  page: number;
}) {
  const qs = new URLSearchParams();
  if (campusId) qs.set("campusId", campusId);
  if (categoryId) qs.set("categoryId", categoryId);
  if (search) qs.set("search", search);
  qs.set("page", String(page));
  qs.set("pageSize", "20");

  const data = await serverApiFetch<PagedResponse<ProductListItemResponse>>(
    `/products?${qs.toString()}`,
    { cache: "no-store" },
  );

  const items = data?.items ?? [];

  if (items.length === 0) {
    return (
      <div className="mt-7 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
        <p className="display text-lg font-bold text-ink">
          No encontramos productos con esos filtros
        </p>
        <p className="mt-2 text-sm text-ink-secondary">
          Prueba limpiando la búsqueda o cambia de sede en tu campus.
        </p>
        <Link href="/explorar" className="btn-secondary mt-5 inline-flex">
          Ver todo el catálogo
        </Link>
      </div>
    );
  }

  return <CatalogShowcase products={items} />;
}

function ExploreGridFallback() {
  return (
    <div className="mt-7 grid grid-cols-2 gap-3 md:grid-cols-3 md:gap-5 lg:grid-cols-4">
      {Array.from({ length: 8 }).map((_, idx) => (
        <ProductCardSkeleton key={idx} />
      ))}
    </div>
  );
}

export default async function ExplorarPage({
  searchParams,
}: {
  searchParams: Promise<{
    campusId?: string;
    categoryId?: string;
    search?: string;
    page?: string;
  }>;
}) {
  const sp = await searchParams;
  const page = Math.max(1, Number(sp.page ?? "1") || 1);

  const [universities, categories] = await Promise.all([
    serverApiFetch<UniversitySummary[]>("/universities", {
      next: { tags: ["campuses"], revalidate: 300 },
    }),
    serverApiFetch<CategoryResponse[]>("/categories", {
      next: { tags: ["categories"], revalidate: 300 },
    }),
  ]);

  const primaryUniversityId = universities?.[0]?.id;
  const campuses = primaryUniversityId
    ? ((await serverApiFetch<CampusResponse[]>(
        `/universities/${primaryUniversityId}/campuses`,
        { next: { tags: ["campuses"], revalidate: 300 } },
      )) ?? [])
    : [];

  return (
    <>
      <main>
        <section className="bg-campus-crimson py-10 text-white md:py-12">
          <div className="mx-auto max-w-7xl px-4 md:px-6">
            <h1 className="display text-3xl font-bold text-white md:text-4xl">
              Explorar catálogo del campus
            </h1>
            <p className="mt-2 max-w-2xl text-sm leading-6 text-rose-100 md:text-base">
              Filtra por sede, categoría o búsqueda y coordina la entrega directo dentro de tu
              universidad sin pagar envío.
            </p>
          </div>
        </section>

        <Suspense fallback={<div className="h-24 border-b border-subtle bg-surface" />}>
          <CategoryBar categories={categories ?? []} campuses={campuses} />
        </Suspense>

        <section className="mx-auto max-w-7xl px-4 py-10 md:px-6 md:py-14">
          {sp.search && (
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-subtle bg-surface-elevated px-4 py-3 text-sm text-ink">
              <span>
                Resultados para <strong className="text-[var(--accent-emerald)]">“{sp.search}”</strong>
              </span>
              <Link href="/explorar" className="text-xs font-bold text-[var(--accent-cobalt)] hover:underline">
                Limpiar búsqueda
              </Link>
            </div>
          )}

          <Suspense
            key={`${sp.campusId ?? ""}-${sp.categoryId ?? ""}-${sp.search ?? ""}-${page}`}
            fallback={<ExploreGridFallback />}
          >
            <ExploreGrid
              campusId={sp.campusId}
              categoryId={sp.categoryId}
              search={sp.search}
              page={page}
            />
          </Suspense>
        </section>
      </main>
      <Footer />
    </>
  );
}
