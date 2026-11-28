import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { useDeleteImage } from '@/features/products/api/hooks'
import type { Product, ProductImage } from '@/features/products/api/productsApi'
import { ConfirmDeleteDialog } from '@/features/products/components/ConfirmDeleteDialog'
import { ImageUploader } from '@/features/products/components/ImageUploader'
import { toAssetUrl } from '@/lib/apiClient'

/** Images are saved at once (upload, delete); they are not part of the product form. */
export function ProductImages({ product }: { product: Product }) {
  const [imageToDelete, setImageToDelete] = useState<ProductImage | null>(null)
  const deleteImage = useDeleteImage(product.id)

  function closeDialog() {
    setImageToDelete(null)
    deleteImage.reset()
  }

  return (
    <section aria-labelledby="images-heading" className="space-y-4">
      <h2 id="images-heading" className="text-lg font-medium">
        Images
      </h2>
      {product.images.length > 0 && (
        <ul className="flex flex-wrap gap-4">
          {product.images.map((image, index) => (
            <li key={image.id} className="space-y-1 text-center">
              <img
                src={toAssetUrl(image.url)}
                alt={image.altText ?? `Image ${index + 1} of ${product.name}`}
                width={112}
                height={112}
                loading="lazy"
                className="size-28 rounded-lg border object-cover"
              />
              <Button
                variant="ghost"
                size="sm"
                aria-label={`Delete image ${index + 1}`}
                onClick={() => setImageToDelete(image)}
              >
                Delete
              </Button>
            </li>
          ))}
        </ul>
      )}
      <ImageUploader productId={product.id} imageCount={product.images.length} />
      {imageToDelete && (
        <ConfirmDeleteDialog
          title="Delete this image?"
          description="This cannot be undone."
          isPending={deleteImage.isPending}
          error={deleteImage.error}
          onConfirm={() => deleteImage.mutate(imageToDelete.id, { onSuccess: closeDialog })}
          onCancel={closeDialog}
        />
      )}
    </section>
  )
}
