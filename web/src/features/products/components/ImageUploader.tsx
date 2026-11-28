import { useDropzone } from 'react-dropzone'
import { ImageUploadItem } from '@/features/products/components/ImageUploadItem'
import { useImageUploads } from '@/features/products/hooks/useImageUploads'
import { cn } from '@/lib/utils'

// Same limits as the API, which also checks the file's real content.
const ACCEPTED_TYPES = { 'image/jpeg': ['.jpg', '.jpeg'], 'image/png': ['.png'], 'image/webp': ['.webp'] }
const MAX_BYTES = 5 * 1024 * 1024
const MAX_IMAGES = 10

export function ImageUploader({ productId, imageCount }: { productId: string; imageCount: number }) {
  const { uploads, addFiles, retry, dismiss } = useImageUploads(productId)
  const isFull = imageCount >= MAX_IMAGES
  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    accept: ACCEPTED_TYPES,
    minSize: 1,
    maxSize: MAX_BYTES,
    disabled: isFull,
    onDrop: (accepted, rejected) => void addFiles(accepted, rejected),
  })

  return (
    <div className="space-y-4">
      <div
        {...getRootProps({
          role: 'button',
          'aria-label': 'Add images',
          'aria-disabled': isFull,
          className: cn(
            'rounded-lg border border-dashed p-6 text-center text-sm text-muted-foreground outline-none focus-visible:ring-3 focus-visible:ring-ring/50',
            isDragActive && 'bg-muted',
            isFull ? 'opacity-50' : 'cursor-pointer',
          ),
        })}
      >
        <input {...getInputProps()} />
        {isFull
          ? `A product can have at most ${MAX_IMAGES} images. Delete one to add another.`
          : 'Drop images here, or click to choose. JPEG, PNG or WebP, up to 5 MB each.'}
      </div>
      {uploads.length > 0 && (
        <ul aria-label="Uploads" className="space-y-2">
          {uploads.map((upload) => (
            <ImageUploadItem
              key={upload.id}
              upload={upload}
              onRetry={() => void retry(upload)}
              onDismiss={() => dismiss(upload.id)}
            />
          ))}
        </ul>
      )}
    </div>
  )
}
