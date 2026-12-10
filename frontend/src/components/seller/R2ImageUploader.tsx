"use client";

import { useState, type ChangeEvent } from "react";
import Image from "next/image";
import { AlertBanner } from "@/components/ui/Card";
import { Icon } from "@/components/ui/Icon";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { PresignedUploadResponse, ProductImageResponse } from "@/lib/api/types";

const ALLOWED_TYPES = new Set(["image/jpeg", "image/png", "image/webp"]);
const MAX_BYTES = 5 * 1024 * 1024;

export function R2ImageUploader({
  productId,
  images,
  onUploaded,
}: {
  productId: string;
  images: ProductImageResponse[];
  onUploaded: (image: ProductImageResponse) => void;
}) {
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function handleFile(e: ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    e.target.value = "";
    if (!file) return;

    setError(null);
    if (!ALLOWED_TYPES.has(file.type)) {
      setError("Formato no permitido. Usa JPG, PNG o WebP.");
      return;
    }
    if (file.size > MAX_BYTES) {
      setError("La imagen supera el máximo de 5 MB.");
      return;
    }
    if (images.length >= 5) {
      setError("Máximo 5 imágenes por publicación.");
      return;
    }

    setUploading(true);
    try {
      const presigned = await apiFetch<PresignedUploadResponse>(
        `/products/${productId}/presigned-upload`,
        {
          method: "POST",
          body: { contentType: file.type, fileSizeBytes: file.size },
        },
      );

      // Subida directa del navegador a Cloudflare R2 (prohibido pasar binarios por BFF)
      const putRes = await fetch(presigned.uploadUrl, {
        method: "PUT",
        headers: { "Content-Type": file.type },
        body: file,
      });
      if (!putRes.ok) {
        throw new Error("Falló la subida directa a Cloudflare R2.");
      }

      const confirmed = await apiFetch<ProductImageResponse>(`/products/${productId}/images`, {
        method: "POST",
        body: {
          r2ObjectKey: presigned.r2ObjectKey,
          publicUrl: presigned.publicUrl,
          isPrimary: images.length === 0,
          sortOrder: images.length + 1,
        },
      });
      onUploaded(confirmed);
    } catch (err) {
      setError(
        err instanceof ApiProblemError
          ? (err.problem.detail ?? err.message)
          : err instanceof Error
            ? err.message
            : "No se pudo subir la imagen.",
      );
    } finally {
      setUploading(false);
    }
  }

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between">
        <span className="text-xs font-semibold text-ink-secondary">
          Fotos del producto ({images.length}/5 · directo a R2)
        </span>
      </div>

      {error && <AlertBanner tone="error">{error}</AlertBanner>}

      <div className="grid grid-cols-3 gap-3 sm:grid-cols-5">
        {images.map((img) => (
          <div
            key={img.id}
            className="relative aspect-square overflow-hidden rounded-xl border border-subtle bg-surface-muted"
          >
            <Image src={img.publicUrl} alt="Producto" fill sizes="120px" className="object-cover" />
            {img.isPrimary && (
              <span className="absolute bottom-1 left-1 rounded bg-emerald-600 px-1.5 py-0.5 text-[9px] font-bold text-white">
                Principal
              </span>
            )}
          </div>
        ))}

        {images.length < 5 && (
          <label className="grid aspect-square cursor-pointer place-items-center rounded-xl border-2 border-dashed border-strong bg-surface-muted/50 text-center transition hover:border-emerald-500 hover:bg-[var(--badge-emerald-bg)]">
            <input
              type="file"
              accept="image/jpeg,image/png,image/webp"
              disabled={uploading}
              onChange={handleFile}
              className="sr-only"
            />
            <div className="p-2">
              <Icon name="camera" className="mx-auto h-5 w-5 text-[var(--accent-emerald)]" />
              <span className="mt-1 block text-[10px] font-semibold text-ink-secondary">
                {uploading ? "Subiendo..." : "Agregar"}
              </span>
            </div>
          </label>
        )}
      </div>
    </div>
  );
}
