import { apiClient } from '@/lib/apiClient'
import type { components, paths } from '@/types/api'

export type ProductListQuery = NonNullable<paths['/api/v1/products']['get']['parameters']['query']>
export type ProductListItem = components['schemas']['ProductListItemDto']
export type ProductListPage = components['schemas']['PagedResponseOfProductListItemDto']
export type ProductStatus = components['schemas']['ProductStatus']
export type Category = components['schemas']['CategoryDto']

// "signal" comes from TanStack Query: it aborts the request when its result is no longer needed.

export async function getProducts(query: ProductListQuery, signal: AbortSignal): Promise<ProductListPage> {
  const response = await apiClient.get<ProductListPage>('/products', { params: query, signal })
  return response.data
}

export async function getCategories(signal: AbortSignal): Promise<Category[]> {
  const response = await apiClient.get<Category[]>('/categories', { signal })
  return response.data
}
