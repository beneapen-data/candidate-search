import type { PagedResult } from "../types";

const BASE = import.meta.env.VITE_API_BASE_URL ?? "";
const TOKEN_KEY = "candidate-search.token";

function isExpired(token: string): boolean {
  try {
    const payload = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    const { exp } = JSON.parse(atob(payload)) as { exp?: number };
    return typeof exp === "number" && exp * 1000 <= Date.now();
  } catch {
    return true;
  }
}

export const tokenStore = {
  get(): string | null {
    const t = localStorage.getItem(TOKEN_KEY);
    if (!t) return null;
    if (isExpired(t)) {
      localStorage.removeItem(TOKEN_KEY);
      return null;
    }
    return t;
  },
  set: (t: string) => localStorage.setItem(TOKEN_KEY, t),
  clear: () => localStorage.removeItem(TOKEN_KEY),
};

export class ApiError extends Error {
  status: number;
  constructor(message: string, status: number) {
    super(message);
    this.status = status;
  }
}

let unauthorizedHandler: (() => void) | null = null;
export const setUnauthorizedHandler = (fn: (() => void) | null) => {
  unauthorizedHandler = fn;
};

async function toApiError(res: Response): Promise<ApiError> {
  let message = `Request failed (${res.status}).`;
  try {
    const body = await res.json();
    if (body?.errors && typeof body.errors === "object") {
      const first = Object.values(body.errors as Record<string, string[]>).flat()[0];
      if (first) message = first;
    } else if (body?.detail || body?.title) {
      message = body.detail ?? body.title;
    }
  } catch {
    /* non-JSON error body: keep the generic message */
  }
  return new ApiError(message, res.status);
}

async function request<T>(path: string, init: RequestInit = {}, authed = true): Promise<T> {
  const headers = new Headers(init.headers);
  headers.set("Accept", "application/json");
  if (init.body) headers.set("Content-Type", "application/json");
  if (authed) {
    const token = tokenStore.get();
    if (token) headers.set("Authorization", `Bearer ${token}`);
  }

  let res: Response;
  try {
    res = await fetch(`${BASE}${path}`, { ...init, headers });
  } catch (e) {
    if ((e as Error).name === "AbortError") throw e;
    throw new ApiError("Can't reach the server. Check your connection and try again.", 0);
  }

  if (res.status === 401 && authed) {
    tokenStore.clear();
    unauthorizedHandler?.();
    throw new ApiError("Your session has ended. Please sign in again.", 401);
  }
  if (!res.ok) throw await toApiError(res);
  return (await res.json()) as T;
}

export const api = {
  login: (email: string, password: string) =>
    request<{ token: string; expiresIn: number }>(
      "/api/auth/login",
      { method: "POST", body: JSON.stringify({ email, password }) },
      false,
    ),
  register: (email: string, password: string) =>
    request<{ id: number; email: string }>(
      "/api/auth/register",
      { method: "POST", body: JSON.stringify({ email, password }) },
      false,
    ),
  search: (params: URLSearchParams, signal: AbortSignal) =>
    request<PagedResult>(`/api/candidates/search?${params.toString()}`, { signal }),
};
