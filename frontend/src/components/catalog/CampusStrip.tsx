import Link from "next/link";
import { Icon } from "@/components/ui/Icon";
import type { CampusResponse } from "@/lib/api/types";

const FALLBACK_CAMPUSES = ["Lima Centro", "Lima Norte", "Arequipa"];

export function CampusStrip({ campuses }: { campuses: CampusResponse[] }) {
  return (
    <aside
      aria-label="Sedes activas y condiciones"
      className="bg-[#111827] text-white"
    >
      <div className="mx-auto flex max-w-7xl flex-col gap-3 px-4 py-3.5 md:flex-row md:items-center md:justify-between md:px-6">
        <div className="flex flex-wrap items-center gap-2 text-xs">
          <span className="inline-flex items-center gap-1.5 font-bold text-[#fb7185]">
            <Icon name="pin" className="h-4 w-4" />
            Sedes activas:
          </span>
          {campuses.length > 0
            ? campuses.map((campus) => (
                <Link
                  key={campus.id}
                  href={`/explorar?campusId=${campus.id}`}
                  className="rounded-[2px] border border-slate-700 bg-slate-800 px-2.5 py-1 text-[11px] font-semibold text-slate-100 transition-[border-color,background-color] duration-150 ease-[cubic-bezier(0.23,1,0.32,1)] hover:border-[#fb7185] hover:bg-slate-700"
                >
                  {campus.name}
                </Link>
              ))
            : FALLBACK_CAMPUSES.map((name) => (
                <span
                  key={name}
                  className="rounded-[2px] border border-slate-700 bg-slate-800 px-2.5 py-1 text-[11px] font-semibold text-slate-100"
                >
                  {name}
                </span>
              ))}
        </div>

        <div className="flex flex-wrap items-center gap-x-4 gap-y-1.5 text-[11px] font-semibold text-slate-200 md:border-l md:border-slate-700 md:pl-5">
          <span className="flex items-center gap-1.5">
            <span className="h-2 w-2 bg-[#10b981]" />
            Yape · Plin · Efectivo contra revisión
          </span>
        </div>
      </div>
    </aside>
  );
}
