import { useState } from 'react'
import type { FileRejection } from 'react-dropzone'
import { useUploadImage } from '@/features/products/api/hooks'
import { ApiError } from '@/lib/problemDetails'

export type ImageUpload = {
  id: number
  file: File
  /** 0 to 1 */
  progress: number
  error: string | null
  /** False when the same file can never succeed (wrong type or size). */
  canRetry: boolean
}

/** The files being uploaded or failed. A finished upload leaves this list and appears among the product's images. */
export function useImageUploads(productId: string) {
  const [uploads, setUploads] = useState<ImageUpload[]>([])
  const uploadImage = useUploadImage(productId)

  function update(id: number, changes: Partial<ImageUpload>) {
    setUploads((current) => current.map((upload) => (upload.id === id ? { ...upload, ...changes } : upload)))
  }

  function dismiss(id: number) {
    setUploads((current) => current.filter((upload) => upload.id !== id))
  }

  async function upload({ id, file }: ImageUpload) {
    update(id, { progress: 0, error: null })
    try {
      await uploadImage.mutateAsync({ file, onProgress: (progress) => update(id, { progress }) })
      dismiss(id)
    } catch (error) {
      update(id, { error: toMessage(error), canRetry: !(error instanceof ApiError) || error.status !== 400 })
    }
  }

  async function addFiles(accepted: File[], rejected: FileRejection[]) {
    const accepteds = accepted.map((file) => toUpload(file, null))
    const rejecteds = rejected.map(({ file, errors }) => toUpload(file, toRejectionMessage(errors[0]?.code)))
    setUploads((current) => [...current, ...accepteds, ...rejecteds])

    // One after the other: the server gives each image the next position, so the order stays as dropped.
    for (const item of accepteds) {
      await upload(item)
    }
  }

  return { uploads, addFiles, retry: upload, dismiss }
}

let nextId = 1

function toUpload(file: File, error: string | null): ImageUpload {
  return { id: nextId++, file, progress: 0, error, canRetry: false }
}

function toRejectionMessage(code: string | undefined): string {
  switch (code) {
    case 'file-invalid-type':
      return 'Only JPEG, PNG and WebP images are allowed.'
    case 'file-too-large':
      return 'The image is larger than 5 MB.'
    case 'file-too-small':
      return 'The file is empty.'
    default:
      return 'This file cannot be uploaded.'
  }
}

function toMessage(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return 'Something went wrong. Please try again.'
  }
  return Object.values(error.fieldErrors).flat().join(' ') || error.message
}
