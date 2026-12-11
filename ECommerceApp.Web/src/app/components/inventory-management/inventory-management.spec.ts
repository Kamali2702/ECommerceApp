import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { InventoryItem } from '../../models/inventory.model';
import { InventoryManagementComponent } from './inventory-management';

describe('InventoryManagementComponent', () => {
  let component: InventoryManagementComponent;
  let fixture: ComponentFixture<InventoryManagementComponent>;
  let httpMock: HttpTestingController;

  const mockInventory: InventoryItem[] = [
    {
      productId: 1,
      productName: 'Laptop',
      categoryName: 'Electronics',
      price: 55000,
      availableStock: 10,
      reorderLevel: 5,
      isLowStock: false,
      lastUpdatedAt: '2026-12-11T09:00:00Z',
    },
    {
      productId: 2,
      productName: 'Keyboard',
      categoryName: 'Accessories',
      price: 1500,
      availableStock: 3,
      reorderLevel: 5,
      isLowStock: true,
      lastUpdatedAt: '2026-12-11T09:00:00Z',
    },
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InventoryManagementComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(InventoryManagementComponent);
    component = fixture.componentInstance;

    fixture.detectChanges();

    httpMock.expectOne('http://localhost:5102/api/inventory')
      .flush(mockInventory);

    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the inventory component', () => {
    expect(component).toBeTruthy();
  });

  it('should load inventory records', () => {
    expect(component.inventory()).toEqual(mockInventory);
    expect(component.isLoading()).toBe(false);
  });

  it('should calculate the low-stock product count', () => {
    expect(component.lowStockCount()).toBe(1);
  });

  it('should reject invalid adjustment quantity', () => {
    component.openAdjustment(mockInventory[0]);
    component.quantity = 0;

    component.saveAdjustment();

    expect(component.errorMessage()).toBe(
      'Quantity must be a positive whole number.'
    );
  });

  it('should reject a decrease greater than available stock', () => {
    component.openAdjustment(mockInventory[1]);
    component.adjustmentType = 'Decrease';
    component.quantity = 4;
    component.reason = 'Stock correction';

    component.saveAdjustment();

    expect(component.errorMessage()).toBe(
      'Decrease quantity cannot exceed the available stock.'
    );
  });

  it('should send a valid stock adjustment request', () => {
    component.openAdjustment(mockInventory[0]);
    component.adjustmentType = 'Increase';
    component.quantity = 5;
    component.reason = 'New stock received';

    component.saveAdjustment();

    const request = httpMock.expectOne(
      'http://localhost:5102/api/inventory/1/adjust'
    );

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({
      adjustmentType: 'Increase',
      quantity: 5,
      reason: 'New stock received',
    });

    request.flush({
      ...mockInventory[0],
      availableStock: 15,
    });

    httpMock.expectOne('http://localhost:5102/api/inventory')
      .flush([
        {
          ...mockInventory[0],
          availableStock: 15,
        },
        mockInventory[1],
      ]);

    expect(component.isSaving()).toBe(false);
    expect(component.inventory()[0].availableStock).toBe(15);
    expect(component.successMessage()).toContain(
      'Stock updated successfully'
    );
  });
});
