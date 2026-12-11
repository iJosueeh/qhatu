"use client";

import { useCallback, useEffect, useState, type FormEvent } from "react";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField } from "@/components/ui/Field";
import { Select, SelectField } from "@/components/ui/Select";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type {
  CampusResponse,
  CurrentUserResponse,
  SellerAvailabilityResponse,
} from "@/lib/api/types";

const DAYS = [
  { value: "1", label: "Lunes" },
  { value: "2", label: "Martes" },
  { value: "3", label: "Miércoles" },
  { value: "4", label: "Jueves" },
  { value: "5", label: "Viernes" },
  { value: "6", label: "Sábado" },
  { value: "7", label: "Domingo" },
];

export default function SellerAvailabilitiesPage() {
  const router = useRouter();
  const [campuses, setCampuses] = useState<CampusResponse[]>([]);
  const [slots, setSlots] = useState<SellerAvailabilityResponse[]>([]);
  const [campusId, setCampusId] = useState("");
  const [dayOfWeek, setDayOfWeek] = useState("1");
  const [startTime, setStartTime] = useState("13:00");
  const [endTime, setEndTime] = useState("14:00");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadData = useCallback(async () => {
    try {
      const me = await apiFetch<CurrentUserResponse>("/auth/me");
      const [univs, avails] = await Promise.all([
        apiFetch<{ id: string }[]>("/universities"),
        apiFetch<SellerAvailabilityResponse[]>(`/sellers/${me.userId}/availabilities`),
      ]);
      setSlots(avails);
      if (univs[0]) {
        const camps = await apiFetch<CampusResponse[]>(`/universities/${univs[0].id}/campuses`);
        setCampuses(camps);
        setCampusId((prev) => prev || me.defaultCampusId || camps[0]?.id || "");
      }
    } catch (err) {
      if (err instanceof ApiProblemError && err.status === 401) {
        router.push("/auth/login?next=/seller/availabilities");
      }
    }
  }, [router]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    setSubmitting(true);
    setError(null);

    try {
      await apiFetch<SellerAvailabilityResponse>("/seller-availabilities", {
        method: "PUT",
        body: {
          campusId,
          dayOfWeek: Number(dayOfWeek),
          startTime: `${startTime}:00`,
          endTime: `${endTime}:00`,
          isActive: true,
        },
      });
      await loadData();
    } catch (err) {
      // 409 Conflict (23P01 solapamiento) conserva el formulario intacto
      setError(
        err instanceof ApiProblemError
          ? (err.problem.detail ?? err.message)
          : "No se pudo guardar el bloque horario.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className="mx-auto max-w-3xl space-y-6 px-4 py-8 md:px-6">
      <div>
        <span className="eyebrow">Disponibilidad en campus</span>
        <h1 className="display mt-2 text-2xl font-bold text-ink">
          Horarios de entrega (America/Lima)
        </h1>
      </div>

      {error && <AlertBanner tone="error">{error}</AlertBanner>}

      <Card>
        <CardBody className="p-6">
          <form onSubmit={onSubmit} className="grid gap-4 sm:grid-cols-2">
            <SelectField label="Sede">
              <Select
                ariaLabel="Sede"
                value={campusId}
                onValueChange={setCampusId}
                placeholder="Selecciona sede"
                options={campuses.map((c) => ({ value: c.id, label: c.name }))}
              />
            </SelectField>
            <SelectField label="Día de la semana">
              <Select
                ariaLabel="Día"
                value={dayOfWeek}
                onValueChange={setDayOfWeek}
                placeholder="Día"
                options={DAYS}
              />
            </SelectField>
            <InputField
              label="Hora inicio"
              type="time"
              required
              value={startTime}
              onChange={(e) => setStartTime(e.target.value)}
            />
            <InputField
              label="Hora fin"
              type="time"
              required
              value={endTime}
              onChange={(e) => setEndTime(e.target.value)}
            />
            <div className="sm:col-span-2">
              <Button type="submit" disabled={submitting} className="w-full">
                {submitting ? "Guardando..." : "Agregar franja horaria"}
              </Button>
            </div>
          </form>
        </CardBody>
      </Card>

      <div className="space-y-2">
        {slots.map((slot) => (
          <Card key={slot.id}>
            <CardBody className="flex items-center justify-between py-3">
              <div>
                <p className="text-sm font-bold text-slate-900">
                  {DAYS.find((d) => Number(d.value) === slot.dayOfWeek)?.label ?? slot.dayOfWeek} ·{" "}
                  {slot.startTime.slice(0, 5)} – {slot.endTime.slice(0, 5)}
                </p>
                <p className="text-xs text-slate-500">{slot.campusName}</p>
              </div>
              <span className="text-xs font-semibold text-emerald-700">
                {slot.isActive ? "Activo" : "Inactivo"}
              </span>
            </CardBody>
          </Card>
        ))}
      </div>
    </main>
  );
}
