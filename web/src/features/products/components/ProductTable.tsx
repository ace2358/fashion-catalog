import { Pencil, Trash2 } from 'lucide-react'
import { Link } from 'react-router'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import type { ProductListItem } from '@/features/products/api/productsApi'
import { ProductStatusBadge } from '@/features/products/components/ProductStatusBadge'
import { ProductThumbnail } from '@/features/products/components/ProductThumbnail'
import { formatPriceRange } from '@/lib/format'
import { cn } from '@/lib/utils'

const SKELETON_ROWS = 6

type ProductTableProps = {
  /** Undefined while the first page is loading: shows skeleton rows. */
  products: ProductListItem[] | undefined
  /** True while the rows belong to the previous filters or page. */
  isStale: boolean
  onDelete: (product: ProductListItem) => void
}

export function ProductTable({ products, isStale, onDelete }: ProductTableProps) {
  return (
    <div className={cn('rounded-lg border transition-opacity', isStale && 'opacity-50')} aria-busy={isStale || !products}>
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead className="w-14">
              <span className="sr-only">Image</span>
            </TableHead>
            <TableHead>Name</TableHead>
            <TableHead className="text-right">Variants</TableHead>
            <TableHead className="text-right">Price</TableHead>
            <TableHead className="text-right">Stock</TableHead>
            <TableHead>Status</TableHead>
            <TableHead className="w-20">
              <span className="sr-only">Actions</span>
            </TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {products
            ? products.map((product) => <ProductRow key={product.id} product={product} onDelete={() => onDelete(product)} />)
            : Array.from({ length: SKELETON_ROWS }, (_, index) => <SkeletonRow key={index} />)}
        </TableBody>
      </Table>
    </div>
  )
}

function ProductRow({ product, onDelete }: { product: ProductListItem; onDelete: () => void }) {
  return (
    <TableRow>
      <TableCell>
        <ProductThumbnail url={product.thumbnailUrl} />
      </TableCell>
      <TableCell className="max-w-80 min-w-48 whitespace-normal">
        <div className="font-medium break-words">{product.name}</div>
        <div className="text-xs text-muted-foreground">
          {[product.brand, product.categoryName].filter(Boolean).join(' · ')}
        </div>
      </TableCell>
      <TableCell className="text-right tabular-nums">{product.variantCount}</TableCell>
      <TableCell className="text-right tabular-nums">{formatPriceRange(product.minPrice, product.maxPrice)}</TableCell>
      <TableCell className="text-right tabular-nums">{product.totalStock}</TableCell>
      <TableCell>
        <ProductStatusBadge status={product.status} />
      </TableCell>
      <TableCell>
        <Button variant="ghost" size="icon-sm" asChild>
          <Link to={`/products/${product.id}`} aria-label={`Edit ${product.name}`}>
            <Pencil aria-hidden="true" />
          </Link>
        </Button>
        <Button variant="ghost" size="icon-sm" aria-label={`Delete ${product.name}`} onClick={onDelete}>
          <Trash2 aria-hidden="true" />
        </Button>
      </TableCell>
    </TableRow>
  )
}

function SkeletonRow() {
  return (
    <TableRow>
      <TableCell>
        <Skeleton className="size-10" />
      </TableCell>
      <TableCell colSpan={6}>
        <Skeleton className="h-5 w-full" />
      </TableCell>
    </TableRow>
  )
}
