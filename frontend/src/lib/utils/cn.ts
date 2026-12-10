import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";

/** Combina clases Tailwind evitando colisiones de utilidades. */
export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

const PEN_FORMATTER = new Intl.NumberFormat("es-PE", {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/** Formatea montos en Soles (ej. "S/ 45.00"). */
export function formatPen(amount: number): string {
  return `S/ ${PEN_FORMATTER.format(amount)}`;
}
