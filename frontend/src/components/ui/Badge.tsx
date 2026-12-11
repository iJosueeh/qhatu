import type { HTMLAttributes } from "react";
import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "@/lib/utils/cn";

const badgeVariants = cva(
  "inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-semibold",
  {
    variants: {
      variant: {
        neutral: "bg-surface-muted text-ink-secondary",
        emerald:
          "border border-[var(--badge-emerald-border)] bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]",
        amber:
          "border border-[var(--badge-amber-border)] bg-[var(--badge-amber-bg)] text-[var(--badge-amber-text)]",
        blue:
          "border border-[var(--badge-cobalt-border)] bg-[var(--badge-cobalt-bg)] text-[var(--badge-cobalt-text)]",
        danger:
          "border border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[var(--badge-crimson-text)]",
        dark: "bg-slate-900/85 text-white backdrop-blur",
      },
    },
    defaultVariants: {
      variant: "neutral",
    },
  },
);

export interface BadgeProps
  extends HTMLAttributes<HTMLSpanElement>,
    VariantProps<typeof badgeVariants> {}

export function Badge({ className, variant, ...props }: BadgeProps) {
  return <span className={cn(badgeVariants({ variant }), className)} {...props} />;
}
