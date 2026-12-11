"use client";

import { useSyncExternalStore } from "react";
import { emitSyncEvent } from "./broadcast-bus";

interface QhatuSyncState {
  cartCount: number;
  favoriteIds: Set<string>;
}

let state: QhatuSyncState = {
  cartCount: 0,
  favoriteIds: new Set<string>(),
};

const listeners = new Set<() => void>();

function notify(): void {
  for (const listener of listeners) {
    listener();
  }
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

export function setCartCount(count: number, broadcast = true): void {
  const safeCount = Math.max(0, count);
  if (state.cartCount === safeCount) return;
  state = { ...state, cartCount: safeCount };
  notify();
  if (broadcast) {
    emitSyncEvent({ type: "CART_UPDATED", count: safeCount });
  }
}

export function hydrateFavorites(productIds: string[]): void {
  state = { ...state, favoriteIds: new Set(productIds) };
  notify();
}

export function setFavoriteLocal(productId: string, isFavorite: boolean, broadcast = true): void {
  const next = new Set(state.favoriteIds);
  if (isFavorite) {
    next.add(productId);
  } else {
    next.delete(productId);
  }
  state = { ...state, favoriteIds: next };
  notify();
  if (broadcast) {
    emitSyncEvent({ type: "FAVORITE_TOGGLED", productId, isFavorite });
  }
}

export function clearSessionSyncState(): void {
  state = { cartCount: 0, favoriteIds: new Set<string>() };
  notify();
}

/** Suscripción granular al contador de carrito para Navbar/BottomNav. */
export function useCartCount(): number {
  return useSyncExternalStore(
    subscribe,
    () => state.cartCount,
    () => 0,
  );
}

/** Suscripción booleana O(1) por tarjeta para evitar re-renders en cascada. */
export function useIsFavorite(productId: string): boolean {
  return useSyncExternalStore(
    subscribe,
    () => state.favoriteIds.has(productId),
    () => false,
  );
}
