import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import { Logo } from "./Logo";

const COLUMNS = [
  {
    title: "Plataforma",
    links: [
      { label: "Explorar catálogo", href: "/explorar" },
      { label: "Acerca de Qhatu", href: "/nosotros" },
      { label: "Seguridad en campus", href: "/seguridad" },
      { label: "Publicar producto", href: "/seller/products/new" },
      { label: "Qhatu Tienda", href: "/seller/plan" },
    ],
  },
  {
    title: "Pedidos y citas",
    links: [
      { label: "Mi carrito", href: "/cart" },
      { label: "Mis pedidos", href: "/orders" },
      { label: "Gestión de citas", href: "/appointments" },
      { label: "Mis horarios", href: "/seller/availabilities" },
    ],
  },
  {
    title: "Cuenta y legal",
    links: [
      { label: "Iniciar sesión", href: "/auth/login" },
      { label: "Registro universitario", href: "/auth/register" },
      { label: "Favoritos", href: "/favorites" },
      { label: "Términos y condiciones", href: "/terminos" },
      { label: "Política de privacidad", href: "/privacidad" },
      { label: "Reglas de uso", href: "/reglas" },
    ],
  },
];

export function Footer() {
  return (
    <footer className="bg-campus-crimson pb-28 pt-12 text-white md:pb-10">
      <div className="mx-auto grid max-w-7xl gap-10 px-4 md:grid-cols-2 md:px-6 lg:grid-cols-5">
        <div className="lg:col-span-2">
          <Logo inverted />
          <p className="mt-4 text-sm text-rose-100">Compra y vende entre estudiantes dentro de tu campus, sin envío.</p>
          <div className="mt-5 inline-flex max-w-sm items-center gap-2 rounded-full border border-white/20 bg-white/10 px-3.5 py-2 text-xs font-bold text-white backdrop-blur-sm">
            <Icon name="shield" className="h-4 w-4 shrink-0 text-[#6ee7b7]" />
            Entregas seguras dentro de tu universidad
          </div>
        </div>
        {COLUMNS.map((col) => (
          <div key={col.title}>
            <h2 className="text-sm font-bold text-white">{col.title}</h2>
            <div className="mt-4 flex flex-col gap-3">
              {col.links.map((link) => (
                <Link
                  key={link.label}
                  href={link.href}
                  className="text-xs font-medium text-rose-100 underline-offset-4 transition-colors hover:text-white hover:underline"
                >
                  {link.label}
                </Link>
              ))}
            </div>
          </div>
        ))}
      </div>

      <div className="mx-auto mt-10 flex max-w-7xl flex-wrap items-center justify-between gap-2 border-t border-white/15 px-4 pt-6 text-xs text-rose-100 md:px-6">
        <span>© {new Date().getFullYear()} Qhatu · Marketplace universitario</span>
        <span className="font-semibold text-white">Desarrollado por IJosueeh</span>
      </div>
    </footer>
  );
}
