import type { SyntheticEvent } from 'react'
import type { UseFormReturn } from 'react-hook-form'
import { Button } from '@/components/ui/button'
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import type { Category } from '@/features/products/api/productsApi'
import { SelectField } from '@/features/products/components/SelectField'
import { UnsavedChangesDialog } from '@/features/products/components/UnsavedChangesDialog'
import { VariantFields } from '@/features/products/components/VariantFields'
import { PRODUCT_STATUSES } from '@/features/products/hooks/useProductListParams'
import { toCategoryOptions } from '@/features/products/lib/categoryOptions'
import type { ProductFormInput, ProductFormValues } from '@/features/products/schemas/product.schema'

type ProductFormProps = {
  title: string
  form: UseFormReturn<ProductFormInput, unknown, ProductFormValues>
  categories: Category[]
  maxVariants?: number
  onSave: (values: ProductFormValues) => Promise<void>
  /** Edit only: opens the stock dialog of a saved variant. */
  onAdjustStock?: (variantId: string) => void
}

/** The fields shared by create and edit; what Save does is up to the parent. */
export function ProductForm({ title, form, categories, maxVariants, onSave, onAdjustStock }: ProductFormProps) {
  const { errors, isDirty, isSubmitting } = form.formState

  function handleSubmit(event: SyntheticEvent) {
    event.preventDefault()
    if (!isSubmitting) {
      void form.handleSubmit(onSave)()
    }
  }

  return (
    <Form {...form}>
      <h1 className="text-2xl font-semibold wrap-break-word">{title}</h1>
      <form noValidate onSubmit={handleSubmit}>
        {/* Disables every input and button while saving, so nothing can be edited in between. */}
        <fieldset disabled={isSubmitting} className="min-w-0 space-y-6">
          <div className="grid items-start gap-4 sm:grid-cols-2">
            <FormField
              control={form.control}
              name="name"
              render={({ field }) => (
                <FormItem className="sm:col-span-2">
                  <FormLabel>Name</FormLabel>
                  <FormControl>
                    <Input {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <SelectField
              control={form.control}
              name="categoryId"
              label="Category"
              placeholder="Choose a category"
              options={toCategoryOptions(categories)}
            />
            <SelectField
              control={form.control}
              name="status"
              label="Status"
              options={PRODUCT_STATUSES.map((status) => ({ value: status, label: status }))}
            />
            <FormField
              control={form.control}
              name="brand"
              render={({ field }) => (
                <FormItem className="sm:col-span-2">
                  <FormLabel>Brand (optional)</FormLabel>
                  <FormControl>
                    <Input {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
            <FormField
              control={form.control}
              name="description"
              render={({ field }) => (
                <FormItem className="sm:col-span-2">
                  <FormLabel>Description (optional)</FormLabel>
                  <FormControl>
                    <Textarea rows={4} {...field} />
                  </FormControl>
                  <FormMessage />
                </FormItem>
              )}
            />
          </div>

          <VariantFields control={form.control} maxVariants={maxVariants} onAdjustStock={onAdjustStock} />

          {errors.root?.server && (
            <p role="alert" className="text-sm text-destructive">
              {errors.root.server.message}
            </p>
          )}
          <Button type="submit">{isSubmitting ? 'Saving…' : 'Save'}</Button>
        </fieldset>
      </form>
      <UnsavedChangesDialog isDirty={isDirty} />
    </Form>
  )
}
