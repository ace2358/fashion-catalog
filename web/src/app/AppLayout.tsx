import { Shirt } from 'lucide-react'
import { Suspense } from 'react'
import { NavLink, Outlet } from 'react-router'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/utils'

/** App shell: sidebar + top bar around the current page. Below "md" the sidebar becomes a row on top. */
export function AppLayout() {
  return (
    <div className="flex min-h-svh flex-col md:flex-row">
      <aside className="flex items-center gap-4 border-b bg-sidebar px-4 py-2 md:w-56 md:flex-col md:items-stretch md:border-r md:border-b-0 md:px-3 md:py-4">
        <span className="px-2 font-semibold">FashionCatalog</span>
        <nav aria-label="Main">
          <NavLink
            to="/products"
            className={({ isActive }) =>
              cn(
                'flex items-center gap-2 rounded-md px-2 py-1.5 text-sm hover:bg-sidebar-accent',
                isActive && 'bg-sidebar-accent font-medium',
              )
            }
          >
            <Shirt className="size-4" aria-hidden="true" />
            Products
          </NavLink>
        </nav>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-14 items-center border-b px-4 md:px-6">
          <span className="text-sm text-muted-foreground">Product management</span>
        </header>
        <main className="flex-1 p-4 md:p-6">
          <Suspense fallback={<PageSkeleton />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  )
}

/** Shown while a page's chunk is downloading. */
function PageSkeleton() {
  return (
    <div role="status" aria-label="Loading page" className="space-y-4">
      <Skeleton className="h-8 w-48" />
      <Skeleton className="h-64 w-full" />
    </div>
  )
}
