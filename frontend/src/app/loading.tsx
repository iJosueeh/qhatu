import { ProductCardSkeleton, Skeleton } from "@/components/ui/Skeleton";

export default function LandingLoading() {
  return (
    <main className="mx-auto max-w-7xl px-4 py-10 md:px-6">
      <div className="grid gap-8 lg:grid-cols-12">
        <div className="space-y-5 lg:col-span-7">
          <Skeleton className="h-8 w-72 rounded-full" />
          <Skeleton className="h-14 w-full max-w-xl" />
          <Skeleton className="h-14 w-4/5" />
          <Skeleton className="h-20 w-full max-w-lg" />
        </div>
        <Skeleton className="h-[380px] rounded-3xl lg:col-span-5" />
      </div>

      <div className="mt-14 grid grid-cols-2 gap-3 md:grid-cols-3 md:gap-5 lg:grid-cols-4">
        {Array.from({ length: 8 }).map((_, idx) => (
          <ProductCardSkeleton key={idx} />
        ))}
      </div>
    </main>
  );
}
