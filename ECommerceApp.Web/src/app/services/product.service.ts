import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResponse, ProductSearchRequest } from '../models/cart.model';
import {
  Category,
  CreateCategoryRequest,
  CreateProductRequest,
  HealthStatus,
  Product,
  UpdateCategoryRequest,
  UpdateProductRequest,
} from '../models/product.model';

@Injectable({
  providedIn: 'root',
})
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = 'http://localhost:5102/api';

  // Product operations

  getProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(`${this.apiBaseUrl}/products`);
  }


  searchProducts(request: ProductSearchRequest): Observable<PagedResponse<Product>> {
    let params = new HttpParams()
      .set('sortBy', request.sortBy)
      .set('sortDirection', request.sortDirection)
      .set('pageNumber', request.pageNumber)
      .set('pageSize', request.pageSize);

    if (request.searchTerm?.trim()) {
      params = params.set('searchTerm', request.searchTerm.trim());
    }

    if (request.categoryId && request.categoryId > 0) {
      params = params.set('categoryId', request.categoryId);
    }

    if (request.minPrice !== undefined) {
      params = params.set('minPrice', request.minPrice);
    }

    if (request.maxPrice !== undefined) {
      params = params.set('maxPrice', request.maxPrice);
    }

    return this.http.get<PagedResponse<Product>>(
      `${this.apiBaseUrl}/products/search`,
      { params }
    );
  }

  getProductById(id: number): Observable<Product> {
    return this.http.get<Product>(`${this.apiBaseUrl}/products/${id}`);
  }

  createProduct(payload: CreateProductRequest): Observable<Product> {
    return this.http.post<Product>(`${this.apiBaseUrl}/products`, payload);
  }

  updateProduct(id: number, payload: UpdateProductRequest): Observable<Product> {
    return this.http.put<Product>(`${this.apiBaseUrl}/products/${id}`, payload);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiBaseUrl}/products/${id}`);
  }

  // Category operations

  getCategories(): Observable<Category[]> {
    return this.http.get<Category[]>(`${this.apiBaseUrl}/categories`);
  }

  getCategoryById(id: number): Observable<Category> {
    return this.http.get<Category>(`${this.apiBaseUrl}/categories/${id}`);
  }

  createCategory(payload: CreateCategoryRequest): Observable<Category> {
    return this.http.post<Category>(`${this.apiBaseUrl}/categories`, payload);
  }

  updateCategory(id: number, payload: UpdateCategoryRequest): Observable<Category> {
    return this.http.put<Category>(`${this.apiBaseUrl}/categories/${id}`, payload);
  }

  deleteCategory(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiBaseUrl}/categories/${id}`);
  }

  // Backend health

  checkHealth(): Observable<HealthStatus> {
    return this.http.get<HealthStatus>(`${this.apiBaseUrl}/health`);
  }
}
