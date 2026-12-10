"use client";

import { emitSyncEvent } from "@/lib/sync/broadcast-bus";
import { clearSessionSyncState } from "@/lib/sync/qhatu-store";
import type { AuthSessionResponse, ProblemDetails } from "./types";

const API_PREFIX = process.env.NEXT_PUBLIC_API_URL ?? "/api";

/** Error tipado RFC 9457 ProblemDetails con soporte para Retry-After. */
export class ApiProblemError extends Error {
  readonly status: number;
  readonly problem: ProblemDetails;
  readonly retryAfterSeconds?: number;

  constructor(status: number, problem: ProblemDetails, retryAfterSeconds?: number) {
    super(problem.detail ?? problem.title ?? `Error HTTP ${status}`);
    this.name = "ApiProblemError";
    this.status = status;
    this.problem = problem;
    this.retryAfterSeconds = retryAfterSeconds;
  }

  get isConflict(): boolean {
    return this.status === 409;
  }

  get isRateLimited(): boolean {
    return this.status === 429;
  }
}

let accessTokenMemory: string | null = null;
let refreshInFlight: Promise<boolean> | null = null;

export function setAccessToken(token: string | null): void {
  accessTokenMemory = token;
}

async function parseProblem(response: Response): Promise<ProblemDetails> {
  try {
    const data = (await response.json()) as ProblemDetails;
    return data;
  } catch {
    return {
      title: response.statusText || "Error inesperado",
      status: response.status,
      detail: "No se pudo interpretar la respuesta del servidor.",
    };
  }
}

function parseRetryAfter(response: Response): number | undefined {
  const header = response.headers.get("retry-after");
  if (!header) return undefined;
  const seconds = Number(header);
  return Number.isFinite(seconds) && seconds > 0 ? seconds : undefined;
}

/** Single-flight refresh para evitar múltiples POST /api/auth/refresh simultáneos. */
async function refreshSessionSingleFlight(): Promise<boolean> {
  if (!refreshInFlight) {
    refreshInFlight = (async () => {
      try {
        const res = await fetch(`${API_PREFIX}/auth/refresh`, {
          method: "POST",
          headers: { "X-Requested-With": "QhatuWeb" },
          credentials: "same-origin",
          cache: "no-store",
        });
        if (!res.ok) {
          accessTokenMemory = null;
          clearSessionSyncState();
          emitSyncEvent({ type: "AUTH_CHANGED" });
          return false;
        }
        const session = (await res.json()) as AuthSessionResponse;
        accessTokenMemory = session.accessToken;
        return true;
      } catch {
        return false;
      } finally {
        refreshInFlight = null;
      }
    })();
  }
  return refreshInFlight;
}

export interface ApiFetchOptions extends Omit<RequestInit, "body"> {
  body?: unknown;
  skipAuthRefresh?: boolean;
}

/** Cliente fetch único para Client Components sobre el BFF /api/[...path]. */
export async function apiFetch<T>(path: string, options: ApiFetchOptions = {}): Promise<T> {
  const { body, headers: customHeaders, skipAuthRefresh = false, ...rest } = options;
  const method = (rest.method ?? "GET").toUpperCase();
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  const url = `${API_PREFIX}${normalizedPath}`;

  const execute = async (): Promise<Response> => {
    const headers = new Headers(customHeaders);
    if (method !== "GET" && method !== "HEAD") {
      headers.set("X-Requested-With", "QhatuWeb");
    }
    if (body !== undefined && !headers.has("Content-Type")) {
      headers.set("Content-Type", "application/json");
    }
    if (accessTokenMemory && !headers.has("Authorization")) {
      headers.set("Authorization", `Bearer ${accessTokenMemory}`);
    }

    return fetch(url, {
      ...rest,
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
      credentials: "same-origin",
      cache: "no-store",
    });
  };

  let response = await execute();

  if (response.status === 401 && !skipAuthRefresh && normalizedPath !== "/auth/refresh") {
    const refreshed = await refreshSessionSingleFlight();
    if (refreshed) {
      response = await execute();
    }
  }

  if (!response.ok) {
    const problem = await parseProblem(response);
    throw new ApiProblemError(response.status, problem, parseRetryAfter(response));
  }

  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}
