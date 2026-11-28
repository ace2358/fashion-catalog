import { Button } from '@/components/ui/button'

type ProductPaginationProps = {
  page: number
  totalPages: number
  disabled: boolean
  onPageChange: (page: number) => void
}

export function ProductPagination({ page, totalPages, disabled, onPageChange }: ProductPaginationProps) {
  return (
    <nav aria-label="Pagination" className="flex items-center justify-end gap-2">
      <Button variant="outline" size="sm" disabled={disabled || page <= 1} onClick={() => onPageChange(page - 1)}>
        Previous
      </Button>
      <span className="text-sm text-muted-foreground">
        Page {page} of {totalPages}
      </span>
      <Button variant="outline" size="sm" disabled={disabled || page >= totalPages} onClick={() => onPageChange(page + 1)}>
        Next
      </Button>
    </nav>
  )
}
