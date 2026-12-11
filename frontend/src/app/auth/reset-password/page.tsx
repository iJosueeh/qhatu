"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { Button } from "@/components/ui/Button";
import { AlertBanner, Card, CardBody } from "@/components/ui/Card";
import { InputField } from "@/components/ui/Field";
import { ApiProblemError, apiFetch } from "@/lib/api/client";

export default function ResetPasswordPage() {
  const [email, setEmail] = useState("");
  const [token, setToken] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [requested, setRequested] = useState(false);
  const [resetDone, setResetDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function requestReset(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await apiFetch("/auth/forgot-password", {
        method: "POST",
        skipAuthRefresh: true,
        body: { institutionalEmail: email.trim() },
      });
      setRequested(true);
    } catch (err) {
      setError(err instanceof ApiProblemError ? (err.problem.detail ?? err.message) : "Error");
    } finally {
      setBusy(false);
    }
  }

  async function confirmReset(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await apiFetch("/auth/reset-password", {
        method: "POST",
        skipAuthRefresh: true,
        body: { token: token.trim(), newPassword },
      });
      setResetDone(true);
    } catch (err) {
      setError(err instanceof ApiProblemError ? (err.problem.detail ?? err.message) : "Error");
    } finally {
      setBusy(false);
    }
  }

  return (
    <main className="mx-auto max-w-md px-4 py-10">
      <Card>
        <CardBody className="space-y-5 p-6">
          <h1 className="display text-2xl font-bold text-ink">Restablecer contraseña</h1>
          {error && <AlertBanner tone="error">{error}</AlertBanner>}

          {resetDone ? (
            <div className="space-y-4">
              <AlertBanner tone="info">Contraseña actualizada correctamente.</AlertBanner>
              <Link href="/auth/login" className="btn-primary w-full">
                Iniciar sesión
              </Link>
            </div>
          ) : !requested ? (
            <form onSubmit={requestReset} className="space-y-4">
              <InputField
                label="Correo institucional"
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
              />
              <Button type="submit" disabled={busy} size="lg" className="w-full">
                {busy ? "Enviando..." : "Enviar código de recuperación"}
              </Button>
            </form>
          ) : (
            <form onSubmit={confirmReset} className="space-y-4">
              <AlertBanner tone="info">
                Si el correo existe, enviamos un token a tu bandeja.
              </AlertBanner>
              <InputField
                label="Token recibido"
                required
                minLength={16}
                value={token}
                onChange={(e) => setToken(e.target.value)}
              />
              <InputField
                label="Nueva contraseña"
                type="password"
                required
                minLength={8}
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
              />
              <Button type="submit" disabled={busy} size="lg" className="w-full">
                {busy ? "Guardando..." : "Actualizar contraseña"}
              </Button>
            </form>
          )}
        </CardBody>
      </Card>
    </main>
  );
}
