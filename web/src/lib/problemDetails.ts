import type { components } from '@/types/api'

/**
 * The API's error body (RFC 9457). The standard fields come from the OpenAPI document; the extension
 * members below are added by the API at runtime, so the document does not list them.
 */
export type ProblemDetails = components['schemas']['ValidationProblemDetails'] & {
  /** Stable error code to switch on, e.g. "sku.duplicate". */
  code?: string
  traceId?: string
  /** 409 only: the request field that conflicts, e.g. "variants[1].sku". */
  field?: string
  /** 422 "stock.insufficient" only. */
  currentStock?: number
}

/** Every failed API call is rejected with this error, so the UI handles one error type. */
export class ApiError extends Error {
  /** HTTP status, or null when there was no response (API down, no network, timeout). */
  readonly status: number | null
  readonly problem: ProblemDetails

  constructor(status: number | null, problem: ProblemDetails, options?: ErrorOptions) {
    super(problem.detail ?? problem.title ?? 'Something went wrong. Please try again.', options)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }

  get code(): string | undefined {
    return this.problem.code
  }

  /** Field errors of a 400, keyed by camelCase path ("variants[1].price"). */
  get fieldErrors(): Record<string, string[]> {
    return this.problem.errors ?? {}
  }

  /** Only a missing response or a 5xx can succeed on a second try; a 4xx gives the same answer again. */
  get isRetryable(): boolean {
    return this.status === null || this.status >= 500
  }
}

/** False for bodies that are not from our API, e.g. an HTML error page from a proxy. */
export function isProblemDetails(body: unknown): body is ProblemDetails {
  return typeof body === 'object' && body !== null && 'title' in body && typeof body.title === 'string'
}
