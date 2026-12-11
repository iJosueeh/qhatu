"use client";

import { usePathname, useRouter, useSearchParams } from "next/navigation";
import type { CampusResponse, CategoryResponse } from "@/lib/api/types";
import { cn } from "@/lib/utils/cn";

export function CategoryBar({
  categories,
  campuses,
}: {
  categories: CategoryResponse[];
  campuses: CampusResponse[];
}) {
  const pathname = usePathname();
  const router = useRouter();
  const searchParams = useSearchParams();
  const activeCategory = searchParams.get("categoryId") ?? "";
  const activeCampus = searchParams.get("campusId") ?? "";

  function updateFilter(key: "categoryId" | "campusId", value: string) {
    const params = new URLSearchParams(searchParams.toString());
    if (value) {
      params.set(key, value);
    } else {
      params.delete(key);
    }
    params.delete("page");
    const qs = params.toString();
    const base = pathname === "/explorar" ? "/explorar" : "/";
    router.push(qs ? `${base}?${qs}` : base, { scroll: false });
  }

  return (
    <div role="region" aria-label="Filtros del catálogo" className="border-b border-subtle bg-surface">
      <div className="mx-auto max-w-7xl px-4 py-4 md:px-6">
        <div className="no-scrollbar flex gap-2 overflow-x-auto pb-1">
          <button
            type="button"
            onClick={() => updateFilter("categoryId", "")}
            className={cn(
              "min-h-11 shrink-0 rounded-xl border px-4 text-xs font-bold transition-[background-color,border-color,color] duration-150",
              activeCategory === ""
                ? "border-ink bg-ink text-canvas"
                : "border-subtle bg-surface-elevated text-ink hover:border-strong hover:bg-surface-muted",
            )}
          >
            Todo el catálogo
          </button>
          {categories.map((cat) => (
            <button
              key={cat.id}
              type="button"
              onClick={() => updateFilter("categoryId", cat.id)}
              className={cn(
                "min-h-11 shrink-0 rounded-xl border px-4 text-xs font-bold transition-[background-color,border-color,color] duration-150",
                activeCategory === cat.id
                  ? "border-ink bg-ink text-canvas"
                  : "border-subtle bg-surface-elevated text-ink hover:border-strong hover:bg-surface-muted",
              )}
            >
              {cat.name}
            </button>
          ))}
        </div>

        {campuses.length > 0 && (
          <div className="no-scrollbar mt-2.5 flex items-center gap-2 overflow-x-auto pt-1">
            <span className="shrink-0 text-[11px] font-bold text-ink-muted">Sede:</span>
            <button
              type="button"
              onClick={() => updateFilter("campusId", "")}
              className={cn(
                "min-h-9 shrink-0 rounded-lg border px-3 text-xs font-bold transition-[background-color,border-color,color] duration-150",
                activeCampus === ""
                  ? "border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[var(--badge-crimson-text)]"
                  : "border-transparent text-ink-secondary hover:border-subtle hover:bg-surface-muted",
              )}
            >
              Todas
            </button>
            {campuses.map((campus) => (
              <button
                key={campus.id}
                type="button"
                onClick={() => updateFilter("campusId", campus.id)}
                className={cn(
                  "min-h-9 shrink-0 rounded-lg border px-3 text-xs font-bold transition-[background-color,border-color,color] duration-150",
                  activeCampus === campus.id
                    ? "border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[var(--badge-crimson-text)]"
                    : "border-transparent text-ink-secondary hover:border-subtle hover:bg-surface-muted",
                )}
              >
                {campus.name}
              </button>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
