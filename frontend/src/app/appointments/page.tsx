"use client";

import { useCallback, useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Badge } from "@/components/ui/Badge";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { Dialog, DialogContent, DialogTrigger } from "@/components/ui/Dialog";
import { InputField } from "@/components/ui/Field";
import { Skeleton } from "@/components/ui/Skeleton";
import { useRealtimeSync } from "@/hooks/useRealtimeSync";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { OrderDetailResponse, OrderSummaryResponse, PagedResponse } from "@/lib/api/types";
import { emitSyncEvent } from "@/lib/sync/broadcast-bus";
import { formatPen } from "@/lib/utils/cn";
import { formatLimaDateTime } from "@/lib/utils/lima-time";

export default function AppointmentsPage() {
  const router = useRouter();
  const [orders, setOrders] = useState<OrderSummaryResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [otpInput, setOtpInput] = useState("");
  const [activeOrder, setActiveOrder] = useState<OrderDetailResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<string | null>(null);

  const loadOrders = useCallback(async () => {
    try {
      const res = await apiFetch<PagedResponse<OrderSummaryResponse>>(
        "/orders?role=seller&page=1&pageSize=30",
      );
      setOrders(res.items);
    } catch (err) {
      if (err instanceof ApiProblemError && err.status === 401) {
        router.push("/auth/login?next=/appointments");
      }
    } finally {
      setLoading(false);
    }
  }, [router]);

  useEffect(() => {
    loadOrders();
  }, [loadOrders]);

  const hasActive = orders.some(
    (o) => o.status === "PendingAppointment" || o.status === "Confirmed",
  );
  useRealtimeSync({ pollActive: hasActive, revalidateOnFocus: true, onRefresh: loadOrders });

  async function runAction(orderId: string, action: "confirm" | "no-show") {
    setBusyId(orderId);
    setError(null);
    try {
      const detail = await apiFetch<OrderDetailResponse>(`/orders/${orderId}`);
      await apiFetch(`/appointments/${detail.appointment.appointmentId}/${action}`, {
        method: "POST",
        body:
          action === "confirm"
            ? { version: detail.appointment.version }
            : { reason: "Comprador no asistió al punto de encuentro", version: detail.appointment.version },
      });
      emitSyncEvent({ type: "ORDER_CHANGED", orderId });
      await loadOrders();
    } catch (err) {
      setError(
        err instanceof ApiProblemError
          ? (err.problem.detail ?? err.message)
          : "No se pudo actualizar la cita.",
      );
    } finally {
      setBusyId(null);
    }
  }

  async function openCompleteModal(orderId: string) {
    setError(null);
    setOtpInput("");
    try {
      const detail = await apiFetch<OrderDetailResponse>(`/orders/${orderId}`);
      setActiveOrder(detail);
    } catch (err) {
      if (err instanceof ApiProblemError) setError(err.problem.detail ?? err.message);
    }
  }

  async function submitOtp() {
    if (!activeOrder || !otpInput.trim()) return;
    setBusyId(activeOrder.id);
    setError(null);
    try {
      await apiFetch(`/appointments/${activeOrder.appointment.appointmentId}/complete`, {
        method: "POST",
        body: {
          otpQrCode: otpInput.trim(),
          version: activeOrder.appointment.version,
        },
      });
      emitSyncEvent({ type: "ORDER_CHANGED", orderId: activeOrder.id });
      setActiveOrder(null);
      await loadOrders();
    } catch (err) {
      setError(
        err instanceof ApiProblemError
          ? (err.problem.detail ?? err.message)
          : "Código OTP inválido.",
      );
    } finally {
      setBusyId(null);
    }
  }

  return (
    <main className="mx-auto max-w-4xl px-4 py-8 md:px-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <span className="eyebrow">Entregas como vendedor</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink md:text-3xl">
            Gestión de citas
          </h1>
        </div>
        <Link href="/seller/availabilities" className="btn-secondary">
          Mis horarios
        </Link>
      </div>

      {error && (
        <div className="mt-4">
          <AlertBanner tone="error">{error}</AlertBanner>
        </div>
      )}

      {loading ? (
        <div className="mt-6 space-y-3">
          <Skeleton className="h-32 w-full rounded-2xl" />
        </div>
      ) : orders.length === 0 ? (
        <div className="mt-8 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
          <p className="font-bold text-ink">Aún no tienes citas como vendedor</p>
        </div>
      ) : (
        <div className="mt-6 space-y-4">
          {orders.map((order) => (
            <Card key={order.id}>
              <CardBody className="flex flex-wrap items-center justify-between gap-4">
                <div>
                  <div className="flex items-center gap-2">
                    <Badge variant={order.appointmentStatus === "Completed" ? "emerald" : "amber"}>
                      {order.appointmentStatus}
                    </Badge>
                    <span className="text-xs text-ink-muted">{order.campusName}</span>
                  </div>
                  <p className="mt-2 text-sm font-bold text-ink">
                    Comprador: {order.buyerName}
                  </p>
                  <p className="text-xs text-ink-muted">
                    {formatLimaDateTime(order.appointmentStartsAt)} · {formatPen(order.total)} (
                    {order.paymentMethod})
                  </p>
                </div>

                <div className="flex flex-wrap gap-2">
                  {order.appointmentStatus === "Pending" && (
                    <Button
                      size="sm"
                      disabled={busyId === order.id}
                      onClick={() => runAction(order.id, "confirm")}
                    >
                      Confirmar cita
                    </Button>
                  )}

                  {order.appointmentStatus === "Confirmed" && (
                    <>
                      <Dialog
                        open={activeOrder?.id === order.id}
                        onOpenChange={(open) => !open && setActiveOrder(null)}
                      >
                        <DialogTrigger asChild>
                          <Button size="sm" onClick={() => openCompleteModal(order.id)}>
                            Validar OTP / Entregar
                          </Button>
                        </DialogTrigger>
                        <DialogContent
                          title="Validar entrega presencial"
                          description="Ingresa el código OTP mostrado por el comprador."
                        >
                          <div className="space-y-4">
                            <InputField
                              label="Código OTP"
                              placeholder="Ej. 842910"
                              value={otpInput}
                              onChange={(e) => setOtpInput(e.target.value)}
                            />
                            <Button
                              onClick={submitOtp}
                              disabled={busyId === order.id || !otpInput.trim()}
                              className="w-full"
                            >
                              Confirmar entrega
                            </Button>
                          </div>
                        </DialogContent>
                      </Dialog>

                      <Button
                        size="sm"
                        variant="secondary"
                        disabled={busyId === order.id}
                        onClick={() => runAction(order.id, "no-show")}
                      >
                        Reportar No-Show
                      </Button>
                    </>
                  )}

                  <Link href={`/orders/${order.id}`} className="btn-secondary min-h-11 px-3 text-xs">
                    Ver detalle
                  </Link>
                </div>
              </CardBody>
            </Card>
          ))}
        </div>
      )}
    </main>
  );
}
