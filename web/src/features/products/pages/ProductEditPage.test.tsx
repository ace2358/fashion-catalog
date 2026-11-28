import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { createMemoryRouter } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { expect, test } from 'vitest'
import type { Product } from '@/features/products/api/productsApi'
import ProductEditPage from '@/features/products/pages/ProductEditPage'
import { API, problem, server } from '@/test/server'

const product: Product = {
  id: 'product-1',
  name: 'Linen Shirt',
  slug: 'linen-shirt',
  description: null,
  brand: null,
  categoryId: 'category-1',
  categoryName: 'Men',
  status: 'Active',
  attributes: {},
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
  version: 1,
  variants: [
    { id: 'variant-1', sku: 'SHIRT-M', size: 'M', color: 'White', price: 199000, stock: 3, isActive: true, version: 10 },
  ],
  images: [],
}

function renderPage(path: string) {
  const router = createMemoryRouter(
    [
      { path: '/products/new', element: <ProductEditPage /> },
      { path: '/products/:id', element: <ProductEditPage /> },
    ],
    { initialEntries: [path] },
  )
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } })
  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  )
  return userEvent.setup()
}

function respondWithProduct(current: () => Product) {
  server.use(
    http.get(`${API}/products/product-1`, () =>
      HttpResponse.json(current(), { headers: { ETag: `"${current().version}"` } }),
    ),
  )
}

const inputValue = (label: string) => screen.getByLabelText<HTMLInputElement>(label).value

test('Create_InvalidInput_ShowsFieldErrorsAndSendsNothing', async () => {
  let requests = 0
  server.use(
    http.post(`${API}/products`, () => {
      requests++
      return HttpResponse.json(product, { status: 201 })
    }),
  )
  const user = renderPage('/products/new')

  await user.type(await screen.findByLabelText('SKU'), 'bad sku!')
  await user.type(screen.getByLabelText('Price (₫)'), '-5')
  await user.click(screen.getByRole('button', { name: 'Save' }))

  await screen.findByText('Name needs at least 2 characters.')
  screen.getByText('Choose a category.')
  screen.getByText("SKU may only contain letters A-Z, digits and '-'.")
  screen.getByText('Enter a price of 0 or more, with at most 2 decimals.')
  expect(requests).toBe(0)
})

test('Edit_StaleETag_ShowsConflictDialogAndReloadsLatest', async () => {
  let current = product
  const ifMatchHeaders: (string | null)[] = []
  respondWithProduct(() => current)
  server.use(
    http.put(`${API}/products/product-1`, ({ request }) => {
      ifMatchHeaders.push(request.headers.get('If-Match'))
      return problem(412, 'product.concurrency_conflict', 'The product has changed.')
    }),
  )
  const user = renderPage('/products/product-1')
  await user.type(await screen.findByLabelText('Brand (optional)'), 'My brand')

  // Someone else saves first.
  current = { ...product, name: 'Linen Shirt v2', version: 2 }
  await user.click(screen.getByRole('button', { name: 'Save' }))

  await screen.findByRole('heading', { name: 'Someone else changed this product' })
  await user.click(screen.getByRole('button', { name: 'Reload latest' }))

  await screen.findByRole('heading', { name: 'Edit Linen Shirt v2' })
  expect(inputValue('Name')).toBe('Linen Shirt v2')
  expect(inputValue('Brand (optional)')).toBe('')
  expect(screen.queryByRole('dialog')).toBeNull()
  expect(ifMatchHeaders).toEqual(['"1"']) // sent once, with the ETag from GET, and never retried
})

test('AdjustStock_InsufficientThenValid_ShowsErrorInlineThenSavesWithNewVersion', async () => {
  let current = product
  let variantIfMatch: string | null = null
  respondWithProduct(() => current)
  server.use(
    http.post(`${API}/variants/variant-1/stock-adjustments`, async ({ request }) => {
      const { delta } = (await request.json()) as { delta: number }
      const stock = current.variants[0].stock + delta
      if (stock < 0) {
        return problem(422, 'stock.insufficient', 'Not enough stock: 3 in stock, cannot apply -5.', { currentStock: 3 })
      }
      // Like the API: changing the stock also changes the variant's version.
      current = { ...product, variants: [{ ...product.variants[0], stock, version: 11 }] }
      return HttpResponse.json({ variantId: 'variant-1', stock })
    }),
    http.put(`${API}/products/product-1/variants/variant-1`, ({ request }) => {
      variantIfMatch = request.headers.get('If-Match')
      return HttpResponse.json({ ...current.variants[0], price: 250000, version: 12 })
    }),
  )
  const user = renderPage('/products/product-1')
  await user.click(await screen.findByRole('button', { name: 'Adjust stock of variant 1' }))
  const dialog = within(screen.getByRole('dialog'))

  await user.type(dialog.getByLabelText('Change (e.g. 5 or -2)'), '-5')
  await user.type(dialog.getByLabelText('Reason'), 'Damaged')
  await user.click(dialog.getByRole('button', { name: 'Adjust stock' }))
  await dialog.findByText('Not enough stock: 3 in stock, cannot apply -5.')

  await user.clear(dialog.getByLabelText('Change (e.g. 5 or -2)'))
  await user.type(dialog.getByLabelText('Change (e.g. 5 or -2)'), '-2')
  await user.click(dialog.getByRole('button', { name: 'Adjust stock' }))
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull())
  expect(inputValue('Stock')).toBe('1')

  // The next save of this variant must use the version created by the stock change, or it would get a 412.
  await user.clear(screen.getByLabelText('Price (₫)'))
  await user.type(screen.getByLabelText('Price (₫)'), '250000')
  await user.click(screen.getByRole('button', { name: 'Save' }))
  await waitFor(() => expect(variantIfMatch).toBe('"11"'))
})
