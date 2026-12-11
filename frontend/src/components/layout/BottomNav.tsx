"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { Icon, type IconName } from "@/components/ui/Icon";
import { useCartCount } from "@/lib/sync/qhatu-store";
import { cn } from "@/lib/utils/cn";

interface NavItem {
  name: IconName;
  label: string;
  href: string;
  isPrimary?: boolean;
  showBadge?: boolean;
}

const ITEMS: NavItem[] = [
  { name: "home", label: "Inicio", href: "/" },
  { name: "grid", label: "Explorar", href: "/explorar" },
  { name: "plus", label: "Publicar", href: "/seller/products/new", isPrimary: true },
  { name: "calendar", label: "Citas", href: "/appointments" },
  { name: "bag", label: "Carrito", href: "/cart", showBadge: true },
];

export function BottomNav() {
  const pathname = usePathname();
  const cartCount = useCartCount();

  return (
    <nav
      aria-label="Navegación móvil"
      className="fixed inset-x-0 bottom-0 z-40 border-t border-subtle bg-surface/95 px-2 pb-[max(8px,env(safe-area-inset-bottom))] pt-2 backdrop-blur-md md:hidden"
    >
      <div className="mx-auto flex max-w-md items-end justify-around">
        {ITEMS.map((item) => {
          const isActive =
            item.href === "/" ? pathname === "/" : pathname.startsWith(item.href.split("#")[0]);

          return (
            <Link
              key={item.label}
              href={item.href}
              className={cn(
                "relative flex min-h-11 min-w-14 flex-col items-center justify-center gap-1 text-[10px] font-medium transition-transform duration-100 ease-out active:scale-[0.94]",
                item.isPrimary
                  ? "text-[var(--accent-crimson)]"
                  : isActive
                    ? "text-ink font-semibold"
                    : "text-ink-muted",
              )}
            >
              <span
                className={
                  item.isPrimary
                    ? "-mt-7 grid h-13 w-13 place-items-center rounded-2xl bg-[#be123c] text-white shadow-lg ring-4 ring-surface"
                    : "relative"
                }
              >
                <Icon name={item.name} className={item.isPrimary ? "h-6 w-6" : "h-5 w-5"} />
                {item.showBadge && cartCount > 0 && (
                  <span className="absolute -right-1.5 -top-1 h-2.5 w-2.5 rounded-full bg-amber-500 ring-2 ring-surface" />
                )}
              </span>
              {item.label}
            </Link>
          );
        })}
      </div>
    </nav>
  );
}
