import type { Product, Variant } from '@/features/products/api/productsApi'

/**
 * A stock adjustment also changes the variant's version (its ETag), so the edit form needs the new one or the
 * next save of that variant would get a 412. The new version is taken from the reloaded product, but only if
 * nobody else edited the variant meanwhile: otherwise the old version stays and the 412 is correct.
 */
export function applyStockChange(saved: Product, latest: Product | undefined, variantId: string, stock: number): Product {
  const latestVariant = latest?.variants.find((variant) => variant.id === variantId)

  return {
    ...saved,
    variants: saved.variants.map((variant) => {
      if (variant.id !== variantId) {
        return variant
      }
      const isEditedElsewhere = !latestVariant || !hasSameFields(variant, latestVariant)
      return { ...variant, stock, version: isEditedElsewhere ? variant.version : latestVariant.version }
    }),
  }
}

function hasSameFields(a: Variant, b: Variant): boolean {
  return a.size === b.size && a.color === b.color && a.price === b.price && a.isActive === b.isActive
}
