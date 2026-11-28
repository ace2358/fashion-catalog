import type { Category } from '@/features/products/api/productsApi'

/** Options like "Men" and "Men › Shirts", sorted so a child is listed under its parent. */
export function toCategoryOptions(categories: Category[]): { value: string; label: string }[] {
  return categories
    .map((category) => {
      const parent = categories.find((other) => other.id === category.parentId)
      return { value: category.id, label: parent ? `${parent.name} › ${category.name}` : category.name }
    })
    .sort((a, b) => a.label.localeCompare(b.label))
}
