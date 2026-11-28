import { ImageOff } from 'lucide-react'
import { toAssetUrl } from '@/lib/apiClient'

/** Fixed size, so rows do not jump while images load. The name is in the next cell, hence the empty alt. */
export function ProductThumbnail({ url }: { url: string | null }) {
  if (!url) {
    return (
      <div className="flex size-10 items-center justify-center rounded-md bg-muted text-muted-foreground">
        <ImageOff className="size-4" aria-hidden="true" />
      </div>
    )
  }

  return (
    <img src={toAssetUrl(url)} alt="" width={40} height={40} loading="lazy" className="size-10 rounded-md object-cover" />
  )
}
