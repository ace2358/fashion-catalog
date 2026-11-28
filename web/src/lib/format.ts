const vndFormat = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' })

/** 199000 -> "199.000 ₫" */
export function formatVnd(amount: number): string {
  return vndFormat.format(amount)
}

/** "199.000 ₫", "199.000 ₫ – 259.000 ₫", or "—" for a product without variants. */
export function formatPriceRange(min: number | null, max: number | null): string {
  if (min === null || max === null) {
    return '—'
  }
  return min === max ? formatVnd(min) : `${formatVnd(min)} – ${formatVnd(max)}`
}
