import Link from "next/link";
import { cn } from "@/lib/utils/cn";

export function Logo({ inverted = false }: { inverted?: boolean }) {
  return (
    <Link href="/" className="flex shrink-0 items-center gap-2.5" aria-label="Qhatu inicio">
      <span
        className={cn(
          "relative grid h-9 w-9 place-items-center rounded-xl transition-shadow duration-200",
          inverted
            ? "bg-white text-[#9f1239] shadow-sm"
            : "bg-[#be123c] text-white ring-1 ring-[#9f1239]/20 shadow-sm",
        )}
      >
        <span
          className={cn(
            "absolute h-4 w-4 rotate-45 rounded-[3px] border-2",
            inverted ? "border-[#be123c]" : "border-white",
          )}
        />
        <span
          className={cn(
            "h-1.5 w-1.5 rounded-full",
            inverted ? "bg-[#9f1239]" : "bg-[#fbbf24]",
          )}
        />
      </span>
      <span
        className={cn(
          "display text-[22px] font-bold tracking-[-0.015em]",
          inverted ? "text-white" : "text-ink",
        )}
      >
        Qhatu
      </span>
    </Link>
  );
}
