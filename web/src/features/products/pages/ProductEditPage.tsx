import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'
import { Skeleton } from '@/components/ui/skeleton'
import { useCategories, useProduct } from '@/features/products/api/hooks'
import type { Category } from '@/features/products/api/productsApi'
import { CreateProductForm } from '@/features/products/components/CreateProductForm'
import { EditProductForm } from '@/features/products/components/EditProductForm'
import { MessagePanel } from '@/features/products/components/MessagePanel'
import { ApiError } from '@/lib/problemDetails'

/** /products/new (create) and /products/:id (edit). */
export default function ProductEditPage() {
  const { id } = useParams()
  const categories = useCategories()

  return (
    <div className="max-w-4xl space-y-6">
      <Link to="/products" className="text-sm text-muted-foreground hover:underline">
        ← Back to products
      </Link>
      {renderContent()}
    </div>
  )

  function renderContent() {
    if (categories.data) {
      return id ? <EditProduct key={id} id={id} categories={categories.data} /> : <CreateProductForm categories={categories.data} />
    }
    if (categories.isError) {
      return <LoadError error={categories.error} onRetry={() => void categories.refetch()} />
    }
    return <FormSkeleton />
  }
}

function EditProduct({ id, categories }: { id: string; categories: Category[] }) {
  const navigate = useNavigate()
  const product = useProduct(id)
  // Used as a key: a new number re-creates the form from the reloaded product.
  const [reloadCount, setReloadCount] = useState(0)

  async function handleReload() {
    const result = await product.refetch()
    if (result.isSuccess) {
      setReloadCount((count) => count + 1)
    } else {
      toast.error(result.error?.message ?? 'The product could not be reloaded.')
    }
  }

  if (product.data) {
    return <EditProductForm key={reloadCount} loaded={product.data} categories={categories} onReload={handleReload} />
  }
  if (product.isError) {
    return product.error instanceof ApiError && product.error.status === 404 ? (
      <MessagePanel
        title="Product not found"
        detail="It may have been deleted."
        action={{ label: 'Go to products', onClick: () => void navigate('/products') }}
      />
    ) : (
      <LoadError error={product.error} onRetry={() => void product.refetch()} />
    )
  }
  return <FormSkeleton />
}

function LoadError({ error, onRetry }: { error: Error; onRetry: () => void }) {
  return (
    <MessagePanel
      isError
      title="The form could not be loaded"
      detail={error instanceof ApiError ? error.message : 'Something went wrong. Please try again.'}
      action={{ label: 'Try again', onClick: onRetry }}
    />
  )
}

function FormSkeleton() {
  return (
    <div role="status" aria-label="Loading product" className="space-y-4">
      <Skeleton className="h-8 w-64" />
      <Skeleton className="h-40 w-full" />
      <Skeleton className="h-40 w-full" />
    </div>
  )
}
