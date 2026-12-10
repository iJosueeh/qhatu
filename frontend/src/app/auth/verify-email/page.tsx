"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField } from "@/components/ui/Field";
import { ApiProblemError, apiFetch } from "@/lib/api/client";

export default function VerifyEmailPage() {
  const [token, setToken] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    setError(null);
    setSubmitting(true);

    try {
      await apiFetch("/auth/verify-email", {
        method: "POST",
        skipAuthRefresh: true,
        body: { token: token.trim() },
      });
      setDone(true);
    } catch (err) {
      setError(
        err instanceof ApiProblemError
          ? (err.problem.detail ?? err.message)
          : "Token inválido o expirado.",
      );
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <main className="mx-auto max-w-md px-4 py-10">
      <Card>
        <CardBody className="space-y-5 p-6">
          <div>
            <span className="eyebrow">Verificación institucional</span>
            <h1 className="display mt-2 text-2xl font-bold text-ink">
              Confirma tu correo @utp.edu.pe
            </h1>
            <p className="mt-1 text-xs text-ink-muted">
              Pega el token de verificación recibido en tu bandeja institucional.
            </p>
          </div>

          {done ? (
            <div className="space-y-4">
              <AlertBanner tone="info" title="Correo verificado">
                Ya puedes iniciar sesión, publicar productos y reservar citas en campus.
              </AlertBanner>
              <Link href="/auth/login" className="btn-primary w-full">
                Ir a iniciar sesión
              </Link>
            </div>
          ) : (
            <form onSubmit={onSubmit} className="space-y-4">
              {error && <AlertBanner tone="error">{error}</AlertBanner>}
              <InputField
                label="Token de verificación"
                required
                minLength={16}
                value={token}
                onChange={(e) => setToken(e.target.value)}
              />
              <Button type="submit" disabled={submitting} size="lg" className="w-full">
                {submitting ? "Verificando..." : "Verificar correo"}
              </Button>
            </form>
          )}
        </CardBody>
      </Card>
    </main>
  );
}
