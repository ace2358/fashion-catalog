import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { getCategories, getProducts, type ProductListQuery } from '@/features/products/api/productsApi'
import { categoryKeys, productKeys } from '@/features/products/api/queryKeys'

export function useProducts(query: ProductListQuery) {
  return useQuery({
    queryKey: productKeys.list(query),
    queryFn: ({ signal }) => getProducts(query, signal),
    // A new filter or page is a new key: keep showing the old rows until the new ones arrive.
    placeholderData: keepPreviousData,
  })
}

export function useCategories() {
  return useQuery({
    queryKey: categoryKeys.all(),
    queryFn: ({ signal }) => getCategories(signal),
    staleTime: Infinity, // read-only reference data
  })
}
