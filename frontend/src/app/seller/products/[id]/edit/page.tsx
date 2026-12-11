"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useParams, useRouter } from "next/navigation";
import { ProductForm } from "@/components/seller/ProductForm";
import { R2ImageUploader } from "@/components/seller/R2ImageUploader";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { Skeleton } from "@/components/ui/Skeleton";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { ProductDetailResponse, ProductImageResponse } from "@/lib/api/types";
import { emitSyncEvent } from "@/lib/sync/broadcast-bus";

export default function EditSellerProductPage() {
  const params = useParams<{ id: string }>();
  const router = useRouter();
  const [product, setProduct] = useState<ProductDetailResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    apiFetch<ProductDetailResponse>(`/products/${params.id}`)
      .then(setProduct)
      .catch((err) => {
        if (err instanceof ApiProblemError) setError(err.problem.detail ?? err.message);
      })
      .finally(() => setLoading(false));
  }, [params.id]);

  function handleUploaded(img: ProductImageResponse) {
    setProduct((prev) => (prev ? { ...prev, images: [...prev.images, img] } : prev));
    emitSyncEvent({ type: "PRODUCT_UPDATED", productId: params.id });
  }

  async function handleDelete() {
    if (!product) return;
    try {
      await apiFetch(`/products/${product.id}`, { method: "DELETE" });
      emitSyncEvent({ type: "PRODUCT_UPDATED", productId: product.id });
      router.push("/seller/products");
    } catch (err) {
      if (err instanceof ApiProblemError) setError(err.problem.detail ?? err.message);
    }
  }

  return (
    <main className="mx-auto max-w-2xl space-y-6 px-4 py-8 md:px-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <span className="eyebrow">Editar publicación</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink">
            Detalles y fotos en R2
          </h1>
        </div>
        <Link href="/seller/products" className="btn-secondary">
          Volver
        </Link>
      </div>

      {error && <AlertBanner tone="error">{error}</AlertBanner>}

      {loading || !product ? (
        <Skeleton className="h-72 w-full rounded-2xl" />
      ) : (
        <>
          <Card>
            <CardBody className="p-6">
              <R2ImageUploader
                productId={product.id}
                images={product.images}
                onUploaded={handleUploaded}
              />
            </CardBody>
          </Card>

          <ProductForm initial={product} />

          <div className="flex justify-end">
            <Button variant="danger" onClick={handleDelete}>
              Eliminar publicación
            </Button>
          </div>
        </>
      )}
    </main>
  );
}
