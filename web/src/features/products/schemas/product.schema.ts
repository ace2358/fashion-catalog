import { z } from 'zod'

// Mirrors the backend validators (limits and normalisation). The API stays the authority: whatever slips
// through here comes back as a 400 and is shown on the same field.

export const MAX_VARIANTS = 50
const MAX_STOCK = 2_147_483_647 // int32

// Number inputs hold text while typing; a valid text is turned into a number for the request.
const price = z
  .string()
  .trim()
  // 13 digits + 2 decimals is the most a JavaScript number holds exactly (the database allows 16 + 2).
  .regex(/^\d{1,13}(\.\d{1,2})?$/, 'Enter a price of 0 or more, with at most 2 decimals.')
  .transform(Number)

const stock = z
  .string()
  .trim()
  .regex(/^\d{1,10}$/, 'Enter a whole number of 0 or more.')
  .transform(Number)
  .pipe(z.number().max(MAX_STOCK, 'This number is too large.'))

const variantSchema = z.object({
  /** Null until the variant is saved. */
  variantId: z.string().nullable(),
  sku: z
    .string()
    .trim()
    .toUpperCase()
    .min(3, 'SKU needs at least 3 characters.')
    .max(64, 'SKU can have at most 64 characters.')
    .regex(/^[A-Z0-9-]+$/, "SKU may only contain letters A-Z, digits and '-'."),
  size: z.string().trim().toUpperCase().min(1, 'Enter a size.').max(20, 'Size can have at most 20 characters.'),
  color: z.string().trim().min(1, 'Enter a colour.').max(50, 'Colour can have at most 50 characters.'),
  price,
  stock,
  isActive: z.boolean(),
})

const variantsSchema = z
  .array(variantSchema)
  .min(1, 'A product needs at least one variant.')
  .superRefine((variants, context) => {
    const skus = new Set<string>()
    const sizeColors = new Set<string>()
    variants.forEach((variant, index) => {
      if (skus.has(variant.sku)) {
        context.addIssue({ code: 'custom', path: [index, 'sku'], message: 'Another variant has the same SKU.' })
      }
      skus.add(variant.sku)

      const sizeColor = JSON.stringify([variant.size, variant.color.toUpperCase()])
      if (sizeColors.has(sizeColor)) {
        context.addIssue({ code: 'custom', path: [index, 'color'], message: 'Another variant has the same size and colour.' })
      }
      sizeColors.add(sizeColor)
    })
  })

const optionalText = (max: number) =>
  z
    .string()
    .trim()
    .max(max, `At most ${max} characters.`)
    .transform((text) => text || null)

const baseSchema = z.object({
  name: z
    .string()
    .trim()
    .min(2, 'Name needs at least 2 characters.')
    .max(200, 'Name can have at most 200 characters.')
    .regex(/[\p{L}\p{N}]/u, 'Name must contain at least one letter or digit.'),
  description: optionalText(4000),
  brand: optionalText(100),
  categoryId: z.string().min(1, 'Choose a category.'),
  status: z.enum(['Draft', 'Active', 'Archived']),
  variants: variantsSchema,
})

type BaseValues = z.output<typeof baseSchema>

function checkActiveRule(values: BaseValues, context: z.RefinementCtx) {
  if (values.status === 'Active' && !values.variants.some((variant) => variant.isActive)) {
    context.addIssue({
      code: 'custom',
      path: ['status'],
      message: 'A product can only be Active if it has at least one active variant.',
    })
  }
}

export const editProductSchema = baseSchema.superRefine(checkActiveRule)

/** The API limits the number of variants only when they are created together with the product. */
export const createProductSchema = baseSchema
  .extend({ variants: variantsSchema.max(MAX_VARIANTS, `A product can have at most ${MAX_VARIANTS} variants.`) })
  .superRefine(checkActiveRule)

/** What the inputs hold (text) ... */
export type ProductFormInput = z.input<typeof baseSchema>
/** ... and what a valid form gives on submit (trimmed, numbers parsed). */
export type ProductFormValues = BaseValues
export type VariantFormInput = ProductFormInput['variants'][number]
export type VariantFormValues = ProductFormValues['variants'][number]
