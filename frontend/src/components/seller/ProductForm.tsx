"use client";

import { useEffect, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField, TextareaField } from "@/components/ui/Field";
import { Select, SelectField } from "@/components/ui/Select";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type {
  CampusResponse,
  CategoryResponse,
  ProductDetailResponse,
  ProductStatus,
} from "@/lib/api/types";
import { emitSyncEvent } from "@/lib/sync/broadcast-bus";

export function ProductForm({ initial }: { initial?: ProductDetailResponse }) {
  const router = useRouter();
  const [campuses, setCampuses] = useState<CampusResponse[]>([]);
  const [categories, setCategories] = useState<CategoryResponse[]>([]);

  const [title, setTitle] = useState(initial?.title ?? "");
  const [description, setDescription] = useState(initial?.description ?? "");
  const [price, setPrice] = useState(initial ? String(initial.price) : "");
  const [stock, setStock] = useState(initial ? String(initial.stock) : "1");
  const [campusId, setCampusId] = useState(initial?.campusId ?? "");
  const [categoryId, setCategoryId] = useState(initial?.categoryId ?? "");
  const [status, setStatus] = useState<ProductStatus>(initial?.status ?? "Active");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    Promise.all([
      apiFetch<{ id: string }[]>("/universities").then((u) =>
        u[0] ? apiFetch<CampusResponse[]>(`/universities/${u[0].id}/campuses`) : [],
      ),
      apiFetch<CategoryResponse[]>("/categories"),
    ])
      .then(([camps, cats]) => {
        setCampuses(camps);
        setCategories(cats);
        if (!campusId && camps[0]) setCampusId(camps[0].id);
        if (!categoryId && cats[0]) setCategoryId(cats[0].id);
      })
      .catch(() => undefined);
  }, [campusId, categoryId]);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setError(null);

    const payload = {
      title: title.trim(),
      description: description.trim(),
      price: Number(price),
      stock: Number(stock),
      categoryId,
      campusId,
      status,
      ...(initial ? { version: initial.version } : {}),
    };

    try {
      const saved = await apiFetch<ProductDetailResponse>(
        initial ? `/products/${initial.id}` : "/products",
        {
          method: initial ? "PUT" : "POST",
          body: payload,
        },
      );
      emitSyncEvent({ type: "PRODUCT_UPDATED", productId: saved.id });
      router.push(`/seller/products/${saved.id}/edit`);
      router.refresh();
    } catch (err) {
      if (err instanceof ApiProblemError) {
        if (err.status === 401) {
          router.push("/auth/login?next=/seller/products/new");
          return;
        }
        setError(err.problem.detail ?? err.message);
      } else {
        setError("No se pudo guardar la publicación.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <Card>
      <CardBody className="space-y-4 p-6">
        {error && <AlertBanner tone="error">{error}</AlertBanner>}

        <form onSubmit={onSubmit} className="space-y-4">
          <InputField
            label="Título"
            required
            minLength={3}
            maxLength={160}
            placeholder="Calculadora Científica Casio fx-991LA X"
            value={title}
            onChange={(e) => setTitle(e.target.value)}
          />

          <TextareaField
            label="Descripción"
            required
            minLength={10}
            rows={4}
            placeholder="Estado, accesorios incluidos, cursos recomendados..."
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />

          <div className="grid gap-4 sm:grid-cols-2">
            <InputField
              label="Precio (S/)"
              type="number"
              step="0.10"
              min="0.10"
              required
              value={price}
              onChange={(e) => setPrice(e.target.value)}
            />
            <InputField
              label="Stock disponible"
              type="number"
              min="0"
              max="10000"
              required
              value={stock}
              onChange={(e) => setStock(e.target.value)}
            />
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <SelectField label="Sede de entrega">
              <Select
                ariaLabel="Sede de entrega"
                value={campusId}
                onValueChange={setCampusId}
                placeholder="Selecciona sede"
                options={campuses.map((c) => ({ value: c.id, label: c.name }))}
              />
            </SelectField>
            <SelectField label="Categoría">
              <Select
                ariaLabel="Categoría"
                value={categoryId}
                onValueChange={setCategoryId}
                placeholder="Selecciona categoría"
                options={categories.map((c) => ({ value: c.id, label: c.name }))}
              />
            </SelectField>
          </div>

          {initial && (
            <SelectField label="Estado de publicación">
              <Select
                ariaLabel="Estado de publicación"
                value={status}
                onValueChange={(v) => setStatus(v as ProductStatus)}
                placeholder="Estado"
                options={[
                  { value: "Active", label: "Activo" },
                  { value: "Paused", label: "Pausado" },
                  { value: "Draft", label: "Borrador" },
                ]}
              />
            </SelectField>
          )}

          <Button type="submit" disabled={submitting} size="lg" className="w-full">
            {submitting
              ? "Guardando..."
              : initial
                ? "Guardar cambios"
                : "Crear publicación y subir fotos"}
          </Button>
        </form>
      </CardBody>
    </Card>
  );
}
