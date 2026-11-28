import { useWatch, type Control } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form'
import { Input } from '@/components/ui/input'
import type { ProductFormInput, ProductFormValues } from '@/features/products/schemas/product.schema'

type VariantRowProps = {
  control: Control<ProductFormInput, unknown, ProductFormValues>
  index: number
  canRemove: boolean
  onRemove: () => void
  onAdjustStock?: (variantId: string) => void
}

export function VariantRow({ control, index, canRemove, onRemove, onAdjustStock }: VariantRowProps) {
  // A saved variant keeps its SKU, changes stock through stock adjustments, and is deactivated, not removed.
  const variantId = useWatch({ control, name: `variants.${index}.variantId` })
  const isSaved = variantId !== null

  function textField(name: 'sku' | 'size' | 'color' | 'price' | 'stock', label: string, isReadOnly = false) {
    return (
      <FormField
        control={control}
        name={`variants.${index}.${name}`}
        render={({ field }) => (
          <FormItem>
            <FormLabel>{label}</FormLabel>
            <FormControl>
              <Input
                {...field}
                inputMode={name === 'price' ? 'decimal' : name === 'stock' ? 'numeric' : undefined}
                readOnly={isReadOnly}
                className={isReadOnly ? 'bg-muted' : undefined}
              />
            </FormControl>
            <FormMessage />
          </FormItem>
        )}
      />
    )
  }

  return (
    <fieldset className="min-w-0 space-y-4 rounded-lg border p-4">
      <legend className="px-1 text-sm text-muted-foreground">Variant {index + 1}</legend>
      <div className="grid items-start gap-4 sm:grid-cols-3 lg:grid-cols-5">
        {textField('sku', 'SKU', isSaved)}
        {textField('size', 'Size')}
        {textField('color', 'Colour')}
        {textField('price', 'Price (₫)')}
        {textField('stock', 'Stock', isSaved)}
      </div>
      <div className="flex items-start justify-between gap-4">
        <FormField
          control={control}
          name={`variants.${index}.isActive`}
          render={({ field }) => (
            <FormItem>
              <div className="flex items-center gap-2">
                <FormControl>
                  <input
                    type="checkbox"
                    ref={field.ref}
                    name={field.name}
                    checked={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                  />
                </FormControl>
                <FormLabel>Active</FormLabel>
              </div>
              <FormMessage />
            </FormItem>
          )}
        />
        {variantId !== null && onAdjustStock && (
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => onAdjustStock(variantId)}
            aria-label={`Adjust stock of variant ${index + 1}`}
          >
            Adjust stock
          </Button>
        )}
        {!isSaved && (
          <Button
            type="button"
            variant="ghost"
            size="sm"
            disabled={!canRemove}
            onClick={onRemove}
            aria-label={`Remove variant ${index + 1}`}
          >
            Remove
          </Button>
        )}
      </div>
    </fieldset>
  )
}
