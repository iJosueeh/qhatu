import type { SellerAvailabilityResponse } from "@/lib/api/types";

export interface CampusSlotOption {
  id: string;
  label: string;
  startsAtIso: string;
  endsAtIso: string;
}

const DAY_FORMATTER = new Intl.DateTimeFormat("es-PE", {
  timeZone: "America/Lima",
  weekday: "short",
  day: "2-digit",
  month: "short",
});

function getLimaNowParts(): { year: number; month: number; day: number } {
  const parts = new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Lima",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
  }).formatToParts(new Date());

  return {
    year: Number(parts.find((p) => p.type === "year")?.value ?? 2026),
    month: Number(parts.find((p) => p.type === "month")?.value ?? 1),
    day: Number(parts.find((p) => p.type === "day")?.value ?? 1),
  };
}

function pad2(n: number): string {
  return String(n).padStart(2, "0");
}

function normalizeHm(time: string): string {
  return time.slice(0, 5);
}

/**
 * Genera bloques concretos de 30 minutos para los próximos 7 días en America/Lima (UTC-5)
 * a partir de las franjas semanales del vendedor.
 */
export function buildLimaSlots(availabilities: SellerAvailabilityResponse[]): CampusSlotOption[] {
  const active = availabilities.filter((a) => a.isActive);
  if (active.length === 0) return [];

  const nowMs = Date.now();
  const base = getLimaNowParts();
  const options: CampusSlotOption[] = [];

  for (let offset = 0; offset < 7; offset += 1) {
    const utcRef = new Date(Date.UTC(base.year, base.month - 1, base.day + offset, 12, 0, 0));
    const y = utcRef.getUTCFullYear();
    const m = utcRef.getUTCMonth() + 1;
    const d = utcRef.getUTCDate();
    const jsDay = utcRef.getUTCDay();
    const isoDayOfWeek = jsDay === 0 ? 7 : jsDay;

    const matching = active.filter((a) => a.dayOfWeek === isoDayOfWeek);
    for (const avail of matching) {
      const startHm = normalizeHm(avail.startTime);
      const endHm = normalizeHm(avail.endTime);
      const dateStr = `${y}-${pad2(m)}-${pad2(d)}`;
      const startsAtIso = `${dateStr}T${startHm}:00-05:00`;
      const endsAtIso = `${dateStr}T${endHm}:00-05:00`;

      if (Date.parse(startsAtIso) <= nowMs + 5 * 60_000) {
        continue;
      }

      const dayLabel = offset === 0 ? "Hoy" : offset === 1 ? "Mañana" : DAY_FORMATTER.format(utcRef);
      options.push({
        id: `${avail.id}-${dateStr}`,
        label: `${dayLabel} · ${startHm} – ${endHm}`,
        startsAtIso,
        endsAtIso,
      });
    }
  }

  return options;
}

export function formatLimaDateTime(iso: string): string {
  return new Intl.DateTimeFormat("es-PE", {
    timeZone: "America/Lima",
    weekday: "short",
    day: "2-digit",
    month: "short",
    hour: "2-digit",
    minute: "2-digit",
    hour12: false,
  }).format(new Date(iso));
}
