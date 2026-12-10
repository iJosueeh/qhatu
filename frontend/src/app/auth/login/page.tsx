"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField } from "@/components/ui/Field";
import { ApiProblemError, apiFetch, setAccessToken } from "@/lib/api/client";
import type { AuthSessionResponse } from "@/lib/api/types";
import { emitSyncEvent } from "@/lib/sync/broadcast-bus";

export default function LoginPage() {
  const router = useRouter();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    setError(null);

    if (!email.trim().toLowerCase().endsWith("@utp.edu.pe")) {
      setError("Usa tu correo institucional @utp.edu.pe.");
      return;
    }

    setSubmitting(true);
    try {
      const session = await apiFetch<AuthSessionResponse>("/auth/login", {
        method: "POST",
        body: { institutionalEmail: email.trim(), password },
        skipAuthRefresh: true,
      });
      setAccessToken(session.accessToken);
      emitSyncEvent({ type: "AUTH_CHANGED" });
      router.push("/");
      router.refresh();
    } catch (err) {
      if (err instanceof ApiProblemError) {
        if (err.isRateLimited && err.retryAfterSeconds) {
          setError(`Demasiados intentos. Espera ${err.retryAfterSeconds}s antes de reintentar.`);
        } else {
          setError(err.problem.detail ?? err.message);
        }
      } else {
        setError("No se pudo iniciar sesión.");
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
            <span className="eyebrow">Acceso institucional</span>
            <h1 className="display mt-2 text-2xl font-bold text-ink">Ingresa a Qhatu</h1>
            <p className="mt-1 text-xs text-ink-muted">
              Exclusivo para estudiantes UTP con correo verificado.
            </p>
          </div>

          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          <form onSubmit={onSubmit} className="space-y-4">
            <InputField
              label="Correo institucional"
              type="email"
              required
              autoComplete="email"
              placeholder="u213045@utp.edu.pe"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
            <InputField
              label="Contraseña"
              type="password"
              required
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
            <Button type="submit" disabled={submitting} size="lg" className="w-full">
              {submitting ? "Ingresando..." : "Ingresar"}
            </Button>
          </form>

          <div className="flex items-center justify-between border-t border-subtle pt-4 text-xs">
            <Link href="/auth/register" className="font-semibold text-[var(--accent-emerald)] hover:underline">
              Crear cuenta UTP
            </Link>
            <Link href="/auth/reset-password" className="text-ink-muted hover:text-ink">
              Olvidé mi contraseña
            </Link>
          </div>
        </CardBody>
      </Card>
    </main>
  );
}
