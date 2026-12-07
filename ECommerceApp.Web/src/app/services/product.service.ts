import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Category,
  CreateProductRequest,
  HealthStatus,
  Product,
} from '../models/product.model';

@Injectable({
  providedIn: 'root',
})
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = 'http://localhost:5102/api';

  getProducts(): Observable<Product[]> {
    return this.http.get<Product[]>(`${this.apiBaseUrl}/products`);
  }

  getCategories(): Observable<Category[]> {
    return this.http.get<Category[]>(`${this.apiBaseUrl}/categories`);
  }

  createProduct(payload: CreateProductRequest): Observable<Product> {
    return this.http.post<Product>(`${this.apiBaseUrl}/products`, payload);
  }

  checkHealth(): Observable<HealthStatus> {
    return this.http.get<HealthStatus>(`${this.apiBaseUrl}/health`);
  }
}
