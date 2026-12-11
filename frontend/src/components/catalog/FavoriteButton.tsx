"use client";

import { useState, type MouseEvent } from "react";
import { useRouter } from "next/navigation";
import { Icon } from "@/components/ui/Icon";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import { setFavoriteLocal, useIsFavorite } from "@/lib/sync/qhatu-store";
import { cn } from "@/lib/utils/cn";

export function FavoriteButton({
  productId,
  className,
}: {
  productId: string;
  className?: string;
}) {
  const router = useRouter();
  const isFavorite = useIsFavorite(productId);
  const [busy, setBusy] = useState(false);

  async function toggleFavorite(e: MouseEvent<HTMLButtonElement>) {
    e.preventDefault();
    e.stopPropagation();
    if (busy) return;

    const next = !isFavorite;
    setBusy(true);
    setFavoriteLocal(productId, next, true);

    try {
      await apiFetch(`/favorites/${productId}`, {
        method: next ? "PUT" : "DELETE",
      });
    } catch (err) {
      setFavoriteLocal(productId, !next, true);
      if (err instanceof ApiProblemError && err.status === 401) {
        router.push("/auth/login");
      }
    } finally {
      setBusy(false);
    }
  }

  return (
    <button
      type="button"
      onClick={toggleFavorite}
      disabled={busy}
      aria-label={isFavorite ? "Quitar de favoritos" : "Guardar en favoritos"}
      aria-pressed={isFavorite}
      className={cn(
        "grid h-11 w-11 place-items-center rounded-full border border-subtle bg-surface-elevated/90 text-ink-secondary shadow-xs backdrop-blur transition-colors hover:text-[var(--accent-crimson)]",
        isFavorite && "text-[var(--accent-crimson)]",
        className,
      )}
    >
      <Icon name="heart" className="h-4.5 w-4.5" filled={isFavorite} />
    </button>
  );
}
