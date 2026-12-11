import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { InventoryService } from './inventory.service';
import {
  AdjustStockRequest,
  InventoryItem,
} from '../models/inventory.model';

describe('InventoryService', () => {
  let service: InventoryService;
  let httpMock: HttpTestingController;

  const mockInventory: InventoryItem = {
    productId: 1,
    productName: 'Laptop',
    categoryName: 'Electronics',
    price: 55000,
    availableStock: 11,
    reorderLevel: 5,
    isLowStock: false,
    lastUpdatedAt: '2026-12-11T09:00:00Z',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });

    service = TestBed.inject(InventoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should retrieve all inventory items', () => {
    service.getInventory().subscribe((result) => {
      expect(result).toEqual([mockInventory]);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/inventory'
    );

    expect(request.request.method).toBe('GET');
    request.flush([mockInventory]);
  });

  it('should retrieve inventory by product ID', () => {
    service.getInventoryByProductId(1).subscribe((result) => {
      expect(result).toEqual(mockInventory);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/inventory/1'
    );

    expect(request.request.method).toBe('GET');
    request.flush(mockInventory);
  });

  it('should send a stock adjustment request', () => {
    const adjustment: AdjustStockRequest = {
      adjustmentType: 'Increase',
      quantity: 5,
      reason: 'New stock received',
    };

    const updatedInventory = {
      ...mockInventory,
      availableStock: 16,
    };

    service.adjustStock(1, adjustment).subscribe((result) => {
      expect(result).toEqual(updatedInventory);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/inventory/1/adjust'
    );

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(adjustment);
    request.flush(updatedInventory);
  });
});
