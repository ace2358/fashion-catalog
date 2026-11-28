import { useFieldArray, useFormState, type Control } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { VariantRow } from '@/features/products/components/VariantRow'
import { emptyVariant } from '@/features/products/lib/formMapping'
import type { ProductFormInput, ProductFormValues } from '@/features/products/schemas/product.schema'

type VariantFieldsProps = {
  control: Control<ProductFormInput, unknown, ProductFormValues>
  maxVariants?: number
  onAdjustStock?: (variantId: string) => void
}

export function VariantFields({ control, maxVariants = Infinity, onAdjustStock }: VariantFieldsProps) {
  const { fields, append, remove } = useFieldArray({ control, name: 'variants' })
  const { errors } = useFormState({ control, name: 'variants' })
  // Errors about the list as a whole, e.g. "at least one variant".
  const listError = errors.variants?.root?.message ?? errors.variants?.message

  return (
    <section aria-labelledby="variants-heading" className="space-y-4">
      <h2 id="variants-heading" className="text-lg font-medium">
        Variants
      </h2>
      {/* field.id is a key made by useFieldArray; it keeps a row's state with the row when another is removed. */}
      {fields.map((field, index) => (
        <VariantRow
          key={field.id}
          control={control}
          index={index}
          canRemove={fields.length > 1}
          onRemove={() => remove(index)}
          onAdjustStock={onAdjustStock}
        />
      ))}
      {listError && (
        <p role="alert" className="text-sm text-destructive">
          {listError}
        </p>
      )}
      <Button type="button" variant="outline" disabled={fields.length >= maxVariants} onClick={() => append(emptyVariant())}>
        Add variant
      </Button>
    </section>
  )
}
