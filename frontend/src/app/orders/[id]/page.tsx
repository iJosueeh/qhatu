import { notFound, redirect } from "next/navigation";
import { OrderDetailClient } from "@/components/orders/OrderDetailClient";
import { serverApiFetch } from "@/lib/api/server";
import type { OrderDetailResponse } from "@/lib/api/types";

export const dynamic = "force-dynamic";

export default async function OrderDetailPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  const order = await serverApiFetch<OrderDetailResponse>(`/orders/${id}`, {
    requireAuth: true,
    cache: "no-store",
  });

  if (!order) {
    redirect("/auth/login");
  }
  if (!order.id) {
    notFound();
  }

  return (
    <main className="px-4 py-8 md:px-6">
      <OrderDetailClient order={order} />
    </main>
  );
}
