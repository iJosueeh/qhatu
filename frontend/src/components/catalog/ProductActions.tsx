"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { AlertBanner } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Icon } from "@/components/ui/Icon";
import { useRealtimeSync } from "@/hooks/useRealtimeSync";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { CartResponse, ProductStatus } from "@/lib/api/types";
import { setCartCount } from "@/lib/sync/qhatu-store";

export function ProductActions({
  productId,
  stock,
  status,
}: {
  productId: string;
  stock: number;
  status: ProductStatus;
}) {
  const router = useRouter();
  const [quantity, setQuantity] = useState(1);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useRealtimeSync({ revalidateOnFocus: true });

  const canBuy = status === "Active" && stock > 0;

  async function handleAddToCart() {
    if (!canBuy || submitting) return;
    setSubmitting(true);
    setError(null);

    try {
      const cart = await apiFetch<CartResponse>(`/cart/items/${productId}`, {
        method: "PUT",
        body: { quantity },
      });
      setCartCount(cart.totalItems, true);
      router.push("/cart");
    } catch (err) {
      if (err instanceof ApiProblemError) {
        if (err.status === 401) {
          router.push(`/auth/login?next=${encodeURIComponent(`/products/${productId}`)}`);
          return;
        }
        setError(err.problem.detail ?? err.message);
      } else {
        setError("No pudimos agregar este producto al carrito.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="space-y-3">
      {error && <AlertBanner tone="error">{error}</AlertBanner>}

      <div className="flex items-center gap-3">
        <div className="flex items-center rounded-xl border border-subtle bg-surface-elevated">
          <button
            type="button"
            aria-label="Disminuir cantidad"
            onClick={() => setQuantity((q) => Math.max(1, q - 1))}
            className="grid h-11 w-11 place-items-center text-ink-muted hover:text-ink"
          >
            -
          </button>
          <span className="tabular min-w-8 text-center text-sm font-bold text-ink">
            {quantity}
          </span>
          <button
            type="button"
            aria-label="Aumentar cantidad"
            onClick={() => setQuantity((q) => Math.min(Math.max(1, stock), q + 1))}
            className="grid h-11 w-11 place-items-center text-ink-muted hover:text-ink"
          >
            +
          </button>
        </div>

        <Button
          onClick={handleAddToCart}
          disabled={!canBuy || submitting}
          size="lg"
          className="flex-1"
        >
          {!canBuy
            ? "No disponible"
            : submitting
              ? "Agregando..."
              : "Reservar y agendar cita"}
          <Icon name="arrow" className="h-4 w-4" />
        </Button>
      </div>
    </div>
  );
}
