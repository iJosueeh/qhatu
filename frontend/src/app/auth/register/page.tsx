"use client";

import { useEffect, useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField } from "@/components/ui/Field";
import { Select, SelectField } from "@/components/ui/Select";
import { ApiProblemError, apiFetch } from "@/lib/api/client";
import type { CampusResponse } from "@/lib/api/types";

export default function RegisterPage() {
  const router = useRouter();
  const [campuses, setCampuses] = useState<CampusResponse[]>([]);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [studentCode, setStudentCode] = useState("");
  const [fullName, setFullName] = useState("");
  const [career, setCareer] = useState("");
  const [campusId, setCampusId] = useState("");
  const [acceptPrivacy, setAcceptPrivacy] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    apiFetch<{ id: string }[]>("/universities")
      .then((univs) => {
        if (!univs[0]) return [];
        return apiFetch<CampusResponse[]>(`/universities/${univs[0].id}/campuses`);
      })
      .then((list) => {
        setCampuses(list);
        if (list[0]) setCampusId(list[0].id);
      })
      .catch(() => undefined);
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    setError(null);

    if (!email.trim().toLowerCase().endsWith("@utp.edu.pe")) {
      setError("Solo se permiten correos institucionales @utp.edu.pe.");
      return;
    }
    if (!acceptPrivacy) {
      setError("Debes aceptar la política de privacidad para registrarte.");
      return;
    }

    setSubmitting(true);
    try {
      await apiFetch("/auth/register", {
        method: "POST",
        skipAuthRefresh: true,
        body: {
          institutionalEmail: email.trim(),
          password,
          studentCode: studentCode.trim(),
          fullName: fullName.trim(),
          career: career.trim(),
          defaultCampusId: campusId,
          acceptPrivacyPolicy: acceptPrivacy,
          termsVersion: "2026-01",
        },
      });
      router.push("/auth/verify-email");
    } catch (err) {
      if (err instanceof ApiProblemError) {
        setError(err.problem.detail ?? err.message);
      } else {
        setError("No se pudo completar el registro.");
      }
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className="mx-auto max-w-md px-4 py-10">
      <Card>
        <CardBody className="space-y-5 p-6">
          <div>
            <span className="eyebrow">Registro UTP</span>
            <h1 className="display mt-2 text-2xl font-bold text-ink">Crea tu cuenta</h1>
            <p className="mt-1 text-xs text-ink-muted">
              Enviaremos un token de verificación a tu correo institucional.
            </p>
          </div>

          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <form onSubmit={onSubmit} className="space-y-4">
            <InputField
              label="Correo institucional (@utp.edu.pe)"
              type="email"
              required
              placeholder="u213045@utp.edu.pe"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
            <InputField
              label="Contraseña (mínimo 8 caracteres)"
              type="password"
              required
              minLength={8}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
            <div className="grid grid-cols-2 gap-3">
              <InputField
                label="Código UTP"
                required
                placeholder="U21304567"
                value={studentCode}
                onChange={(e) => setStudentCode(e.target.value)}
              />
              <InputField
                label="Carrera"
                required
                placeholder="Ing. Sistemas"
                value={career}
                onChange={(e) => setCareer(e.target.value)}
              />
            </div>
            <InputField
              label="Nombre completo"
              required
              value={fullName}
              onChange={(e) => setFullName(e.target.value)}
            />
            <SelectField label="Sede habitual">
              <Select
                ariaLabel="Sede habitual"
                value={campusId}
                onValueChange={setCampusId}
                placeholder="Selecciona tu sede"
                options={campuses.map((c) => ({ value: c.id, label: c.name }))}
              />
            </SelectField>

            <label className="flex items-start gap-2.5 text-xs leading-5 text-ink-secondary">
              <input
                type="checkbox"
                checked={acceptPrivacy}
                onChange={(e) => setAcceptPrivacy(e.target.checked)}
                className="mt-1 h-4 w-4 rounded border-strong text-emerald-600 accent-emerald-600"
              />
              <span>
                Acepto los{" "}
                <Link href="/terminos" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                  Términos y Condiciones
                </Link>{" "}
                y la{" "}
                <Link href="/privacidad" className="font-semibold text-[var(--accent-emerald)] hover:underline">
                  Política de Privacidad
                </Link>{" "}
                (Ley N.° 29733).
              </span>
            </label>

            <Button type="submit" disabled={submitting} size="lg" className="w-full">
              {submitting ? "Registrando..." : "Crear cuenta"}
            </Button>
          </form>

          <p className="border-t border-subtle pt-4 text-center text-xs text-ink-muted">
            ¿Ya tienes cuenta?{" "}
            <Link href="/auth/login" className="font-semibold text-[var(--accent-emerald)] hover:underline">
              Ingresar
            </Link>
          </p>
        </CardBody>
      </Card>
    </main>
  );
}
