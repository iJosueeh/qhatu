import { cookies } from "next/headers";

const API_BASE_URL = process.env.API_BASE_URL ?? "http://localhost:8080";

export interface ServerFetchOptions {
  cache?: RequestCache;
  next?: NextFetchRequestConfig;
  requireAuth?: boolean;
}

/**
 * Fetch directo desde Server Components hacia Qhatu.Api.
 * Reenvía cookies HttpOnly en rutas privadas y aplica políticas anti-caché explícitas.
 */
export async function serverApiFetch<T>(
  path: string,
  options: ServerFetchOptions = {},
): Promise<T | null> {
  const normalizedPath = path.startsWith("/") ? path : `/${path}`;
  const url = `${API_BASE_URL}/api${normalizedPath}`;
  const headers = new Headers({ Accept: "application/json" });

  if (options.requireAuth) {
    const cookieStore = await cookies();
    const cookieHeader = cookieStore
      .getAll()
      .map((c) => `${c.name}=${c.value}`)
      .join("; ");
    if (!cookieHeader) return null;
    headers.set("cookie", cookieHeader);
  }

  try {
    const res = await fetch(url, {
      headers,
      cache: options.cache ?? "no-store",
      next: options.next,
    });

    if (!res.ok) return null;
    if (res.status === 204) return null;
    return (await res.json()) as T;
  } catch {
    return null;
  }
}
