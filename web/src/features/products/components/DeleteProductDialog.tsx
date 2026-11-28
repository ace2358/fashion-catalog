import { toast } from 'sonner'
import { useDeleteProduct } from '@/features/products/api/hooks'
import { ConfirmDeleteDialog } from '@/features/products/components/ConfirmDeleteDialog'

type DeleteProductDialogProps = {
  product: { id: string; name: string }
  onCancel: () => void
  onDeleted: () => void
}

export function DeleteProductDialog({ product, onCancel, onDeleted }: DeleteProductDialogProps) {
  const deleteProduct = useDeleteProduct()

  function handleConfirm() {
    deleteProduct.mutate(product.id, {
      onSuccess: () => {
        toast.success('Product deleted.')
        onDeleted()
      },
    })
  }

  return (
    <ConfirmDeleteDialog
      title={`Delete ${product.name}?`}
      description="The product and its variants disappear from the catalog. Its SKUs cannot be used again."
      isPending={deleteProduct.isPending}
      error={deleteProduct.error}
      onConfirm={handleConfirm}
      onCancel={onCancel}
    />
  )
}
