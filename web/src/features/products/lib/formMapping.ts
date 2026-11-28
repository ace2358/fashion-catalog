import type {
  CreateProductRequest,
  CreateVariantRequest,
  Product,
  UpdateVariantRequest,
} from '@/features/products/api/productsApi'
import type {
  ProductFormInput,
  ProductFormValues,
  VariantFormInput,
  VariantFormValues,
} from '@/features/products/schemas/product.schema'

export function emptyVariant(): VariantFormInput {
  return { variantId: null, sku: '', size: '', color: '', price: '', stock: '0', isActive: true }
}

export function emptyProduct(): ProductFormInput {
  return { name: '', description: '', brand: '', categoryId: '', status: 'Draft', variants: [emptyVariant()] }
}

export function toFormInput(product: Product): ProductFormInput {
  return {
    name: product.name,
    description: product.description ?? '',
    brand: product.brand ?? '',
    categoryId: product.categoryId,
    status: product.status,
    variants: product.variants.map((variant) => ({
      variantId: variant.id,
      sku: variant.sku,
      size: variant.size,
      color: variant.color,
      price: String(variant.price),
      stock: String(variant.stock),
      isActive: variant.isActive,
    })),
  }
}

// The API rejects unknown properties, so every body lists its properties instead of spreading the form values.

export function toCreateProductRequest(values: ProductFormValues): CreateProductRequest {
  return {
    name: values.name,
    description: values.description,
    brand: values.brand,
    categoryId: values.categoryId,
    status: values.status,
    variants: values.variants.map(toCreateVariantRequest),
  }
}

export function toCreateVariantRequest(variant: VariantFormValues): CreateVariantRequest {
  return {
    sku: variant.sku,
    size: variant.size,
    color: variant.color,
    price: variant.price,
    stock: variant.stock,
    isActive: variant.isActive,
  }
}

/** SKU and stock cannot change here. */
export function toUpdateVariantRequest(variant: VariantFormValues): UpdateVariantRequest {
  return { size: variant.size, color: variant.color, price: variant.price, isActive: variant.isActive }
}
