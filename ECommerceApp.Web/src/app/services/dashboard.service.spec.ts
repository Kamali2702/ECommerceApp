import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { DashboardService } from './dashboard.service';

describe('DashboardService', () => {
  let service: DashboardService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });

    service = TestBed.inject(DashboardService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should retrieve the dashboard summary', () => {
    const mockSummary = {
      totalProducts: 4,
      totalStockUnits: 100,
      lowStockProducts: 1,
      outOfStockProducts: 0,
      totalInventoryValue: 50000,
      productsByCategory: [
        {
          categoryId: 1,
          categoryName: 'Electronics',
          productCount: 4,
        },
      ],
      lowStockItems: [],
    };

    service.getSummary().subscribe((result) => {
      expect(result).toEqual(mockSummary);
    });

    const request = httpMock.expectOne(
      'http://localhost:5102/api/dashboard/summary'
    );

    expect(request.request.method).toBe('GET');
    request.flush(mockSummary);
  });
});
