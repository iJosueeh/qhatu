import { type NextRequest, NextResponse } from "next/server";

const API_BASE_URL = process.env.API_BASE_URL ?? "http://localhost:8080";
const MUTATING_METHODS = new Set(["POST", "PUT", "PATCH", "DELETE"]);
const BLOCKED_BINARY_PREFIXES = ["multipart/form-data", "image/", "application/octet-stream"];

function isAllowedOrigin(request: NextRequest): boolean {
  const origin = request.headers.get("origin");
  if (!origin) return true;
  const host = request.headers.get("host");
  if (!host) return false;
  try {
    return new URL(origin).host === host;
  } catch {
    return false;
  }
}

function isBinaryUpload(contentType: string | null): boolean {
  if (!contentType) return false;
  const normalized = contentType.toLowerCase();
  return BLOCKED_BINARY_PREFIXES.some((prefix) => normalized.startsWith(prefix));
}

async function proxyRequest(
  request: NextRequest,
  context: { params: Promise<{ path: string[] }> },
): Promise<NextResponse> {
  const method = request.method.toUpperCase();

  if (MUTATING_METHODS.has(method)) {
    if (request.headers.get("x-requested-with") !== "QhatuWeb") {
      return NextResponse.json(
        {
          type: "https://qhatu.pe/errors/csrf-header-missing",
          title: "Cabecera de seguridad requerida",
          status: 403,
          detail: "Las operaciones mutadoras requieren X-Requested-With: QhatuWeb.",
        },
        { status: 403 },
      );
    }
    if (!isAllowedOrigin(request)) {
      return NextResponse.json(
        {
          type: "https://qhatu.pe/errors/origin-mismatch",
          title: "Origen no permitido",
          status: 403,
          detail: "La solicitud no coincide con el origen de la aplicación.",
        },
        { status: 403 },
      );
    }
  }

  const contentType = request.headers.get("content-type");
  if (isBinaryUpload(contentType)) {
    return NextResponse.json(
      {
        type: "https://qhatu.pe/errors/binary-proxy-forbidden",
        title: "Subida binaria prohibida en BFF",
        status: 415,
        detail: "Las imágenes deben subirse directamente a Cloudflare R2 mediante Presigned URL.",
      },
      { status: 415 },
    );
  }

  const { path } = await context.params;
  const targetUrl = new URL(`/api/${path.join("/")}`, API_BASE_URL);
  targetUrl.search = request.nextUrl.search;

  const forwardHeaders = new Headers();
  const cookie = request.headers.get("cookie");
  if (cookie) forwardHeaders.set("cookie", cookie);
  const authorization = request.headers.get("authorization");
  if (authorization) forwardHeaders.set("authorization", authorization);
  if (contentType) forwardHeaders.set("content-type", contentType);
  const accept = request.headers.get("accept");
  if (accept) forwardHeaders.set("accept", accept);
  const correlationId = request.headers.get("x-correlation-id");
  if (correlationId) forwardHeaders.set("x-correlation-id", correlationId);

  const hasBody = method !== "GET" && method !== "HEAD";
  const body = hasBody ? await request.arrayBuffer() : undefined;

  let upstream: Response;
  try {
    upstream = await fetch(targetUrl, {
      method,
      headers: forwardHeaders,
      body: body && body.byteLength > 0 ? body : undefined,
      cache: "no-store",
      redirect: "manual",
    });
  } catch {
    return NextResponse.json(
      {
        type: "https://qhatu.pe/errors/upstream-unavailable",
        title: "Servicio temporalmente no disponible",
        status: 503,
        detail: "No se pudo conectar con Qhatu.Api. Intenta nuevamente en unos segundos.",
      },
      { status: 503 },
    );
  }

  const responseHeaders = new Headers();
  const upstreamType = upstream.headers.get("content-type");
  if (upstreamType) responseHeaders.set("content-type", upstreamType);
  const retryAfter = upstream.headers.get("retry-after");
  if (retryAfter) responseHeaders.set("retry-after", retryAfter);
  const correlationOut = upstream.headers.get("x-correlation-id");
  if (correlationOut) responseHeaders.set("x-correlation-id", correlationOut);

  for (const setCookie of upstream.headers.getSetCookie()) {
    responseHeaders.append("set-cookie", setCookie);
  }

  const responseBody = upstream.status === 204 ? null : await upstream.arrayBuffer();
  return new NextResponse(responseBody, {
    status: upstream.status,
    headers: responseHeaders,
  });
}

export const GET = proxyRequest;
export const POST = proxyRequest;
export const PUT = proxyRequest;
export const PATCH = proxyRequest;
export const DELETE = proxyRequest;
