import { lazy } from 'react'
import { createBrowserRouter, Navigate } from 'react-router'
import { AppLayout } from '@/app/AppLayout'
import { RootErrorBoundary } from '@/app/RootErrorBoundary'

// Each page is its own JavaScript chunk, downloaded on first visit. AppLayout has the <Suspense> fallback.
const ProductListPage = lazy(() => import('@/features/products/pages/ProductListPage'))
const ProductEditPage = lazy(() => import('@/features/products/pages/ProductEditPage'))
const NotFoundPage = lazy(() => import('@/app/NotFoundPage'))

export const router = createBrowserRouter([
  {
    element: <AppLayout />,
    // Last resort: the shell itself failed.
    errorElement: <RootErrorBoundary />,
    children: [
      { index: true, element: <Navigate to="/products" replace /> },
      // errorElement per page: a broken page shows its error inside the shell, the sidebar keeps working.
      { path: 'products', element: <ProductListPage />, errorElement: <RootErrorBoundary /> },
      { path: 'products/new', element: <ProductEditPage />, errorElement: <RootErrorBoundary /> },
      { path: 'products/:id', element: <ProductEditPage />, errorElement: <RootErrorBoundary /> },
      { path: '*', element: <NotFoundPage />, errorElement: <RootErrorBoundary /> },
    ],
  },
])
