import { z } from 'zod'

// Mirrors StockAdjustmentRequestValidator.
const MAX_DELTA = 10_000

export const stockSchema = z.object({
  delta: z
    .string()
    .trim()
    .regex(/^[+-]?\d{1,6}$/, 'Enter a whole number, e.g. 5 or -2.')
    .transform(Number)
    .refine((delta) => delta !== 0, 'The change cannot be 0.')
    .refine((delta) => Math.abs(delta) <= MAX_DELTA, 'The change can be at most 10,000 up or down.'),
  reason: z.string().trim().min(1, 'Enter a reason.').max(200, 'Reason can have at most 200 characters.'),
})

export type StockFormInput = z.input<typeof stockSchema>
export type StockFormValues = z.output<typeof stockSchema>
