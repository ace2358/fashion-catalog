import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { useAddVariant, useUpdateProduct, useUpdateVariant } from '@/features/products/api/hooks'
import type { Category, ProductWithETag, Variant } from '@/features/products/api/productsApi'
import { productKeys } from '@/features/products/api/queryKeys'
import { ConcurrencyConflictDialog } from '@/features/products/components/ConcurrencyConflictDialog'
import { ProductForm } from '@/features/products/components/ProductForm'
import { StockDialog } from '@/features/products/components/StockDialog'
import { toFormInput } from '@/features/products/lib/formMapping'
import { planSaveSteps, type SaveStep } from '@/features/products/lib/saveSteps'
import { showServerError } from '@/features/products/lib/serverErrors'
import { applyStockChange } from '@/features/products/lib/stockChange'
import { editProductSchema, type ProductFormInput, type ProductFormValues } from '@/features/products/schemas/product.schema'
import { ApiError } from '@/lib/problemDetails'

type EditProductFormProps = {
  loaded: ProductWithETag
  categories: Category[]
  /** Loads the latest version and re-creates this form with it. */
  onReload: () => Promise<void>
}

export function EditProductForm({ loaded, categories, onReload }: EditProductFormProps) {
  // The last state this user has seen AND that is on the server: its ETag and variant versions go into If-Match.
  // Deliberately not updated by background refetches: a newer version here would defeat the conflict check.
  const [saved, setSaved] = useState(loaded)
  const [hasConflict, setHasConflict] = useState(false)
  const [stockVariantId, setStockVariantId] = useState<string | null>(null)
  const stockVariant = saved.product.variants.find((variant) => variant.id === stockVariantId)
  const queryClient = useQueryClient()
  const updateProduct = useUpdateProduct(loaded.product.id)
  const addVariant = useAddVariant(loaded.product.id)
  const updateVariant = useUpdateVariant(loaded.product.id)
  const form = useForm<ProductFormInput, unknown, ProductFormValues>({
    resolver: zodResolver(editProductSchema),
    defaultValues: toFormInput(loaded.product),
  })

  async function handleSave(values: ProductFormValues) {
    const steps = planSaveSteps(saved.product, values)
    if (steps.length === 0) {
      form.reset(toFormInput(saved.product))
      toast.info('There are no changes to save.')
      return
    }

    let current = saved
    let errorPathPrefix = ''
    try {
      for (const step of steps) {
        errorPathPrefix = step.kind === 'product' ? '' : `variants[${step.index}].`
        current = await runStep(current, step)
      }
      form.reset(toFormInput(current.product))
      toast.success('Product saved.')
    } catch (error) {
      if (current !== saved) {
        toast.warning('Only a part of your changes was saved.')
      }
      if (error instanceof ApiError && error.status === 412) {
        setHasConflict(true)
      } else {
        showServerError(error, form.setError, errorPathPrefix)
      }
    }
    setSaved(current) // also after a failure: the next Save continues from what was saved
  }

  /** Sends one request and returns the new saved state. */
  async function runStep(current: ProductWithETag, step: SaveStep): Promise<ProductWithETag> {
    const { product, etag } = current
    switch (step.kind) {
      case 'product': {
        const result = await updateProduct.mutateAsync({ etag, body: step.body })
        // Keep the variants this user has seen: the response may hold someone else's newer ones.
        return { etag: result.etag, product: { ...result.product, variants: product.variants } }
      }
      case 'addVariant': {
        const variant = await addVariant.mutateAsync(step.body)
        form.setValue(`variants.${step.index}.variantId`, variant.id) // from now on this row is an update
        return { etag, product: { ...product, variants: [...product.variants, variant] } }
      }
      case 'updateVariant': {
        const variant = await updateVariant.mutateAsync(step)
        return { etag, product: { ...product, variants: replaceVariant(product.variants, variant) } }
      }
    }
  }

  function handleStockAdjusted(variantId: string, stock: number) {
    const latest = queryClient.getQueryData<ProductWithETag>(productKeys.detail(saved.product.id))
    setSaved({ ...saved, product: applyStockChange(saved.product, latest?.product, variantId, stock) })

    // Also the new default value, so the read-only stock field does not count as an unsaved change.
    const row = form.getValues('variants').findIndex((variant) => variant.variantId === variantId)
    form.resetField(`variants.${row}.stock`, { defaultValue: String(stock) })
    setStockVariantId(null)
  }

  return (
    <>
      <ProductForm
        title={`Edit ${saved.product.name}`}
        form={form}
        categories={categories}
        onSave={handleSave}
        onAdjustStock={setStockVariantId}
      />
      {stockVariant && (
        <StockDialog
          productId={saved.product.id}
          variant={stockVariant}
          onClose={() => setStockVariantId(null)}
          onAdjusted={(stock) => handleStockAdjusted(stockVariant.id, stock)}
        />
      )}
      <ConcurrencyConflictDialog open={hasConflict} onKeepEditing={() => setHasConflict(false)} onReload={onReload} />
    </>
  )
}

function replaceVariant(variants: Variant[], updated: Variant): Variant[] {
  return variants.map((variant) => (variant.id === updated.id ? updated : variant))
}
