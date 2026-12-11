# Qhatu — Sistema de Diseño y Tokens Semánticos (Claro / Oscuro)

Este documento define las reglas de color, superficie, contraste y transiciones para el frontend de Qhatu (`Tailwind CSS v4` + `Next.js`). Toda nueva vista (`/explorar`, `/products/[id]`, `/orders`, `/seller/*`, etc.) **debe usar exclusivamente tokens semánticos** en lugar de valores hexadecimales fijos (`#ffffff`, `#111827`, `bg-slate-50`, etc.) para heredar compatibilidad automática entre modo Claro (`:root`) y modo Oscuro (`html[data-theme="dark"]`).

---

## 1. Superficies (Backgrounds)

Mapeadas en `@theme inline` dentro de `src/app/globals.css`:

| Clase Tailwind | Variable CSS | Uso recomendado |
| --- | --- | --- |
| `bg-canvas` | `--bg-canvas` | Fondo base del documento (`<body>`), contenedores secundarios y áreas de menor jerarquía. |
| `bg-surface` | `--bg-surface` | Secciones principales de la landing y barras de navegación neutras. |
| `bg-surface-elevated` | `--bg-surface-elevated` | Tarjetas (`Card`), modales (`Dialog`), menús desplegables (`Select`, `Navbar` dropdown), acordeones activos e inputs. |
| `bg-surface-muted` | `--bg-surface-muted` | Cabeceras de tabla (`thead`), tracks de `Tabs`, placeholders de imagen, skeletons y estados hover sutiles. |
| `bg-mint` / `.bg-campus-mint` | `--bg-mint` | Secciones de descanso visual con tinte menta institucional. |
| `bg-crimson` / `.bg-campus-crimson` | `--bg-crimson` | Secciones de marca carmesí (`HowItWorks`, `PricingSection`, `Footer`, cabeceras hero internas). En Dark usa `#881337` para comodidad visual. |

### Regla de elevación en tarjetas
- **Modo Claro:** elevación mediante sombra suave (`shadow-[var(--shadow-card)]` / `shadow-[var(--shadow-float)]`) y borde `border-subtle`.
- **Modo Oscuro:** profundidad limpia con `bg-surface-elevated` y borde sutil (`border-subtle`, equivalente a `rgba(255, 255, 255, 0.10)`).

---

## 2. Tipografía y Contraste (WCAG AA/AAA)

| Clase Tailwind | Variable CSS | Contraste Light | Contraste Dark | Uso |
| --- | --- | --- | --- | --- |
| `text-ink` | `--text-primary` | `> 17:1` (`#111827`) | `> 15:1` (`#f8fafc`) | Títulos (`h1`–`h3`), precios, etiquetas clave y texto principal. |
| `text-ink-secondary` | `--text-secondary` | `~ 10.3:1` (`#334155`) | `~ 11.3:1` (`#cbd5e1`) | Párrafos, descripciones y celdas secundarias de tablas. |
| `text-ink-muted` | `--text-muted` | `~ 7.5:1` (`#475569`) | `~ 6.8:1` (`#94a3b8`) | Metadatos, breadcrumbs, placeholders, hints y subtítulos de apoyo. |

> **Regla sobre fondos de marca (`bg-campus-crimson` / `bg-[#0b1120]`):** Usar `text-white` para títulos y `text-rose-100` o `text-slate-300` para cuerpo. Nunca usar `text-ink` sobre un fondo que permanece oscuro en ambos temas.

---

## 3. Bordes, Sombras y Acentos

- `border-subtle` (`--border-subtle`): separadores de tarjetas, filas de tabla, inputs y dividers.
- `border-strong` (`--border-strong`): estados hover de controles secundarios y bordes dashed en estados vacíos.
- **Acentos de texto con alto contraste en ambos modos:**
  - `text-[var(--accent-emerald)]` (`#047857` Light / `#34d399` Dark)
  - `text-[var(--accent-crimson)]` (`#be123c` Light / `#fb7185` Dark)
  - `text-[var(--accent-cobalt)]` (`#1d4ed8` Light / `#60a5fa` Dark)
  - `text-[var(--accent-amber)]` (`#92400e` Light / `#fcd34d` Dark)

---

## 4. Badges Semánticos

Usa `<Badge variant="..." />` de `@/components/ui/Badge` o las variables `--badge-<tono>-bg`, `--badge-<tono>-text` y `--badge-<tono>-border`:

- `emerald`: verificación `.edu`, envío `S/ 0`, estados confirmados/activos.
- `crimson` (`danger`): alertas de error, sin stock, tags de plan `Qhatu Tienda`.
- `amber`: última unidad, reputación (`★`), horarios pico, advertencias.
- `cobalt` (`blue`): información institucional y guías de seguridad.
- `neutral`: categorías o estados neutros (`bg-surface-muted text-ink-secondary`).

---

## 5. Olas SVG Dinámicas (`WaveDivider`)

Nunca pases colores hexadecimales estáticos a `<WaveDivider />`. Usa los presets semánticos alineados a las secciones adyacentes:

```tsx
<WaveDivider from="surface" to="mint" variant="a" />
<WaveDivider from="mint" to="crimson" variant="b" />
<WaveDivider from="crimson" to="surface" variant="c" />
```

Presets disponibles: `"canvas" | "surface" | "mint" | "crimson"`.
