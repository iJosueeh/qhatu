"use client";

import { useEffect, useRef, useState } from "react";
import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { Icon, type IconName } from "@/components/ui/Icon";
import { apiFetch } from "@/lib/api/client";
import { useCartCount } from "@/lib/sync/qhatu-store";
import { cn } from "@/lib/utils/cn";
import { Logo } from "./Logo";

const NAV_LINKS: readonly {
  href: string;
  label: string;
  icon: IconName;
  iconMotion: string;
}[] = [
  {
    href: "/explorar",
    label: "Explorar",
    icon: "search",
    iconMotion: "group-hover:rotate-12 group-hover:scale-110",
  },
  {
    href: "/seguridad",
    label: "Seguridad",
    icon: "shield",
    iconMotion: "group-hover:-translate-y-0.5 group-hover:scale-110",
  },
  {
    href: "/reglas",
    label: "Reglas",
    icon: "book",
    iconMotion: "group-hover:-rotate-6 group-hover:scale-105",
  },
  {
    href: "/seller/plan",
    label: "Tiendas",
    icon: "bag",
    iconMotion: "group-hover:-translate-y-0.5 group-hover:scale-105",
  },
  {
    href: "/nosotros",
    label: "Nosotros",
    icon: "user",
    iconMotion: "group-hover:scale-110",
  },
];

const ACCOUNT_MENU_ITEMS: readonly {
  href: string;
  label: string;
  icon: IconName;
}[] = [
  { href: "/orders", label: "Mis pedidos", icon: "bag" },
  { href: "/appointments", label: "Mis citas", icon: "calendar" },
  { href: "/favorites", label: "Favoritos", icon: "heart" },
  { href: "/seller/products/new", label: "Publicar producto", icon: "plus" },
  { href: "/seller/products", label: "Mis publicaciones", icon: "grid" },
];

const ICON_BASE_MOTION =
  "transition-transform duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] motion-reduce:transition-none motion-reduce:transform-none";

export function Navbar({
  isAuthenticated = false,
  userName = null,
  userEmail = null,
}: {
  isAuthenticated?: boolean;
  userName?: string | null;
  userEmail?: string | null;
}) {
  const pathname = usePathname();
  const router = useRouter();
  const cartCount = useCartCount();
  const isLanding = pathname === "/";

  const [isScrolled, setIsScrolled] = useState(false);
  const [isDark, setIsDark] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const [isLoggingOut, setIsLoggingOut] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handleScroll = () => {
      setIsScrolled(window.scrollY > 24);
    };
    handleScroll();
    window.addEventListener("scroll", handleScroll, { passive: true });
    return () => window.removeEventListener("scroll", handleScroll);
  }, []);

  useEffect(() => {
    setIsDark(document.documentElement.dataset.theme === "dark");
  }, []);

  useEffect(() => {
    setMenuOpen(false);
  }, [pathname]);

  useEffect(() => {
    if (!menuOpen) return;

    const handlePointerDown = (e: PointerEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
        setMenuOpen(false);
      }
    };

    const handleKeyDown = (e: globalThis.KeyboardEvent) => {
      if (e.key === "Escape") setMenuOpen(false);
    };

    document.addEventListener("pointerdown", handlePointerDown);
    document.addEventListener("keydown", handleKeyDown);
    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [menuOpen]);

  function toggleTheme() {
    const nextDark = !isDark;
    setIsDark(nextDark);
    if (nextDark) {
      document.documentElement.dataset.theme = "dark";
    } else {
      delete document.documentElement.dataset.theme;
    }
    try {
      localStorage.setItem("qhatu_theme", nextDark ? "dark" : "light");
    } catch {
      // Ignore storage failures
    }
  }

  async function handleLogout() {
    if (isLoggingOut) return;
    setIsLoggingOut(true);
    try {
      await apiFetch("/auth/logout", { method: "POST" });
    } catch {
      // Ignore network errors and refresh session state
    } finally {
      setMenuOpen(false);
      setIsLoggingOut(false);
      router.push("/");
      router.refresh();
    }
  }

  const useCrimsonSurface = !isLanding || isScrolled;
  const firstName = userName?.trim().split(/\s+/)[0] || "Mi cuenta";

  return (
    <header
      className={cn(
        "navbar-intro-sync sticky top-0 z-40 h-16 transition-colors duration-200",
        useCrimsonSurface
          ? "border-b border-white/15 bg-[#9f1239]/95 text-white shadow-sm backdrop-blur-md"
          : "border-b border-transparent bg-[var(--bg-surface)] text-[var(--text-primary)]",
      )}
    >
      <div className="mx-auto flex h-full max-w-[1400px] items-center justify-between gap-4 px-4 sm:px-6 md:grid md:grid-cols-[1fr_auto_1fr] lg:px-10">
        <div className="justify-self-start">
          <Logo inverted={useCrimsonSurface} />
        </div>

        <nav
          aria-label="Navegación principal"
          className="hidden items-center gap-1 justify-self-center md:flex lg:gap-1.5"
        >
          {NAV_LINKS.map((item) => {
            const isActive = pathname === item.href || pathname.startsWith(`${item.href}/`);
            return (
              <Link
                key={item.href}
                href={item.href}
                aria-current={isActive ? "page" : undefined}
                className={cn(
                  "group relative inline-flex items-center gap-1.5 whitespace-nowrap rounded-xl px-3 py-2 text-xs font-semibold transition-[transform,background-color,color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.97] lg:px-3.5 lg:text-sm",
                  isActive
                    ? useCrimsonSurface
                      ? "bg-white text-[#9f1239] shadow-sm"
                      : "bg-[#ffe4e6] text-[#9f1239]"
                    : useCrimsonSurface
                      ? "text-rose-100 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-white/15 [@media(hover:hover)_and_(pointer:fine)]:hover:text-white"
                      : "text-ink-secondary [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:text-ink",
                )}
              >
                <Icon
                  name={item.icon}
                  className={cn("h-4 w-4 shrink-0", ICON_BASE_MOTION, item.iconMotion)}
                />
                <span>{item.label}</span>
              </Link>
            );
          })}
        </nav>

        <div className="flex shrink-0 items-center gap-1.5 justify-self-end sm:gap-2">
          <Link
            href="/explorar"
            aria-label="Buscar en catálogo"
            title="Buscar en catálogo"
            className={cn(
              "group grid h-10 w-10 place-items-center rounded-xl transition-[transform,background-color,color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.95] md:hidden",
              useCrimsonSurface
                ? "text-rose-100 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-white/15 [@media(hover:hover)_and_(pointer:fine)]:hover:text-white"
                : "text-ink-secondary [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:text-ink",
            )}
          >
            <Icon
              name="search"
              className={cn("h-5 w-5", ICON_BASE_MOTION, "group-hover:rotate-12 group-hover:scale-110")}
            />
          </Link>

          <button
            type="button"
            onClick={toggleTheme}
            aria-label={isDark ? "Cambiar a tema claro" : "Cambiar a tema oscuro"}
            title={isDark ? "Tema claro" : "Tema oscuro"}
            className={cn(
              "group grid h-10 w-10 place-items-center rounded-xl transition-[transform,background-color,color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.95]",
              useCrimsonSurface
                ? "text-rose-100 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-white/15 [@media(hover:hover)_and_(pointer:fine)]:hover:text-white"
                : "text-ink-secondary [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:text-ink",
            )}
          >
            <span className="relative grid h-5 w-5 place-items-center">
              <Icon
                name="sun"
                className={cn(
                  "col-start-1 row-start-1 h-5 w-5 transition-[opacity,transform] duration-220 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] motion-reduce:transition-none motion-reduce:transform-none",
                  isDark
                    ? "rotate-0 scale-100 opacity-100 group-hover:rotate-12"
                    : "-rotate-90 scale-75 opacity-0",
                )}
              />
              <Icon
                name="moon"
                className={cn(
                  "col-start-1 row-start-1 h-5 w-5 transition-[opacity,transform] duration-220 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] motion-reduce:transition-none motion-reduce:transform-none",
                  !isDark
                    ? "rotate-0 scale-100 opacity-100 group-hover:-rotate-12"
                    : "rotate-90 scale-75 opacity-0",
                )}
              />
            </span>
          </button>

          {isAuthenticated ? (
            <>
              <Link
                href="/cart"
                aria-label="Mi carrito"
                title="Mi carrito"
                className={cn(
                  "group relative grid h-10 w-10 place-items-center rounded-xl transition-[transform,background-color,color] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.95]",
                  useCrimsonSurface
                    ? "text-rose-100 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-white/15 [@media(hover:hover)_and_(pointer:fine)]:hover:text-white"
                    : "text-ink-secondary [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted [@media(hover:hover)_and_(pointer:fine)]:hover:text-ink",
                )}
              >
                <Icon
                  name="bag"
                  className={cn(
                    "h-5 w-5",
                    ICON_BASE_MOTION,
                    "group-hover:-translate-y-0.5 group-hover:-rotate-6",
                  )}
                />
                {cartCount > 0 && (
                  <span className="tabular absolute right-0.5 top-0.5 grid h-4 min-w-4 place-items-center rounded-full bg-[#fbbf24] px-1 text-[10px] font-bold text-[#111827] shadow-sm">
                    {cartCount > 99 ? "99+" : cartCount}
                  </span>
                )}
              </Link>

              <div ref={dropdownRef} className="relative">
                <button
                  type="button"
                  aria-expanded={menuOpen}
                  aria-haspopup="menu"
                  onClick={() => setMenuOpen((prev) => !prev)}
                  className={cn(
                    "group inline-flex h-10 items-center gap-2 rounded-xl px-3 text-xs font-bold shadow-sm transition-[transform,background-color,color,box-shadow] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.97]",
                    useCrimsonSurface
                      ? "bg-white text-[#9f1239] [@media(hover:hover)_and_(pointer:fine)]:hover:bg-rose-50"
                      : "bg-[#be123c] text-white [@media(hover:hover)_and_(pointer:fine)]:hover:bg-[#9f1239]",
                  )}
                >
                  <Icon name="user" className="h-4 w-4 shrink-0" />
                  <span className="hidden max-w-[110px] truncate sm:inline">
                    Hola, {firstName}
                  </span>
                  <Icon
                    name="chevron"
                    className={cn(
                      "h-3.5 w-3.5 shrink-0 transition-transform duration-180 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] motion-reduce:transition-none",
                      menuOpen ? "rotate-180" : "rotate-0",
                    )}
                  />
                </button>

                <div
                  role="menu"
                  aria-label="Menú de cuenta"
                  inert={!menuOpen || undefined}
                  className={cn(
                    "absolute right-0 top-[calc(100%+8px)] w-60 origin-top-right rounded-2xl border border-subtle bg-surface-elevated p-1.5 text-ink shadow-xl transition-[opacity,transform] [transition-timing-function:var(--ease-out)] motion-reduce:transition-none",
                    menuOpen
                      ? "pointer-events-auto scale-100 translate-y-0 opacity-100 duration-180"
                      : "pointer-events-none scale-95 -translate-y-1 opacity-0 duration-150",
                  )}
                >
                  <div className="border-b border-subtle px-3 py-2.5">
                    <p className="truncate text-xs font-bold text-ink">
                      {userName || "Estudiante verificado"}
                    </p>
                    {userEmail && (
                      <p className="truncate text-[11px] text-ink-muted">{userEmail}</p>
                    )}
                  </div>

                  <div className="py-1">
                    {ACCOUNT_MENU_ITEMS.map((item) => (
                      <Link
                        key={item.href}
                        href={item.href}
                        role="menuitem"
                        onClick={() => setMenuOpen(false)}
                        className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-xs font-semibold text-ink-secondary transition-colors duration-150 hover:bg-surface-muted hover:text-ink"
                      >
                        <Icon name={item.icon} className="h-4 w-4 text-[var(--accent-crimson)]" />
                        <span>{item.label}</span>
                      </Link>
                    ))}
                  </div>

                  <div className="border-t border-subtle pt-1">
                    <button
                      type="button"
                      role="menuitem"
                      disabled={isLoggingOut}
                      onClick={handleLogout}
                      className="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-left text-xs font-bold text-[var(--accent-crimson)] transition-colors duration-150 hover:bg-[var(--badge-crimson-bg)] disabled:opacity-60"
                    >
                      <Icon name="x" className="h-4 w-4" />
                      <span>{isLoggingOut ? "Cerrando..." : "Cerrar sesión"}</span>
                    </button>
                  </div>
                </div>
              </div>
            </>
          ) : (
            <Link
              href="/auth/login"
              aria-label="Ingresar"
              title="Ingresar"
              className={cn(
                "group grid h-10 w-10 place-items-center rounded-xl shadow-sm transition-[transform,background-color,color,box-shadow] duration-150 [transition-timing-function:cubic-bezier(0.23,1,0.32,1)] active:scale-[0.95]",
                useCrimsonSurface
                  ? "bg-white text-[#9f1239] [@media(hover:hover)_and_(pointer:fine)]:hover:bg-rose-50"
                  : "bg-[#be123c] text-white [@media(hover:hover)_and_(pointer:fine)]:hover:bg-[#9f1239]",
              )}
            >
              <Icon
                name="user"
                className={cn("h-5 w-5", ICON_BASE_MOTION, "group-hover:scale-110")}
              />
            </Link>
          )}
        </div>
      </div>
    </header>
  );
}
