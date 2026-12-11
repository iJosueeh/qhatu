"use client";

import { useEffect } from "react";
import { apiFetch } from "@/lib/api/client";
import type { CartResponse, PagedResponse, ProductListItemResponse } from "@/lib/api/types";
import { useRealtimeSync } from "@/hooks/useRealtimeSync";
import { hydrateFavorites, setCartCount } from "@/lib/sync/qhatu-store";

/**
 * Inicializa la suscripción global de BroadcastChannel e hidrata cartCount/favoriteIds
 * cuando el usuario tiene sesión activa.
 */
export function QhatuSyncBootstrap({ isAuthenticated }: { isAuthenticated: boolean }) {
  useRealtimeSync();

  useEffect(() => {
    if (!isAuthenticated) return;
    let cancelled = false;

    Promise.all([
      apiFetch<CartResponse>("/cart", { skipAuthRefresh: true }).catch(() => null),
      apiFetch<PagedResponse<ProductListItemResponse>>("/favorites?page=1&pageSize=100", {
        skipAuthRefresh: true,
      }).catch(() => null),
    ]).then(([cart, favs]) => {
      if (cancelled) return;
      if (cart) setCartCount(cart.totalItems, false);
      if (favs) hydrateFavorites(favs.items.map((item) => item.id));
    });

    return () => {
      cancelled = true;
    };
  }, [isAuthenticated]);

  return null;
}
