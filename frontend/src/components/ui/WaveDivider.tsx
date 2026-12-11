export type WaveSurface = "canvas" | "surface" | "mint" | "crimson";

const SURFACE_TOKENS: Record<WaveSurface, string> = {
  canvas: "var(--bg-canvas)",
  surface: "var(--bg-surface)",
  mint: "var(--bg-mint)",
  crimson: "var(--bg-crimson)",
};

interface WaveDividerProps {
  from?: WaveSurface;
  to?: WaveSurface;
  fromColor?: string;
  toColor?: string;
  variant?: "a" | "b" | "c";
  className?: string;
}

const WAVE_PATHS: Record<"a" | "b" | "c", string> = {
  a: "M0,36 C240,72 480,0 720,34 C960,68 1200,12 1440,38 L1440,72 L0,72 Z",
  b: "M0,24 C320,70 640,4 960,42 C1160,64 1320,26 1440,18 L1440,72 L0,72 Z",
  c: "M0,44 C280,6 560,68 880,28 C1120,-2 1300,48 1440,32 L1440,72 L0,72 Z",
};

/**
 * Separador SVG curvo tipo ola para transiciones orgánicas entre secciones.
 * Usa presets semánticos (`surface`, `mint`, `crimson`, `canvas`) o tokens CSS
 * para cambiar instantáneamente entre modo claro y oscuro.
 */
export function WaveDivider({
  from,
  to,
  fromColor,
  toColor,
  variant = "a",
  className = "",
}: WaveDividerProps) {
  const resolvedFrom = from ? SURFACE_TOKENS[from] : (fromColor ?? "var(--bg-surface)");
  const resolvedTo = to ? SURFACE_TOKENS[to] : (toColor ?? "var(--bg-mint)");

  return (
    <div
      aria-hidden="true"
      className={`pointer-events-none relative -my-px w-full overflow-hidden select-none ${className}`}
      style={{ backgroundColor: resolvedFrom }}
    >
      <svg
        viewBox="0 0 1440 72"
        preserveAspectRatio="none"
        className="block h-10 w-full sm:h-14 md:h-[72px]"
      >
        <path d={WAVE_PATHS[variant]} fill={resolvedTo} />
      </svg>
    </div>
  );
}
