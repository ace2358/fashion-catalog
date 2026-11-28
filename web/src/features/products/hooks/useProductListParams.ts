import { useSearchParams } from 'react-router'
import type { ProductListQuery, ProductStatus } from '@/features/products/api/productsApi'

export const PRODUCT_STATUSES: ProductStatus[] = ['Draft', 'Active', 'Archived']

export const SORT_OPTIONS = [
  { value: '-createdAt', label: 'Newest first' },
  { value: 'createdAt', label: 'Oldest first' },
  { value: 'name', label: 'Name A–Z' },
  { value: '-name', label: 'Name Z–A' },
  { value: 'price', label: 'Price low to high' },
  { value: '-price', label: 'Price high to low' },
]
export const DEFAULT_SORT = '-createdAt'

const PAGE_SIZE = 10

export const FILTER_KEYS = ['q', 'categoryId', 'status', 'minPrice', 'maxPrice', 'size', 'color'] as const
export type FilterKey = (typeof FILTER_KEYS)[number]

/** The URL is the only state of the list (filters, sort, page), so links, reload and Back all work. */
export function useProductListParams() {
  const [searchParams, setSearchParams] = useSearchParams()

  function setParam(key: FilterKey | 'sort' | 'page', value: string) {
    const next = new URLSearchParams(searchParams)
    if (value) {
      next.set(key, value)
    } else {
      next.delete(key)
    }
    if (key !== 'page') {
      next.delete('page') // another filter or sort starts again at page 1
    }
    // Only page changes get a history entry; otherwise Back would undo filters one by one.
    setSearchParams(next, { replace: key !== 'page' })
  }

  function clearFilters() {
    const next = new URLSearchParams(searchParams)
    for (const key of [...FILTER_KEYS, 'page']) {
      next.delete(key)
    }
    setSearchParams(next, { replace: true })
  }

  return {
    query: toQuery(searchParams),
    /** The text as it is in the URL; inputs show this, even when it is not a valid filter. */
    getText: (key: FilterKey) => searchParams.get(key) ?? '',
    hasFilters: FILTER_KEYS.some((key) => searchParams.has(key)),
    setParam,
    clearFilters,
  }
}

/** Anyone can edit the URL, so values that cannot be valid are ignored instead of sent to the API. */
function toQuery(params: URLSearchParams): ProductListQuery {
  const page = params.get('page') ?? ''
  const sort = params.get('sort')
  const categoryId = params.get('categoryId') ?? ''

  return {
    q: params.get('q') ?? undefined,
    categoryId: /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(categoryId) ? categoryId : undefined,
    status: PRODUCT_STATUSES.find((status) => status === params.get('status')),
    minPrice: toPrice(params.get('minPrice')),
    maxPrice: toPrice(params.get('maxPrice')),
    size: params.get('size') ?? undefined,
    color: params.get('color') ?? undefined,
    sort: SORT_OPTIONS.find((option) => option.value === sort)?.value ?? DEFAULT_SORT,
    page: /^[1-9]\d{0,5}$/.test(page) ? Number(page) : 1,
    pageSize: PAGE_SIZE,
  }
}

function toPrice(text: string | null): number | undefined {
  return text !== null && /^\d{1,13}(\.\d+)?$/.test(text) ? Number(text) : undefined
}
