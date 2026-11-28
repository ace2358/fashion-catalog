import type { ProductListQuery } from '@/features/products/api/productsApi'

export const productKeys = {
  /** Prefix of every list query: invalidating it refreshes the list for all filters and pages. */
  lists: () => ['products', 'list'] as const,
  list: (query: ProductListQuery) => [...productKeys.lists(), query] as const,
  detail: (id: string) => ['products', 'detail', id] as const,
}

export const categoryKeys = {
  all: () => ['categories'] as const,
}
