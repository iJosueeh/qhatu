"use client";

import type { ReactNode } from "react";
import * as RadixSelect from "@radix-ui/react-select";
import { cn } from "@/lib/utils/cn";
import { Icon } from "./Icon";

export function Select({
  value,
  onValueChange,
  placeholder,
  options,
  ariaLabel,
  className,
}: {
  value: string;
  onValueChange: (value: string) => void;
  placeholder: string;
  options: { value: string; label: string; hint?: string }[];
  ariaLabel: string;
  className?: string;
}) {
  return (
    <RadixSelect.Root value={value} onValueChange={onValueChange}>
      <RadixSelect.Trigger
        aria-label={ariaLabel}
        className={cn(
          "flex min-h-11 w-full items-center justify-between gap-2 rounded-xl border border-subtle bg-surface-elevated px-3.5 text-left text-sm font-medium text-ink outline-none transition-[border-color,box-shadow] duration-150 focus:border-emerald-500 focus:ring-4 focus:ring-emerald-500/15",
          className,
        )}
      >
        <RadixSelect.Value placeholder={placeholder} />
        <RadixSelect.Icon>
          <Icon name="chevron" className="h-4 w-4 text-ink-muted" />
        </RadixSelect.Icon>
      </RadixSelect.Trigger>
      <RadixSelect.Portal>
        <RadixSelect.Content
          position="popper"
          sideOffset={6}
          className="z-50 max-h-72 min-w-[var(--radix-select-trigger-width)] overflow-hidden rounded-2xl border border-subtle bg-surface-elevated p-1.5 shadow-xl"
        >
          <RadixSelect.Viewport>
            {options.map((opt) => (
              <RadixSelect.Item
                key={opt.value}
                value={opt.value}
                className="flex min-h-10 cursor-pointer items-center justify-between gap-2 rounded-xl px-3 py-2 text-sm text-ink-secondary outline-none data-[highlighted]:bg-[var(--badge-emerald-bg)] data-[highlighted]:text-[var(--badge-emerald-text)]"
              >
                <RadixSelect.ItemText>{opt.label}</RadixSelect.ItemText>
                {opt.hint && <span className="text-[11px] text-ink-muted">{opt.hint}</span>}
              </RadixSelect.Item>
            ))}
          </RadixSelect.Viewport>
        </RadixSelect.Content>
      </RadixSelect.Portal>
    </RadixSelect.Root>
  );
}

export function SelectField({
  label,
  children,
}: {
  label: string;
  children: ReactNode;
}) {
  return (
    <div className="space-y-1.5">
      <span className="block text-xs font-semibold text-ink-secondary">{label}</span>
      {children}
    </div>
  );
}
