import { apiClient } from '@/lib/apiClient'
import type { components, paths } from '@/types/api'

export type ProductListQuery = NonNullable<paths['/api/v1/products']['get']['parameters']['query']>
export type ProductListItem = components['schemas']['ProductListItemDto']
export type ProductListPage = components['schemas']['PagedResponseOfProductListItemDto']
export type ProductStatus = components['schemas']['ProductStatus']
export type Category = components['schemas']['CategoryDto']
export type Product = components['schemas']['ProductDto']
export type Variant = components['schemas']['VariantDto']
export type ProductImage = components['schemas']['ProductImageDto']
export type CreateProductRequest = components['schemas']['CreateProductRequest']
export type UpdateProductRequest = components['schemas']['UpdateProductRequest']
export type CreateVariantRequest = components['schemas']['CreateVariantRequest']
export type UpdateVariantRequest = components['schemas']['UpdateVariantRequest']
export type StockAdjustmentRequest = components['schemas']['StockAdjustmentRequest']
export type StockAdjustmentResponse = components['schemas']['StockAdjustmentResponse']

/** A product together with the ETag it was loaded with; PUT must send that ETag back as If-Match. */
export type ProductWithETag = { product: Product; etag: string }

// "signal" comes from TanStack Query: it aborts the request when its result is no longer needed.

export async function getProducts(query: ProductListQuery, signal: AbortSignal): Promise<ProductListPage> {
  const response = await apiClient.get<ProductListPage>('/products', { params: query, signal })
  return response.data
}

export async function getProduct(id: string, signal: AbortSignal): Promise<ProductWithETag> {
  const response = await apiClient.get<Product>(`/products/${encodeURIComponent(id)}`, { signal })
  return { product: response.data, etag: String(response.headers.etag) }
}

export async function createProduct(body: CreateProductRequest): Promise<Product> {
  const response = await apiClient.post<Product>('/products', body)
  return response.data
}

/** Product fields only; variants have their own endpoints. */
export async function updateProduct(id: string, etag: string, body: UpdateProductRequest): Promise<ProductWithETag> {
  const response = await apiClient.put<Product>(`/products/${id}`, body, { headers: { 'If-Match': etag } })
  return { product: response.data, etag: String(response.headers.etag) }
}

export async function deleteProduct(id: string): Promise<void> {
  await apiClient.delete(`/products/${id}`)
}

export async function addVariant(productId: string, body: CreateVariantRequest): Promise<Variant> {
  const response = await apiClient.post<Variant>(`/products/${productId}/variants`, body)
  return response.data
}

/** A variant's ETag is its quoted version. */
export async function updateVariant(
  productId: string,
  variantId: string,
  version: number,
  body: UpdateVariantRequest,
): Promise<Variant> {
  const response = await apiClient.put<Variant>(`/products/${productId}/variants/${variantId}`, body, {
    headers: { 'If-Match': `"${version}"` },
  })
  return response.data
}

export async function adjustStock(variantId: string, body: StockAdjustmentRequest): Promise<StockAdjustmentResponse> {
  const response = await apiClient.post<StockAdjustmentResponse>(`/variants/${variantId}/stock-adjustments`, body)
  return response.data
}

export async function uploadImage(
  productId: string,
  file: File,
  onProgress: (progress: number) => void,
): Promise<ProductImage> {
  const form = new FormData()
  form.append('file', file)
  const response = await apiClient.post<ProductImage>(`/products/${productId}/images`, form, {
    timeout: 120_000, // 5 MB on a slow connection takes longer than a normal request
    onUploadProgress: (event) => onProgress(event.progress ?? 0),
  })
  return response.data
}

export async function deleteImage(productId: string, imageId: string): Promise<void> {
  await apiClient.delete(`/products/${productId}/images/${imageId}`)
}

export async function getCategories(signal: AbortSignal): Promise<Category[]> {
  const response = await apiClient.get<Category[]>('/categories', { signal })
  return response.data
}
