import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'

export const API = 'http://localhost:3000/api/v1'

/** Answers the app's HTTP requests in tests. Each test adds the handlers it needs with server.use(). */
export const server = setupServer(
  http.get(`${API}/categories`, () =>
    HttpResponse.json([{ id: 'category-1', name: 'Men', slug: 'men', parentId: null }]),
  ),
)

/** An error like the API sends it. */
export function problem(status: number, code: string, detail: string, extensions: object = {}) {
  return HttpResponse.json({ status, title: 'Error', code, detail, ...extensions }, { status })
}
