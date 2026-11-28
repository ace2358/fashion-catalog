import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Form, FormControl, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form'
import { Input } from '@/components/ui/input'
import { useAdjustStock } from '@/features/products/api/hooks'
import type { Variant } from '@/features/products/api/productsApi'
import { stockSchema, type StockFormInput, type StockFormValues } from '@/features/products/schemas/stock.schema'
import { ApiError } from '@/lib/problemDetails'

type StockDialogProps = {
  productId: string
  variant: Variant
  onClose: () => void
  onAdjusted: (stock: number) => void
}

/** Must be rendered outside the product <form>: React submit events bubble out of dialogs to parent forms. */
export function StockDialog({ productId, variant, onClose, onAdjusted }: StockDialogProps) {
  const [currentStock, setCurrentStock] = useState(variant.stock)
  const adjustStock = useAdjustStock(productId)
  const form = useForm<StockFormInput, unknown, StockFormValues>({
    resolver: zodResolver(stockSchema),
    defaultValues: { delta: '', reason: '' },
  })
  const { errors, isSubmitting } = form.formState

  async function handleSubmit(values: StockFormValues) {
    try {
      const { stock } = await adjustStock.mutateAsync({ variantId: variant.id, body: values })
      toast.success(`Stock of ${variant.sku} is now ${stock}.`)
      onAdjusted(stock)
    } catch (error) {
      showError(error)
    }
  }

  function showError(error: unknown) {
    if (!(error instanceof ApiError)) {
      form.setError('root.server', { message: 'Something went wrong. Please try again.' })
      return
    }
    if (error.code === 'stock.insufficient') {
      setCurrentStock(error.problem.currentStock ?? currentStock)
      form.setError('delta', { message: error.message })
      return
    }
    if (error.status === null) {
      // Repeating an adjustment that did arrive would apply it twice, so do not simply say "try again".
      form.setError('root.server', {
        message: 'No answer from the server, so the change may have been applied. Reload the page and check the stock first.',
      })
      return
    }

    const { delta, reason } = error.fieldErrors
    if (delta) form.setError('delta', { message: delta.join(' ') })
    if (reason) form.setError('reason', { message: reason.join(' ') })
    if (!delta && !reason) form.setError('root.server', { message: error.message })
  }

  return (
    <Dialog open onOpenChange={(isOpen) => !isOpen && !isSubmitting && onClose()}>
      <DialogContent showCloseButton={false}>
        <DialogHeader>
          <DialogTitle>Adjust stock of {variant.sku}</DialogTitle>
          <DialogDescription>Current stock: {currentStock}</DialogDescription>
        </DialogHeader>
        <Form {...form}>
          <form noValidate onSubmit={(event) => void form.handleSubmit(handleSubmit)(event)}>
            <fieldset disabled={isSubmitting} className="min-w-0 space-y-4">
              <FormField
                control={form.control}
                name="delta"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Change (e.g. 5 or -2)</FormLabel>
                    <FormControl>
                      <Input {...field} autoComplete="off" />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
              <FormField
                control={form.control}
                name="reason"
                render={({ field }) => (
                  <FormItem>
                    <FormLabel>Reason</FormLabel>
                    <FormControl>
                      <Input {...field} />
                    </FormControl>
                    <FormMessage />
                  </FormItem>
                )}
              />
              {errors.root?.server && (
                <p role="alert" className="text-sm text-destructive">
                  {errors.root.server.message}
                </p>
              )}
              <DialogFooter>
                <Button type="button" variant="outline" onClick={onClose}>
                  Cancel
                </Button>
                <Button type="submit">{isSubmitting ? 'Saving…' : 'Adjust stock'}</Button>
              </DialogFooter>
            </fieldset>
          </form>
        </Form>
      </DialogContent>
    </Dialog>
  )
}
