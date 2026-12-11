import Link from "next/link";
import { redirect } from "next/navigation";
import { Badge } from "@/components/ui/Badge";
import { Card, CardBody } from "@/components/ui/Card";
import { serverApiFetch } from "@/lib/api/server";
import type { OrderSummaryResponse, PagedResponse } from "@/lib/api/types";
import { formatPen } from "@/lib/utils/cn";
import { formatLimaDateTime } from "@/lib/utils/lima-time";

export const dynamic = "force-dynamic";

export default async function OrdersPage({
  searchParams,
}: {
  searchParams: Promise<{ role?: string }>;
}) {
  const sp = await searchParams;
  const role = sp.role === "seller" ? "seller" : "buyer";

  const data = await serverApiFetch<PagedResponse<OrderSummaryResponse>>(
    `/orders?role=${role}&page=1&pageSize=30`,
    { requireAuth: true, cache: "no-store" },
  );

  if (!data) {
    redirect("/auth/login");
  }

  return (
    <main className="mx-auto max-w-4xl px-4 py-8 md:px-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <span className="eyebrow">Historial</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink md:text-3xl">
            Mis pedidos
          </h1>
        </div>
        <div className="flex gap-2">
          <Link
            href="/orders?role=buyer"
            className={role === "buyer" ? "btn-primary" : "btn-secondary"}
          >
            Como comprador
          </Link>
          <Link
            href="/orders?role=seller"
            className={role === "seller" ? "btn-primary" : "btn-secondary"}
          >
            Como vendedor
          </Link>
        </div>
      </div>

      {data.items.length === 0 ? (
        <div className="mt-8 rounded-2xl border border-dashed border-strong bg-surface-elevated p-10 text-center">
          <p className="font-bold text-ink">No hay pedidos registrados</p>
        </div>
      ) : (
        <div className="mt-6 space-y-3">
          {data.items.map((order) => (
            <Link key={order.id} href={`/orders/${order.id}`} className="block">
              <Card className="spotlight-card">
                <CardBody className="flex flex-wrap items-center justify-between gap-4">
                  <div>
                    <div className="flex items-center gap-2">
                      <Badge variant={order.status === "Delivered" ? "emerald" : "amber"}>
                        {order.status}
                      </Badge>
                      <span className="text-xs text-ink-muted">{order.campusName}</span>
                    </div>
                    <p className="mt-2 text-sm font-bold text-ink">
                      {role === "buyer"
                        ? `Vendedor: ${order.sellerName}`
                        : `Comprador: ${order.buyerName}`}
                    </p>
                    <p className="text-xs text-ink-muted">
                      Cita: {formatLimaDateTime(order.appointmentStartsAt)}
                    </p>
                  </div>
                  <div className="text-right">
                    <div className="tabular text-lg font-bold text-ink">
                      {formatPen(order.total)}
                    </div>
                    <div className="text-xs text-ink-muted">{order.paymentMethod}</div>
                  </div>
                </CardBody>
              </Card>
            </Link>
          ))}
        </div>
      )}
    </main>
  );
}
