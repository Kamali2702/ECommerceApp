export interface Product {
  productId: number;
  categoryId: number;
  categoryName: string;
  productName: string;
  description: string;
  price: number;
  stockQuantity: number;
  createdAt: string;
}

export interface Category {
  categoryId: number;
  categoryName: string;
  description: string | null;
}

export interface CreateProductRequest {
  categoryId: number;
  productName: string;
  description: string;
  price: number;
  stockQuantity: number;
}

export interface UpdateProductRequest extends CreateProductRequest {}

export interface CreateCategoryRequest {
  categoryName: string;
  description: string | null;
}

export interface UpdateCategoryRequest extends CreateCategoryRequest {}

export interface HealthStatus {
  status: string;
  database: string;
}
