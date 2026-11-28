import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate } from 'react-router'
import { toast } from 'sonner'
import { useCreateProduct } from '@/features/products/api/hooks'
import type { Category } from '@/features/products/api/productsApi'
import { ProductForm } from '@/features/products/components/ProductForm'
import { emptyProduct, toCreateProductRequest } from '@/features/products/lib/formMapping'
import { showServerError } from '@/features/products/lib/serverErrors'
import {
  createProductSchema,
  MAX_VARIANTS,
  type ProductFormInput,
  type ProductFormValues,
} from '@/features/products/schemas/product.schema'

export function CreateProductForm({ categories }: { categories: Category[] }) {
  const createProduct = useCreateProduct()
  const form = useForm<ProductFormInput, unknown, ProductFormValues>({
    resolver: zodResolver(createProductSchema),
    defaultValues: emptyProduct(),
  })

  async function handleSave(values: ProductFormValues) {
    try {
      await createProduct.mutateAsync(toCreateProductRequest(values))
      toast.success('Product created.')
    } catch (error) {
      showServerError(error, form.setError)
    }
  }

  // Rendering <Navigate> instead of the form also removes its unsaved-changes prompt before navigating.
  if (createProduct.isSuccess) {
    return <Navigate to={`/products/${createProduct.data.id}`} replace />
  }

  return (
    <ProductForm title="New product" form={form} categories={categories} maxVariants={MAX_VARIANTS} onSave={handleSave} />
  )
}
