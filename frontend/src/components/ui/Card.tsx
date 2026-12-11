import type { HTMLAttributes, ReactNode } from "react";
import { cn } from "@/lib/utils/cn";

export function Card({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return (
    <div
      className={cn(
        "rounded-2xl border border-subtle bg-surface-elevated shadow-[var(--shadow-card)]",
        className,
      )}
      {...props}
    />
  );
}

export function CardHeader({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn("border-b border-subtle p-5", className)} {...props} />;
}

export function CardBody({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn("p-5", className)} {...props} />;
}

export function CardFooter({ className, ...props }: HTMLAttributes<HTMLDivElement>) {
  return <div className={cn("border-t border-subtle bg-surface-muted/60 p-4", className)} {...props} />;
}

export function AlertBanner({
  tone = "error",
  title,
  children,
}: {
  tone?: "error" | "warning" | "info";
  title?: string;
  children: ReactNode;
}) {
  const toneClass =
    tone === "error"
      ? "border-[var(--badge-crimson-border)] bg-[var(--badge-crimson-bg)] text-[var(--badge-crimson-text)]"
      : tone === "warning"
        ? "border-[var(--badge-amber-border)] bg-[var(--badge-amber-bg)] text-[var(--badge-amber-text)]"
        : "border-[var(--badge-emerald-border)] bg-[var(--badge-emerald-bg)] text-[var(--badge-emerald-text)]";

  return (
    <div role="alert" className={cn("rounded-2xl border p-4 text-xs leading-5", toneClass)}>
      {title && <p className="font-bold">{title}</p>}
      <div className={title ? "mt-1" : undefined}>{children}</div>
    </div>
  );
}
