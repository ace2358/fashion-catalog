import type {
  CreateVariantRequest,
  Product,
  UpdateProductRequest,
  UpdateVariantRequest,
} from '@/features/products/api/productsApi'
import { toCreateVariantRequest, toUpdateVariantRequest } from '@/features/products/lib/formMapping'
import type { ProductFormValues } from '@/features/products/schemas/product.schema'

/** One API request of an edit. "index" is the variant's row in the form, so an error lands on that row. */
export type SaveStep =
  | { kind: 'product'; body: UpdateProductRequest }
  | { kind: 'addVariant'; index: number; body: CreateVariantRequest }
  | { kind: 'updateVariant'; index: number; variantId: string; version: number; body: UpdateVariantRequest }

/**
 * Compares the form with the last saved state and returns only the requests that are needed, in a safe order.
 * The API saves the product and each variant separately, so an edit is several requests and can stop half-way.
 * Because steps are computed from what is SAVED, pressing Save again sends only what is still missing.
 */
export function planSaveSteps(saved: Product, values: ProductFormValues): SaveStep[] {
  const productSteps = planProductStep(saved, values)
  const variantSteps = planVariantSteps(saved, values)

  // "An Active product needs an active variant" is checked after every request. Becoming Active may depend
  // on the variant changes, so it goes last. Otherwise the product goes first: leaving Active must come before
  // the last variant is deactivated, and a stale product (412) stops the save before anything is written.
  const becomesActive = saved.status !== 'Active' && values.status === 'Active'
  return becomesActive ? [...variantSteps, ...productSteps] : [...productSteps, ...variantSteps]
}

function planProductStep(saved: Product, values: ProductFormValues): SaveStep[] {
  const isUnchanged =
    values.name === saved.name &&
    values.description === saved.description &&
    values.brand === saved.brand &&
    values.categoryId === saved.categoryId &&
    values.status === saved.status
  if (isUnchanged) {
    return []
  }

  return [
    {
      kind: 'product',
      body: {
        name: values.name,
        description: values.description,
        brand: values.brand,
        categoryId: values.categoryId,
        status: values.status,
        // PUT replaces everything: without this, saving would erase the attributes (not editable here).
        attributes: saved.attributes,
      },
    },
  ]
}

function planVariantSteps(saved: Product, values: ProductFormValues): SaveStep[] {
  const steps: SaveStep[] = []
  values.variants.forEach((variant, index) => {
    const before = saved.variants.find((other) => other.id === variant.variantId)
    if (!before) {
      steps.push({ kind: 'addVariant', index, body: toCreateVariantRequest(variant) })
    } else if (
      variant.size !== before.size ||
      variant.color !== before.color ||
      variant.price !== before.price ||
      variant.isActive !== before.isActive
    ) {
      steps.push({
        kind: 'updateVariant',
        index,
        variantId: before.id,
        version: before.version,
        body: toUpdateVariantRequest(variant),
      })
    }
  })

  // Deactivations last, so replacing the only active variant never leaves an Active product without one.
  const isDeactivation = (step: SaveStep) => step.kind === 'updateVariant' && !step.body.isActive
  return [...steps.filter((step) => !isDeactivation(step)), ...steps.filter(isDeactivation)]
}
