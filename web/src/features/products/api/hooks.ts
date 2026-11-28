import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import {
  addVariant,
  adjustStock,
  createProduct,
  deleteImage,
  deleteProduct,
  getCategories,
  getProduct,
  getProducts,
  updateProduct,
  updateVariant,
  uploadImage,
  type CreateVariantRequest,
  type ProductListQuery,
  type StockAdjustmentRequest,
  type UpdateProductRequest,
  type UpdateVariantRequest,
} from '@/features/products/api/productsApi'
import { categoryKeys, productKeys } from '@/features/products/api/queryKeys'

export function useProducts(query: ProductListQuery) {
  return useQuery({
    queryKey: productKeys.list(query),
    queryFn: ({ signal }) => getProducts(query, signal),
    // A new filter or page is a new key: keep showing the old rows until the new ones arrive.
    placeholderData: keepPreviousData,
  })
}

/** For the edit form: always loaded fresh when the page opens, because the form needs the current ETag. */
export function useProduct(id: string) {
  return useQuery({
    queryKey: productKeys.detail(id),
    queryFn: ({ signal }) => getProduct(id, signal),
    gcTime: 0, // dropped when the page closes, so the next visit never starts from an old version
    staleTime: Infinity, // no surprise refetch (e.g. on window focus) while the user is editing
  })
}

export function useCategories() {
  return useQuery({
    queryKey: categoryKeys.all(),
    queryFn: ({ signal }) => getCategories(signal),
    staleTime: Infinity, // read-only reference data
  })
}

// Mutations: "void" = do not wait for the refetch, the form is done as soon as the save is.

export function useCreateProduct() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createProduct,
    onSuccess: () => void queryClient.invalidateQueries({ queryKey: productKeys.lists() }),
  })
}

export function useUpdateProduct(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ etag, body }: { etag: string; body: UpdateProductRequest }) => updateProduct(id, etag, body),
    onSuccess: () => invalidateProduct(queryClient, id),
  })
}

export function useDeleteProduct() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: deleteProduct,
    // Also after an error: a 404 means someone else deleted it, so the list is outdated.
    onSettled: () => void queryClient.invalidateQueries({ queryKey: productKeys.lists() }),
  })
}

export function useAddVariant(productId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: CreateVariantRequest) => addVariant(productId, body),
    onSuccess: () => invalidateProduct(queryClient, productId),
  })
}

export function useUpdateVariant(productId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ variantId, version, body }: { variantId: string; version: number; body: UpdateVariantRequest }) =>
      updateVariant(productId, variantId, version, body),
    onSuccess: () => invalidateProduct(queryClient, productId),
  })
}

export function useAdjustStock(productId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ variantId, body }: { variantId: string; body: StockAdjustmentRequest }) => adjustStock(variantId, body),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: productKeys.lists() })
      // Returned = waited for: the edit form needs the variant's new version (see applyStockChange).
      // A failed refetch does not reject, so it can never look like a failed adjustment.
      return queryClient.invalidateQueries({ queryKey: productKeys.detail(productId) })
    },
  })
}

export function useUploadImage(productId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ file, onProgress }: { file: File; onProgress: (progress: number) => void }) =>
      uploadImage(productId, file, onProgress),
    onSuccess: () => invalidateProduct(queryClient, productId),
  })
}

export function useDeleteImage(productId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (imageId: string) => deleteImage(productId, imageId),
    onSettled: () => invalidateProduct(queryClient, productId),
  })
}

function invalidateProduct(queryClient: QueryClient, id: string) {
  void queryClient.invalidateQueries({ queryKey: productKeys.detail(id) })
  void queryClient.invalidateQueries({ queryKey: productKeys.lists() })
}
