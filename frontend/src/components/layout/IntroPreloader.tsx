"use client";

import { useCallback, useEffect, useRef, useState } from "react";
import { PreloaderLogo } from "@/components/layout/PreloaderLogo";

const STORAGE_KEY = "qhatu_intro_seen";
const PROGRESS_DURATION_MS = 950;
const EXIT_FALLBACK_MS = 520;
const FAILSAFE_MS = 1750;

type PreloaderPhase = "idle" | "playing" | "exiting" | "done";

function clearPendingAttribute() {
  if (typeof document !== "undefined") {
    delete document.documentElement.dataset.qhatuIntro;
  }
}

function markIntroSeen() {
  clearPendingAttribute();
  try {
    window.sessionStorage.setItem(STORAGE_KEY, "1");
  } catch {
    // Ignore storage errors in restricted browsing contexts.
  }
}

function shouldSkipIntro(): boolean {
  if (typeof window === "undefined") return true;
  if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    return true;
  }
  try {
    return window.sessionStorage.getItem(STORAGE_KEY) === "1";
  } catch {
    return false;
  }
}

/**
 * Pantalla de carga inicial (First-Visit Fullscreen Preloader) para Qhatu.
 * Solo se muestra en la primera visita de la sesión y nunca bloquea SSR, bots ni recargas.
 */
export function IntroPreloader() {
  const [phase, setPhase] = useState<PreloaderPhase>("idle");
  const overlayRef = useRef<HTMLDivElement>(null);
  const barRef = useRef<HTMLDivElement>(null);
  const percentRef = useRef<HTMLSpanElement>(null);
  const exitingRef = useRef(false);
  const unmountedRef = useRef(false);

  const finishAndUnmount = useCallback(() => {
    if (unmountedRef.current) return;
    unmountedRef.current = true;
    markIntroSeen();
    setPhase("done");
  }, []);

  const beginExit = useCallback(() => {
    if (exitingRef.current || unmountedRef.current) return;
    exitingRef.current = true;
    if (typeof document !== "undefined") {
      document.documentElement.dataset.qhatuIntro = "exiting";
    }
    setPhase("exiting");

    window.requestAnimationFrame(() => {
      const overlay = overlayRef.current;
      if (!overlay) {
        finishAndUnmount();
        return;
      }

      const animations = overlay.getAnimations();
      if (animations.length === 0) {
        finishAndUnmount();
        return;
      }

      Promise.race([
        Promise.allSettled(animations.map((anim) => anim.finished)),
        new Promise<void>((resolve) => {
          window.setTimeout(resolve, EXIT_FALLBACK_MS);
        }),
      ]).then(finishAndUnmount);
    });
  }, [finishAndUnmount]);

  useEffect(() => {
    if (shouldSkipIntro()) {
      markIntroSeen();
      setPhase("done");
      return;
    }
    setPhase("playing");
  }, []);

  useEffect(() => {
    if (phase !== "playing") return;

    let rafId = 0;
    const startTime = performance.now();

    const tick = (now: number) => {
      const elapsed = now - startTime;
      const linear = Math.min(elapsed / PROGRESS_DURATION_MS, 1);
      const eased = 1 - Math.pow(1 - linear, 3);

      if (barRef.current) {
        barRef.current.style.transform = `scaleX(${eased})`;
      }
      if (percentRef.current) {
        percentRef.current.textContent = `${Math.round(eased * 100)}%`;
      }

      if (linear < 1) {
        rafId = window.requestAnimationFrame(tick);
      } else {
        beginExit();
      }
    };

    rafId = window.requestAnimationFrame(tick);

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        beginExit();
      }
    };
    window.addEventListener("keydown", handleKeyDown);

    const failsafeId = window.setTimeout(finishAndUnmount, FAILSAFE_MS);

    return () => {
      window.cancelAnimationFrame(rafId);
      window.removeEventListener("keydown", handleKeyDown);
      window.clearTimeout(failsafeId);
    };
  }, [phase, beginExit, finishAndUnmount]);

  if (phase === "idle" || phase === "done") {
    return null;
  }

  const isExiting = phase === "exiting";

  return (
    <div
      ref={overlayRef}
      aria-label="Cargando Qhatu"
      className={[
        "preloader-overlay bg-pixel-grid fixed inset-0 z-[9999] flex flex-col items-center justify-center px-6 select-none",
        isExiting ? "preloader-overlay--exiting pointer-events-none" : "pointer-events-auto",
      ].join(" ")}
    >
      <button
        type="button"
        onClick={beginExit}
        aria-label="Saltar introducción"
        className={[
          "preloader-content fixed top-5 right-5 z-10 rounded-[2px] border-2 border-ink bg-surface-elevated px-3 py-1.5 text-xs font-bold tracking-wide text-ink uppercase shadow-[2px_2px_0_var(--text-primary)] transition-transform duration-150 [@media(hover:hover)_and_(pointer:fine)]:hover:bg-surface-muted active:scale-[0.97]",
          isExiting ? "preloader-content--exiting" : "",
        ].join(" ")}
      >
        Saltar
      </button>

      <div
        role="status"
        aria-live="polite"
        className={[
          "preloader-content relative z-10 flex w-full max-w-[260px] flex-col items-center text-center",
          isExiting ? "preloader-content--exiting" : "",
        ].join(" ")}
      >
        <PreloaderLogo />

        <div className="preloader-wordmark mt-5">
          <span className="display text-3xl font-bold tracking-[-0.02em] text-ink">
            Qhatu
          </span>
        </div>

        <p className="preloader-tagline mt-1 text-xs font-semibold tracking-[0.12em] text-ink-muted uppercase">
          Tu campus, sin envío
        </p>

        <div className="mt-6 w-full">
          <div className="h-2.5 w-full overflow-hidden rounded-[2px] border-2 border-ink bg-surface-elevated shadow-[2px_2px_0_var(--text-primary)]">
            <div
              ref={barRef}
              className="h-full w-full origin-left bg-[#be123c]"
              style={{ transform: "scaleX(0)" }}
            />
          </div>
          <div className="mt-2 flex items-center justify-between text-[11px] font-bold tracking-wider text-ink uppercase">
            <span className="text-[var(--accent-emerald)]">Zero-Delivery</span>
            <span ref={percentRef} className="tabular">
              0%
            </span>
          </div>
        </div>
      </div>
    </div>
  );
}
