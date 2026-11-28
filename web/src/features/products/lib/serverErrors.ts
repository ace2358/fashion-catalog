import type { FieldPath, UseFormSetError } from 'react-hook-form'
import type { ProductFormInput } from '@/features/products/schemas/product.schema'
import { ApiError } from '@/lib/problemDetails'

const FORM_FIELD = /^(name|description|brand|categoryId|status|variants\.\d+\.(sku|size|color|price|stock|isActive))$/

/**
 * Shows a failed save in the form: on the field the API names, otherwise as a message above the buttons.
 * pathPrefix is e.g. "variants[2]." for the variant endpoints, which report "sku" instead of "variants[2].sku".
 */
export function showServerError(error: unknown, setError: UseFormSetError<ProductFormInput>, pathPrefix = '') {
  if (!(error instanceof ApiError)) {
    setError('root.server', { message: 'Something went wrong. Please try again.' })
    return
  }

  const errors = Object.entries(error.fieldErrors).map(([path, messages]) => ({ path, message: messages.join(' ') }))
  if (error.problem.field) {
    errors.push({ path: error.problem.field, message: error.message }) // 409, e.g. sku.duplicate
  }
  if (error.code === 'product.no_active_variant') {
    // A variant request is about that row's checkbox; a product request is about the status.
    errors.push({ path: pathPrefix ? 'isActive' : 'status', message: error.message })
  }

  const formMessages: string[] = []
  for (const { path, message } of errors) {
    const field = toFormField(pathPrefix + path)
    if (field) {
      setError(field, { type: 'server', message })
    } else {
      formMessages.push(message)
    }
  }

  if (errors.length === 0) {
    formMessages.push(error.message)
  }
  if (formMessages.length > 0) {
    setError('root.server', { message: formMessages.join(' ') })
  }
}

/** "variants[1].price" -> "variants.1.price"; undefined when the form has no such field (e.g. "$.colour"). */
function toFormField(path: string): FieldPath<ProductFormInput> | undefined {
  const field = path.replace(/\[(\d+)\]/g, '.$1')
  return FORM_FIELD.test(field) ? (field as FieldPath<ProductFormInput>) : undefined
}
