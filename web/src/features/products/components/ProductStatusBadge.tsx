import { Badge } from '@/components/ui/badge'
import type { ProductStatus } from '@/features/products/api/productsApi'

const VARIANTS = { Active: 'default', Draft: 'secondary', Archived: 'outline' } as const

export function ProductStatusBadge({ status }: { status: ProductStatus }) {
  return <Badge variant={VARIANTS[status]}>{status}</Badge>
}
