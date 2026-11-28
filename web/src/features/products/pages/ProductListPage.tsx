import { useState } from 'react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import { useCategories, useProducts } from '@/features/products/api/hooks'
import type { ProductListItem } from '@/features/products/api/productsApi'
import { DeleteProductDialog } from '@/features/products/components/DeleteProductDialog'
import { MessagePanel } from '@/features/products/components/MessagePanel'
import { ProductFilters } from '@/features/products/components/ProductFilters'
import { ProductListError } from '@/features/products/components/ProductListError'
import { ProductPagination } from '@/features/products/components/ProductPagination'
import { ProductTable } from '@/features/products/components/ProductTable'
import { useProductListParams } from '@/features/products/hooks/useProductListParams'

export default function ProductListPage() {
  const { query, getText, hasFilters, setParam, clearFilters } = useProductListParams()
  const products = useProducts(query)
  const categories = useCategories()
  // Used as a key: clearing re-creates the inputs, which also drops text that is still being debounced.
  const [clearCount, setClearCount] = useState(0)
  const [productToDelete, setProductToDelete] = useState<ProductListItem | null>(null)

  function handleClearFilters() {
    clearFilters()
    setClearCount((count) => count + 1)
  }

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between gap-4">
        <h1 className="text-2xl font-semibold">Products</h1>
        <Button asChild>
          <Link to="/products/new">New product</Link>
        </Button>
      </div>
      <ProductFilters
        key={clearCount}
        query={query}
        getText={getText}
        onChange={setParam}
        onClear={handleClearFilters}
        hasFilters={hasFilters}
        categories={categories.data ?? []}
        categoriesUnavailable={categories.isError}
      />
      {renderList()}
      {productToDelete && (
        <DeleteProductDialog
          product={productToDelete}
          onCancel={() => setProductToDelete(null)}
          onDeleted={() => setProductToDelete(null)}
        />
      )}
    </div>
  )

  function renderList() {
    if (products.isError && !products.data) {
      return (
        <ProductListError
          error={products.error}
          onRetry={() => void products.refetch()}
          onClearFilters={handleClearFilters}
        />
      )
    }
    if (!products.data) {
      return <ProductTable products={undefined} isStale={false} onDelete={setProductToDelete} />
    }

    const { items, page, totalCount, totalPages = 0 } = products.data
    const isStale = products.isPlaceholderData
    if (items.length === 0 && totalCount > 0) {
      return (
        <MessagePanel
          title="This page does not exist"
          detail={`The last page is page ${totalPages}.`}
          action={{ label: 'Go to the first page', onClick: () => setParam('page', '') }}
        />
      )
    }
    if (items.length === 0) {
      return hasFilters ? (
        <MessagePanel
          title="No products found"
          detail="No product matches these filters."
          action={{ label: 'Clear filters', onClick: handleClearFilters }}
        />
      ) : (
        <MessagePanel title="No products yet" detail="Products appear here once they are created." />
      )
    }

    return (
      <>
        <p role="status" className="text-sm text-muted-foreground">
          {totalCount} {totalCount === 1 ? 'product' : 'products'}
        </p>
        <ProductTable products={items} isStale={isStale} onDelete={setProductToDelete} />
        <ProductPagination
          page={page}
          totalPages={totalPages}
          disabled={isStale}
          onPageChange={(next) => setParam('page', next === 1 ? '' : String(next))}
        />
      </>
    )
  }
}
