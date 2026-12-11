import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { DashboardSummary } from '../../models/dashboard.model';
import { AdminDashboard } from './admin-dashboard';

describe('AdminDashboard', () => {
  let component: AdminDashboard;
  let fixture: ComponentFixture<AdminDashboard>;
  let httpMock: HttpTestingController;

  const mockSummary: DashboardSummary = {
    totalProducts: 4,
    totalStockUnits: 100,
    lowStockProducts: 1,
    outOfStockProducts: 0,
    totalInventoryValue: 250000,
    productsByCategory: [
      {
        categoryId: 1,
        categoryName: 'Electronics',
        productCount: 3,
      },
    ],
    lowStockItems: [
      {
        productId: 2,
        productName: 'Keyboard',
        categoryName: 'Accessories',
        availableStock: 2,
        reorderLevel: 5,
      },
    ],
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminDashboard],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);

    fixture = TestBed.createComponent(AdminDashboard);
    component = fixture.componentInstance;

    httpMock
      .expectOne('http://localhost:5102/api/dashboard/summary')
      .flush(mockSummary);

    fixture.detectChanges();
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the dashboard component', () => {
    expect(component).toBeTruthy();
  });

  it('should load dashboard summary from the API', () => {
    expect(component.summary()).toEqual(mockSummary);
    expect(component.loading()).toBe(false);
    expect(component.errorMessage()).toBe('');
  });

  it('should display product and inventory metrics', () => {
    const content = fixture.nativeElement.textContent;

    expect(content).toContain('Total Products');
    expect(content).toContain('4');
    expect(content).toContain('Total Stock Units');
    expect(content).toContain('Low Stock Products');
    expect(content).toContain('Products by Category');
  });

  it('should identify low-stock products', () => {
    expect(component.hasLowStock()).toBe(true);
    expect(component.stockAlertMessage()).toBe(
      '1 product needs stock attention.'
    );
  });
});
