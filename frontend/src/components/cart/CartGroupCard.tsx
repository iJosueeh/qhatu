"use client";

import { useEffect, useMemo, useState } from "react";
import Image from "next/image";
import { useRouter } from "next/navigation";
import { AlertBanner, Card, CardBody, CardFooter, CardHeader } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Icon } from "@/components/ui/Icon";
import { Select, SelectField } from "@/components/ui/Select";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type {
  CartResponse,
  CartSellerGroupResponse,
  MeetingPointResponse,
  OrderDetailResponse,
  PaymentMethod,
  SellerAvailabilityResponse,
} from "@/lib/api/types";
import { emitSyncEvent } from "@/lib/sync/broadcast-bus";
import { setCartCount } from "@/lib/sync/qhatu-store";
import { formatPen } from "@/lib/utils/cn";
import { buildLimaSlots } from "@/lib/utils/lima-time";

const PAYMENT_OPTIONS: { value: Exclude<PaymentMethod, "Card">; label: string }[] = [
  { value: "Yape", label: "Yape al recibir" },
  { value: "Plin", label: "Plin al recibir" },
  { value: "Cash", label: "Efectivo exacto" },
];

export function CartGroupCard({
  group,
  onCartChanged,
}: {
  group: CartSellerGroupResponse;
  onCartChanged: (cart: CartResponse) => void;
}) {
  const router = useRouter();
  const [meetingPoints, setMeetingPoints] = useState<MeetingPointResponse[]>([]);
  const [availabilities, setAvailabilities] = useState<SellerAvailabilityResponse[]>([]);
  const [selectedPointId, setSelectedPointId] = useState("");
  const [selectedSlotId, setSelectedSlotId] = useState("");
  const [paymentMethod, setPaymentMethod] = useState<Exclude<PaymentMethod, "Card">>("Yape");
  const [loadingMeta, setLoadingMeta] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoadingMeta(true);

    Promise.all([
      apiFetch<MeetingPointResponse[]>(`/campuses/${group.campusId}/meeting-points`),
      apiFetch<SellerAvailabilityResponse[]>(
        `/sellers/${group.sellerId}/availabilities?campusId=${group.campusId}`,
      ),
    ])
      .then(([points, avails]) => {
        if (cancelled) return;
        setMeetingPoints(points);
        setAvailabilities(avails);
        setSelectedPointId((prev) => prev || points[0]?.id || "");
      })
      .catch(() => {
        if (!cancelled) setError("No se pudieron cargar puntos de encuentro y horarios.");
      })
      .finally(() => {
        if (!cancelled) setLoadingMeta(false);
      });

    return () => {
      cancelled = true;
    };
  }, [group.campusId, group.sellerId]);

  const slots = useMemo(() => buildLimaSlots(availabilities), [availabilities]);

  useEffect(() => {
    if (!selectedSlotId && slots[0]) {
      setSelectedSlotId(slots[0].id);
    }
  }, [slots, selectedSlotId]);

  async function updateQty(productId: string, quantity: number) {
    setError(null);
    try {
      const updated = await apiFetch<CartResponse>(`/cart/items/${productId}`, {
        method: "PUT",
        body: { quantity },
      });
      setCartCount(updated.totalItems, true);
      onCartChanged(updated);
    } catch (err) {
      if (err instanceof ApiProblemError) {
        setError(err.problem.detail ?? err.message);
      }
    }
  }

  async function removeItem(productId: string) {
    setError(null);
    try {
      await apiFetch(`/cart/items/${productId}`, { method: "DELETE" });
      const fresh = await apiFetch<CartResponse>("/cart");
      setCartCount(fresh.totalItems, true);
      onCartChanged(fresh);
    } catch (err) {
      if (err instanceof ApiProblemError) {
        setError(err.problem.detail ?? err.message);
      }
    }
  }

  async function handleCheckout() {
    if (submitting) return;
    const slot = slots.find((s) => s.id === selectedSlotId);
    if (!selectedPointId || !slot) {
      setError("Selecciona un punto seguro y un bloque horario válido.");
      return;
    }

    setSubmitting(true);
    setError(null);
    try {
      const order = await apiFetch<OrderDetailResponse>("/orders", {
        method: "POST",
        body: {
          sellerId: group.sellerId,
          campusId: group.campusId,
          meetingPointId: selectedPointId,
          startsAt: slot.startsAtIso,
          endsAt: slot.endsAtIso,
          paymentMethod,
        },
      });

      const freshCart = await apiFetch<CartResponse>("/cart").catch(() => null);
      if (freshCart) {
        setCartCount(freshCart.totalItems, true);
        onCartChanged(freshCart);
      }
      emitSyncEvent({ type: "ORDER_CHANGED", orderId: order.id });
      router.push(`/orders/${order.id}`);
    } catch (err) {
      if (err instanceof ApiProblemError) {
        setError(err.problem.detail ?? err.message);
        if (err.isConflict) {
          // Refresca el carrito para mostrar stock/precios reales sin perder la selección de cita
          apiFetch<CartResponse>("/cart")
            .then((fresh) => {
              setCartCount(fresh.totalItems, true);
              onCartChanged(fresh);
            })
            .catch(() => undefined);
        }
      } else {
        setError("No se pudo confirmar el pedido.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  const hasUnavailable = group.items.some((item) => !item.isAvailable);

  return (
    <Card>
      <CardHeader className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <span className="eyebrow">{group.campusName}</span>
          <h2 className="display mt-1 text-lg font-bold text-ink">
            Vendedor: {group.sellerName}
          </h2>
        </div>
        <div className="text-right">
          <div className="text-xs text-ink-muted">Subtotal grupo</div>
          <div className="tabular text-lg font-bold text-ink">
            {formatPen(group.subtotal)}
          </div>
        </div>
      </CardHeader>

      <CardBody className="space-y-5">
        {error && (
          <AlertBanner tone="error" title="No se pudo completar la operación">
            {error}
          </AlertBanner>
        )}

        <ul className="divide-y divide-subtle">
          {group.items.map((item) => (
            <li key={item.productId} className="flex items-center gap-3 py-3 first:pt-0 last:pb-0">
              <div className="relative h-16 w-16 shrink-0 overflow-hidden rounded-xl bg-surface-muted">
                {item.primaryImageUrl ? (
                  <Image
                    src={item.primaryImageUrl}
                    alt={item.title}
                    fill
                    sizes="64px"
                    className="object-cover"
                  />
                ) : null}
              </div>

              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-semibold text-ink">{item.title}</p>
                <p className="tabular text-xs font-bold text-[var(--accent-emerald)]">
                  {formatPen(item.currentPrice)} · Stock: {item.currentStock}
                </p>
                {!item.isAvailable && (
                  <p className="text-[11px] font-semibold text-[var(--accent-crimson)]">
                    Sin stock o pausado ({item.status})
                  </p>
                )}
              </div>

              <div className="flex items-center gap-1">
                <button
                  type="button"
                  aria-label={`Disminuir ${item.title}`}
                  onClick={() => updateQty(item.productId, Math.max(1, item.quantity - 1))}
                  className="grid h-10 w-10 place-items-center rounded-lg border border-subtle bg-surface-elevated text-sm font-bold text-ink hover:bg-surface-muted"
                >
                  -
                </button>
                <span className="tabular min-w-7 text-center text-sm font-bold text-ink">
                  {item.quantity}
                </span>
                <button
                  type="button"
                  aria-label={`Aumentar ${item.title}`}
                  onClick={() =>
                    updateQty(item.productId, Math.min(Math.max(1, item.currentStock), item.quantity + 1))
                  }
                  className="grid h-10 w-10 place-items-center rounded-lg border border-subtle bg-surface-elevated text-sm font-bold text-ink hover:bg-surface-muted"
                >
                  +
                </button>
                <button
                  type="button"
                  aria-label={`Eliminar ${item.title}`}
                  onClick={() => removeItem(item.productId)}
                  className="icon-button text-ink-muted hover:text-[var(--accent-crimson)]"
                >
                  <Icon name="trash" className="h-4 w-4" />
                </button>
              </div>
            </li>
          ))}
        </ul>

        <div className="grid gap-4 rounded-2xl border border-subtle bg-surface-muted/50 p-4 md:grid-cols-2">
          <SelectField label="1. Punto seguro en campus">
            <Select
              ariaLabel="Punto seguro en campus"
              value={selectedPointId}
              onValueChange={setSelectedPointId}
              placeholder={loadingMeta ? "Cargando puntos..." : "Elige un punto"}
              options={meetingPoints.map((mp) => ({
                value: mp.id,
                label: mp.name,
                hint: mp.reference,
              }))}
            />
          </SelectField>

          <SelectField label="2. Bloque horario (America/Lima)">
            <Select
              ariaLabel="Bloque horario"
              value={selectedSlotId}
              onValueChange={setSelectedSlotId}
              placeholder={
                loadingMeta
                  ? "Cargando horarios..."
                  : slots.length === 0
                    ? "Sin franjas disponibles"
                    : "Elige un horario"
              }
              options={slots.map((s) => ({ value: s.id, label: s.label }))}
            />
          </SelectField>

          <div className="md:col-span-2">
            <span className="mb-2 block text-xs font-semibold text-ink-secondary">
              3. Pago contraentrega
            </span>
            <div className="grid gap-2 sm:grid-cols-3">
              {PAYMENT_OPTIONS.map((opt) => (
                <button
                  key={opt.value}
                  type="button"
                  onClick={() => setPaymentMethod(opt.value)}
                  className={`min-h-11 rounded-xl border px-3 text-left text-xs font-bold transition ${
                    paymentMethod === opt.value
                      ? "border-[var(--badge-emerald-border)] bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]"
                      : "border-subtle bg-surface-elevated text-ink-secondary hover:bg-surface-muted"
                  }`}
                >
                  {opt.label}
                </button>
              ))}
            </div>
          </div>
        </div>
      </CardBody>

      <CardFooter className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-[11px] text-ink-muted">
          Envío: <b className="text-[var(--accent-emerald)]">S/ 0.00</b> · Pagas al revisar tu pedido.
        </p>
        <Button
          onClick={handleCheckout}
          disabled={submitting || hasUnavailable || !selectedPointId || !selectedSlotId}
          size="lg"
        >
          {submitting ? "Reservando cita..." : "Coordinar cita y pedir"}
          <Icon name="arrow" className="h-4 w-4" />
        </Button>
      </CardFooter>
    </Card>
  );
}
