"use client";

import { useState } from "react";
import { cn } from "@/lib/utils/cn";

export interface FaqItem {
  q: string;
  a: string;
}

export function FaqAccordion({ items }: { items: readonly FaqItem[] }) {
  const [openIndex, setOpenIndex] = useState<number | null>(0);

  return (
    <div className="mt-6 space-y-3 pt-2">
      {items.map((item, idx) => {
        const isOpen = openIndex === idx;
        const panelId = `faq-panel-${idx}`;
        const buttonId = `faq-trigger-${idx}`;

        return (
          <div
            key={item.q}
            className={cn(
              "rounded-2xl border border-subtle transition-[background-color,box-shadow,border-color] ease-[var(--ease-out)] motion-reduce:transition-none",
              isOpen
                ? "bg-surface-elevated shadow-[var(--shadow-card)] duration-200"
                : "bg-canvas hover:bg-surface-elevated duration-150",
            )}
          >
            <button
              id={buttonId}
              type="button"
              aria-expanded={isOpen}
              aria-controls={panelId}
              onClick={() => setOpenIndex(isOpen ? null : idx)}
              className="flex min-h-12 w-full items-center justify-between gap-4 px-4 py-3.5 text-left text-sm font-bold text-ink md:text-base"
            >
              <span>{item.q}</span>
              <span
                aria-hidden="true"
                className={cn(
                  "grid h-7 w-7 shrink-0 place-items-center rounded-full border border-strong bg-surface-elevated text-xs font-bold text-ink transition-transform ease-[var(--ease-out)] motion-reduce:transition-none",
                  isOpen ? "rotate-45 duration-200" : "rotate-0 duration-150",
                )}
              >
                +
              </span>
            </button>

            <div
              id={panelId}
              role="region"
              aria-labelledby={buttonId}
              inert={!isOpen || undefined}
              className={cn(
                "grid transition-[grid-template-rows,opacity] ease-[var(--ease-out)] motion-reduce:transition-none",
                isOpen
                  ? "grid-rows-[1fr] opacity-100 duration-220"
                  : "grid-rows-[0fr] opacity-0 duration-180",
              )}
            >
              <div className="overflow-hidden">
                <p
                  className={cn(
                    "border-t border-subtle px-4 py-3.5 text-sm leading-6 text-ink-secondary transition-transform ease-[var(--ease-out)] motion-reduce:transition-none",
                    isOpen ? "translate-y-0 duration-220" : "-translate-y-1.5 duration-180",
                  )}
                >
                  {item.a}
                </p>
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
}
