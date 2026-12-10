"use client";

export type QhatuSyncEvent =
  | { type: "CART_UPDATED"; count?: number }
  | { type: "FAVORITE_TOGGLED"; productId: string; isFavorite: boolean }
  | { type: "ORDER_CHANGED"; orderId: string }
  | { type: "PRODUCT_UPDATED"; productId: string }
  | { type: "AUTH_CHANGED" };

const CHANNEL_NAME = "qhatu-sync";
let channelSingleton: BroadcastChannel | null = null;
const subscribers = new Set<(event: QhatuSyncEvent) => void>();

function ensureChannel(): BroadcastChannel | null {
  if (typeof window === "undefined" || typeof BroadcastChannel === "undefined") {
    return null;
  }
  if (!channelSingleton) {
    channelSingleton = new BroadcastChannel(CHANNEL_NAME);
    channelSingleton.onmessage = (msg: MessageEvent<QhatuSyncEvent>) => {
      for (const listener of subscribers) {
        listener(msg.data);
      }
    };
  }
  return channelSingleton;
}

export function emitSyncEvent(event: QhatuSyncEvent): void {
  const channel = ensureChannel();
  channel?.postMessage(event);
}

export function subscribeSyncEvents(listener: (event: QhatuSyncEvent) => void): () => void {
  ensureChannel();
  subscribers.add(listener);
  return () => {
    subscribers.delete(listener);
  };
}
