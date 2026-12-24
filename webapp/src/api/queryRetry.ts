import type { ApiError } from "./types";

/**
 * `retry` de las queries por id: reintenta una vez, salvo con un 404. Lo que no existe no va a
 * aparecer al reintentar.
 */
export function retryUnlessNotFound(failureCount: number, error: ApiError): boolean {
  return error.statusCode !== 404 && failureCount < 1;
}
