import { ListMessage } from '@/features/products/components/ListMessage'
import { ApiError } from '@/lib/problemDetails'

type ProductListErrorProps = {
  error: Error
  onRetry: () => void
  onClearFilters: () => void
}

/** A 400 means a filter is wrong (e.g. min price above max price): retrying cannot help, clearing can. */
export function ProductListError({ error, onRetry, onClearFilters }: ProductListErrorProps) {
  if (error instanceof ApiError && error.status === 400) {
    const messages = Object.values(error.fieldErrors).flat()
    return (
      <ListMessage
        isError
        title="These filters are not valid"
        detail={messages.length > 0 ? messages.join(' ') : error.message}
        action={{ label: 'Clear filters', onClick: onClearFilters }}
      />
    )
  }

  return (
    <ListMessage
      isError
      title="Products could not be loaded"
      detail={error instanceof ApiError ? error.message : 'Something went wrong. Please try again.'}
      action={{ label: 'Try again', onClick: onRetry }}
    />
  )
}
