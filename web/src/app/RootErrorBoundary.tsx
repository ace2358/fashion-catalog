import { Button } from '@/components/ui/button'

/**
 * Shown by React Router (as errorElement) when a route throws while rendering or its chunk fails to load.
 * The error itself goes to the console; the user only sees a generic message.
 */
export function RootErrorBoundary() {
  return (
    <div role="alert" className="flex flex-col items-center gap-4 px-6 py-24 text-center">
      <h1 className="text-xl font-semibold">Something went wrong</h1>
      <p className="max-w-md text-sm text-muted-foreground">
        This page could not be displayed. Reload it, or go back to the products.
      </p>
      <div className="flex gap-2">
        <Button onClick={() => window.location.reload()}>Reload page</Button>
        <Button variant="outline" asChild>
          {/* A full page load (not <Link>) also resets any broken in-memory state. */}
          <a href="/products">Go to products</a>
        </Button>
      </div>
    </div>
  )
}
