import axios from 'axios'
import { ApiError, isProblemDetails } from '@/lib/problemDetails'

const baseUrl = import.meta.env.VITE_API_BASE_URL
if (!baseUrl) {
  throw new Error('VITE_API_BASE_URL is not set. Copy web/.env.example to web/.env and restart Vite.')
}

/** The only Axios instance. It rejects with ApiError (or Axios' CanceledError for a cancelled request). */
export const apiClient = axios.create({
  baseURL: `${baseUrl}/api/v1`,
  timeout: 30_000,
})

apiClient.interceptors.response.use(undefined, (error: unknown) => Promise.reject(toApiError(error)))

function toApiError(error: unknown): unknown {
  // A cancelled request is not a failure: TanStack Query aborts requests it no longer needs.
  if (axios.isCancel(error) || !axios.isAxiosError<unknown>(error)) {
    return error
  }

  if (!error.response) {
    return new ApiError(
      null,
      { title: 'Network error', detail: 'Cannot reach the server. Check your connection and try again.' },
      { cause: error },
    )
  }

  const { status, data } = error.response
  const problem = isProblemDetails(data) ? data : { title: `Request failed with status ${status}`, status }
  return new ApiError(status, problem, { cause: error })
}

/** The API returns image URLs relative to its own origin, e.g. "/uploads/...". */
export function toAssetUrl(path: string): string {
  return `${baseUrl}${path}`
}
