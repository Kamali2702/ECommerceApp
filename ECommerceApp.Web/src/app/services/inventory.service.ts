import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AdjustStockRequest,
  InventoryItem,
} from '../models/inventory.model';

@Injectable({
  providedIn: 'root',
})
export class InventoryService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = 'http://localhost:5102/api';

  getInventory(): Observable<InventoryItem[]> {
    return this.http.get<InventoryItem[]>(
      `${this.apiBaseUrl}/inventory`
    );
  }

  getInventoryByProductId(productId: number): Observable<InventoryItem> {
    return this.http.get<InventoryItem>(
      `${this.apiBaseUrl}/inventory/${productId}`
    );
  }

  adjustStock(
    productId: number,
    request: AdjustStockRequest
  ): Observable<InventoryItem> {
    return this.http.put<InventoryItem>(
      `${this.apiBaseUrl}/inventory/${productId}/adjust`,
      request
    );
  }
}
