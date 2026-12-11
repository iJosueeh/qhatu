"use client";

import { useEffect, useTransition } from "react";
import { useRouter } from "next/navigation";
import { subscribeSyncEvents } from "@/lib/sync/broadcast-bus";
import {
  clearSessionSyncState,
  setCartCount,
  setFavoriteLocal,
} from "@/lib/sync/qhatu-store";

interface UseRealtimeSyncOptions {
  /** Activa polling condicional cada 18s (solo PendingAppointment / Confirmed en Fase 1). */
  pollActive?: boolean;
  /** Revalida al enfocar ventana / volver a pestaña visible. */
  revalidateOnFocus?: boolean;
  /** Callback opcional para recarga cliente (ej. /cart o /appointments). */
  onRefresh?: () => void;
}

const POLL_INTERVAL_MS = 18_000;

/**
 * Hook unificado de sincronización reactiva (Fase 1 MVP: polling condicional + BroadcastChannel).
 * En Fase 2 se conectará dinámicamente a @microsoft/signalr sin cambiar los consumidores.
 */
export function useRealtimeSync(options: UseRealtimeSyncOptions = {}): void {
  const { pollActive = false, revalidateOnFocus = false, onRefresh } = options;
  const router = useRouter();
  const [, startTransition] = useTransition();

  useEffect(() => {
    const triggerRefresh = () => {
      if (onRefresh) {
        onRefresh();
      } else {
        startTransition(() => {
          router.refresh();
        });
      }
    };

    let debounceTimer: ReturnType<typeof setTimeout> | null = null;
    const debouncedRefresh = () => {
      if (debounceTimer) clearTimeout(debounceTimer);
      debounceTimer = setTimeout(triggerRefresh, 300);
    };

    const unsubscribe = subscribeSyncEvents((event) => {
      switch (event.type) {
        case "CART_UPDATED":
          if (typeof event.count === "number") {
            setCartCount(event.count, false);
          }
          debouncedRefresh();
          break;
        case "FAVORITE_TOGGLED":
          setFavoriteLocal(event.productId, event.isFavorite, false);
          break;
        case "AUTH_CHANGED":
          clearSessionSyncState();
          debouncedRefresh();
          break;
        case "ORDER_CHANGED":
        case "PRODUCT_UPDATED":
          debouncedRefresh();
          break;
      }
    });

    let pollTimer: ReturnType<typeof setInterval> | null = null;
    if (pollActive) {
      pollTimer = setInterval(() => {
        if (document.visibilityState === "visible") {
          triggerRefresh();
        }
      }, POLL_INTERVAL_MS);
    }

    const handleVisibilityOrFocus = () => {
      if (!revalidateOnFocus) return;
      if (document.visibilityState === "visible") {
        triggerRefresh();
      }
    };

    if (revalidateOnFocus) {
      window.addEventListener("focus", handleVisibilityOrFocus);
      document.addEventListener("visibilitychange", handleVisibilityOrFocus);
    }

    return () => {
      unsubscribe();
      if (debounceTimer) clearTimeout(debounceTimer);
      if (pollTimer) clearInterval(pollTimer);
      if (revalidateOnFocus) {
        window.removeEventListener("focus", handleVisibilityOrFocus);
        document.removeEventListener("visibilitychange", handleVisibilityOrFocus);
      }
    };
  }, [pollActive, revalidateOnFocus, onRefresh, router]);
}
