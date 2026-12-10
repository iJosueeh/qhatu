import Link from "next/link";
import { ProductForm } from "@/components/seller/ProductForm";

export default function NewSellerProductPage() {
  return (
    <main className="mx-auto max-w-2xl px-4 py-8 md:px-6">
      <div className="mb-6 flex items-center justify-between">
        <div>
          <span className="eyebrow">Vender en campus</span>
          <h1 className="display mt-2 text-2xl font-bold text-ink">Nueva publicación</h1>
        </div>
        <Link href="/seller/products" className="btn-secondary">
          Mis productos
        </Link>
      </div>
      <ProductForm />
    </main>
  );
}
