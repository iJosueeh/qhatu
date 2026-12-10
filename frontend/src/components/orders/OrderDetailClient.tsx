"use client";

import dynamic from "next/dynamic";
import { AlertBanner, Card, CardBody, CardFooter, CardHeader } from "@/components/ui/Card";
import { Badge } from "@/components/ui/Badge";
import { Icon } from "@/components/ui/Icon";
import { Skeleton } from "@/components/ui/Skeleton";
import { useRealtimeSync } from "@/hooks/useRealtimeSync";
import type { OrderDetailResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";
import { formatLimaDateTime } from "@/lib/utils/lima-time";

const DynamicOrderQrCard = dynamic(
  () => import("./OrderQrCard").then((m) => m.OrderQrCard),
  {
    ssr: false,
    loading: () => <Skeleton className="mx-auto h-60 w-60 rounded-2xl" />,
  },
);

export function OrderDetailClient({ order }: { order: OrderDetailResponse }) {
  const isActive = order.status === "PendingAppointment" || order.status === "Confirmed";

  useRealtimeSync({
    pollActive: isActive,
    revalidateOnFocus: isActive,
  });

  const badgeVariant =
    order.status === "Delivered"
      ? "emerald"
      : order.status === "Cancelled"
        ? "danger"
        : order.status === "Confirmed"
          ? "blue"
          : "amber";

  return (
    <div className="mx-auto max-w-xl space-y-5">
      <div className="text-center">
        <Badge variant={badgeVariant}>{order.status}</Badge>
        <h1 className="display mt-3 text-2xl font-bold text-ink">
          Cita en {order.campusName}
        </h1>
        <p className="mt-1 text-sm text-ink-secondary">
          {formatLimaDateTime(order.appointment.startsAt)} –{" "}
          {formatLimaDateTime(order.appointment.endsAt).slice(-5)} (Lima)
        </p>
      </div>

      <Card className="overflow-hidden">
        <CardHeader className="flex items-start gap-3">
          <span className="grid h-11 w-11 shrink-0 place-items-center rounded-2xl bg-[var(--badge-amber-bg)] text-[var(--badge-amber-text)]">
            <Icon name="pin" />
          </span>
          <div>
            <div className="text-xs font-medium text-ink-muted">Punto seguro de encuentro</div>
            <div className="mt-0.5 font-bold text-ink">
              {order.appointment.meetingPointName}
            </div>
            <div className="mt-0.5 text-xs text-ink-muted">
              {order.appointment.meetingPointReference}
            </div>
          </div>
        </CardHeader>

        {order.appointment.otpCode && (
          <CardBody className="space-y-4 text-center">
            <DynamicOrderQrCard value={order.appointment.otpCode} />
            <div>
              <p className="text-xs text-ink-muted">
                Si la cámara no funciona, comparte este código OTP
              </p>
              <div className="tabular mt-1.5 text-3xl font-bold tracking-[0.2em] text-ink">
                {order.appointment.otpCode}
              </div>
            </div>
          </CardBody>
        )}

        <CardFooter className="space-y-2">
          {order.items.map((item) => (
            <div key={item.productId} className="flex justify-between text-xs text-ink-secondary">
              <span>
                {item.quantity}x {item.productTitle}
              </span>
              <span className="tabular font-semibold">
                {formatPen(item.unitPrice * item.quantity)}
              </span>
            </div>
          ))}
          <div className="flex justify-between border-t border-subtle pt-2 text-sm font-bold text-ink">
            <span>Total ({order.paymentMethod})</span>
            <span className="tabular">{formatPen(order.total)}</span>
          </div>
        </CardFooter>
      </Card>

      <AlertBanner tone="warning" title="Recuerda antes de pagar">
        Revisa que el producto coincida con la publicación antes de mostrar tu código OTP/QR y
        realizar el pago contraentrega.
      </AlertBanner>
    </div>
  );
}
