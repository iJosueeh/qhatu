/**
 * Isotipo animado temporal para el preloader de Qhatu.
 * Envuelve el <svg> en un <div> para habilitar aceleración por GPU (transform/opacity).
 * Reemplazar los trazos internos del <svg> cuando esté disponible el logo oficial.
 */
export function PreloaderLogo() {
  return (
    <div className="relative grid h-16 w-16 place-items-center rounded-[2px] border-2 border-[#111827] bg-[#be123c] shadow-[4px_4px_0_#111827]">
      <svg
        viewBox="0 0 64 64"
        className="h-12 w-12"
        fill="none"
        aria-hidden="true"
      >
        <path
          d="M32 14 L50 32 L32 50 L14 32 Z"
          pathLength={1}
          stroke="#ffffff"
          strokeWidth={3.5}
          strokeLinecap="square"
          strokeLinejoin="miter"
          className="preloader-stroke"
        />
        <rect
          x="27"
          y="27"
          width="10"
          height="10"
          fill="#f59e0b"
          className="preloader-core origin-center"
        />
      </svg>
    </div>
  );
}
