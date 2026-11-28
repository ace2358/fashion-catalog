import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import type { Category, ProductListQuery } from '@/features/products/api/productsApi'
import { DebouncedInput } from '@/features/products/components/DebouncedInput'
import { SelectFilter } from '@/features/products/components/SelectFilter'
import { DEFAULT_SORT, PRODUCT_STATUSES, SORT_OPTIONS, type FilterKey } from '@/features/products/hooks/useProductListParams'

/** A Radix Select item cannot have an empty value, so "no filter" needs a name. */
const ALL = 'all'

type ProductFiltersProps = {
  query: ProductListQuery
  getText: (key: FilterKey) => string
  onChange: (key: FilterKey | 'sort', value: string) => void
  onClear: () => void
  hasFilters: boolean
  categories: Category[]
  categoriesUnavailable: boolean
}

export function ProductFilters(props: ProductFiltersProps) {
  const { query, getText, onChange, onClear, hasFilters, categories, categoriesUnavailable } = props

  function textFilter(key: FilterKey, label: string, options: { type?: string; maxLength?: number } = {}) {
    const isNumber = options.type === 'number'
    return (
      <div className="space-y-1.5">
        <Label htmlFor={`filter-${key}`}>{label}</Label>
        <DebouncedInput
          id={`filter-${key}`}
          value={getText(key)}
          onCommit={(value) => onChange(key, value)}
          min={isNumber ? 0 : undefined}
          step={isNumber ? 'any' : undefined}
          {...options}
        />
      </div>
    )
  }

  return (
    <div role="search" aria-label="Product filters" className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
      {textFilter('q', 'Search name', { type: 'search', maxLength: 200 })}
      <SelectFilter
        label="Category"
        value={query.categoryId ?? ALL}
        options={[
          { value: ALL, label: categoriesUnavailable ? 'Categories unavailable' : 'All categories' },
          ...categories.map((category) => ({ value: category.id, label: categoryPath(category, categories) })),
        ].sort(allFirstThenByLabel)}
        onChange={(value) => onChange('categoryId', value === ALL ? '' : value)}
        disabled={categories.length === 0}
      />
      <SelectFilter
        label="Status"
        value={query.status ?? ALL}
        options={[
          { value: ALL, label: 'All statuses' },
          ...PRODUCT_STATUSES.map((status) => ({ value: status, label: status })),
        ]}
        onChange={(value) => onChange('status', value === ALL ? '' : value)}
      />
      <SelectFilter
        label="Sort by"
        value={query.sort ?? DEFAULT_SORT}
        options={SORT_OPTIONS}
        onChange={(value) => onChange('sort', value === DEFAULT_SORT ? '' : value)}
      />
      {textFilter('minPrice', 'Min price (₫)', { type: 'number' })}
      {textFilter('maxPrice', 'Max price (₫)', { type: 'number' })}
      {textFilter('size', 'Size', { maxLength: 20 })}
      {textFilter('color', 'Colour', { maxLength: 50 })}
      {hasFilters && (
        <div className="sm:col-span-2 lg:col-span-4">
          <Button variant="outline" size="sm" onClick={onClear}>
            Clear filters
          </Button>
        </div>
      )}
    </div>
  )
}

/** "Men" or "Men › Shirts", so a child is listed under its parent. */
function categoryPath(category: Category, categories: Category[]): string {
  const parent = categories.find((other) => other.id === category.parentId)
  return parent ? `${parent.name} › ${category.name}` : category.name
}

function allFirstThenByLabel(a: { value: string; label: string }, b: { value: string; label: string }): number {
  if (a.value === ALL) return -1
  if (b.value === ALL) return 1
  return a.label.localeCompare(b.label)
}
