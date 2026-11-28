import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router/dom'
import { router } from '@/app/routes'
import { Toaster } from '@/components/ui/sonner'
import { ApiError } from '@/lib/problemDetails'

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      // Up to 2 retries, for network errors and 5xx only. Mutations are never retried (Query's default).
      retry: (failureCount, error) => error instanceof ApiError && error.isRetryable && failureCount < 2,
    },
  },
})

export function Providers() {
  return (
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
      <Toaster position="top-right" />
    </QueryClientProvider>
  )
}
