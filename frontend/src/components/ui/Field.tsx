import { useId, type InputHTMLAttributes, type TextareaHTMLAttributes, type Ref } from "react";
import { cn } from "@/lib/utils/cn";

export interface InputFieldProps extends InputHTMLAttributes<HTMLInputElement> {
  label: string;
  error?: string;
  hint?: string;
  ref?: Ref<HTMLInputElement>;
}

export function InputField({
  label,
  error,
  hint,
  className,
  id,
  ref,
  ...props
}: InputFieldProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;

  return (
    <div className="space-y-1.5">
      <label htmlFor={fieldId} className="block text-xs font-semibold text-ink-secondary">
        {label}
      </label>
      <input
        ref={ref}
        id={fieldId}
        aria-invalid={error ? true : undefined}
        className={cn(
          "min-h-11 w-full rounded-xl border border-subtle bg-surface-elevated px-3.5 text-sm text-ink outline-none transition-[border-color,box-shadow] duration-150 placeholder:text-ink-muted focus:border-emerald-500 focus:ring-4 focus:ring-emerald-500/15",
          error && "border-rose-400 focus:border-rose-500 focus:ring-rose-500/15",
          className,
        )}
        {...props}
      />
      {hint && !error && <p className="text-[11px] text-ink-muted">{hint}</p>}
      {error && <p className="text-xs font-medium text-[var(--accent-crimson)]">{error}</p>}
    </div>
  );
}

export interface TextareaFieldProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  label: string;
  error?: string;
  ref?: Ref<HTMLTextAreaElement>;
}

export function TextareaField({
  label,
  error,
  className,
  id,
  ref,
  ...props
}: TextareaFieldProps) {
  const generatedId = useId();
  const fieldId = id ?? generatedId;

  return (
    <div className="space-y-1.5">
      <label htmlFor={fieldId} className="block text-xs font-semibold text-ink-secondary">
        {label}
      </label>
      <textarea
        ref={ref}
        id={fieldId}
        aria-invalid={error ? true : undefined}
        className={cn(
          "w-full rounded-xl border border-subtle bg-surface-elevated p-3.5 text-sm text-ink outline-none transition-[border-color,box-shadow] duration-150 placeholder:text-ink-muted focus:border-emerald-500 focus:ring-4 focus:ring-emerald-500/15",
          error && "border-rose-400 focus:border-rose-500 focus:ring-rose-500/15",
          className,
        )}
        {...props}
      />
      {error && <p className="text-xs font-medium text-[var(--accent-crimson)]">{error}</p>}
    </div>
  );
}
