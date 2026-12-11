"use client";

import { QRCodeSVG } from "qrcode.react";

export function OrderQrCard({ value }: { value: string }) {
  return (
    <div className="mx-auto w-full max-w-[240px] rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
      <QRCodeSVG value={value} size={208} level="M" className="h-auto w-full" />
    </div>
  );
}
