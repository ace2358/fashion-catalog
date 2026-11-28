import { Button } from '@/components/ui/button'
import type { ImageUpload } from '@/features/products/hooks/useImageUploads'

type ImageUploadItemProps = {
  upload: ImageUpload
  onRetry: () => void
  onDismiss: () => void
}

export function ImageUploadItem({ upload, onRetry, onDismiss }: ImageUploadItemProps) {
  const { file, progress, error, canRetry } = upload

  return (
    <li className="flex flex-wrap items-center gap-x-4 gap-y-2 rounded-lg border px-3 py-2 text-sm">
      <span className="min-w-0 flex-1 wrap-anywhere">{file.name}</span>
      {error ? (
        <>
          <span role="alert" className="text-destructive">
            {error}
          </span>
          {canRetry && (
            <Button variant="outline" size="sm" onClick={onRetry}>
              Retry
            </Button>
          )}
          <Button variant="ghost" size="sm" onClick={onDismiss} aria-label={`Dismiss ${file.name}`}>
            Dismiss
          </Button>
        </>
      ) : (
        <progress value={progress} max={1} aria-label={`Uploading ${file.name}`} className="w-32" />
      )}
    </li>
  )
}
