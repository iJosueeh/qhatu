"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { CartGroupCard } from "@/components/cart/CartGroupCard";
import { Skeleton } from "@/components/ui/Skeleton";
import { useRealtimeSync } from "@/hooks/useRealtimeSync";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { CartResponse } from "@/lib/api/types";
import { setCartCount } from "@/lib/sync/qhatu-store";

export default function CartPage() {
  const router = useRouter();
  const [cart, setCart] = useState<CartResponse | null>(null);
  const [loading, setLoading] = useState(true);

  const loadCart = useCallback(async () => {
    try {
      const data = await apiFetch<CartResponse>("/cart");
      setCart(data);
      setCartCount(data.totalItems, false);
    } catch (err) {
      if (err instanceof ApiProblemError && err.status === 401) {
        router.push("/auth/login?next=/cart");
      }
    } finally {
      setLoading(false);
    }
  }, [router]);

  useEffect(() => {
    loadCart();
  }, [loadCart]);

  useRealtimeSync({ revalidateOnFocus: true, onRefresh: loadCart });

  return (
    <main className="mx-auto max-w-5xl px-4 py-8 md:px-6">
      <div>
        <span className="eyebrow">Checkout Single-Seller</span>
        <h1 className="display mt-2 text-2xl font-bold text-ink md:text-3xl">
          Tu carrito por sede y vendedor
        </h1>
        <p className="mt-1 text-xs text-ink-muted">
          Cada grupo coordina su propia cita en un punto seguro del campus.
        </p>
      </div>

      {loading ? (
        <div className="mt-6 space-y-4">
          <Skeleton className="h-64 w-full rounded-2xl" />
        </div>
      ) : !cart || cart.groups.length === 0 ? (
        <div className="mt-8 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
          <p className="display text-lg font-bold text-ink">Tu carrito está vacío</p>
          <p className="mt-1 text-xs text-ink-muted">
            Agrega materiales, snacks o asesorías de tu campus para coordinar entrega.
          </p>
          <Link href="/#productos" className="btn-primary mt-5 inline-flex">
            Explorar catálogo
          </Link>
        </div>
      ) : (
        <div className="mt-6 space-y-6">
          {cart.groups.map((group) => (
            <CartGroupCard
              key={`${group.sellerId}-${group.campusId}`}
              group={group}
              onCartChanged={setCart}
            />
          ))}
        </div>
      )}
    </main>
  );
}
