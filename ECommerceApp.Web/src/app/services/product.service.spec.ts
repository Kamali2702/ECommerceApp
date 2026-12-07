import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProductService } from './product.service';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should fetch products from /api/products', () => {
    const mockProducts = [
      {
        productId: 1,
        categoryId: 1,
        categoryName: 'Electronics',
        productName: 'Laptop',
        description: 'Development Laptop',
        price: 55000,
        stockQuantity: 12,
        createdAt: '2026-12-07T00:00:00Z',
      },
    ];

    service.getProducts().subscribe((products) => {
      expect(products).toEqual(mockProducts);
    });

    const req = httpMock.expectOne('http://localhost:5102/api/products');
    expect(req.request.method).toBe('GET');
    req.flush(mockProducts);
  });

  it('should post new product to /api/products', () => {
    const payload = {
      categoryId: 1,
      productName: 'Monitor',
      description: '4K Display',
      price: 24500,
      stockQuantity: 8,
    };

    service.createProduct(payload).subscribe((created) => {
      expect(created.productName).toBe('Monitor');
    });

    const req = httpMock.expectOne('http://localhost:5102/api/products');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...payload, productId: 4, categoryName: 'Electronics', createdAt: '2026-12-07T00:00:00Z' });
  });

  it('should call /api/health to verify backend and database status', () => {
    service.checkHealth().subscribe((health) => {
      expect(health.status).toBe('Healthy');
      expect(health.database).toBe('Connected');
    });

    const req = httpMock.expectOne('http://localhost:5102/api/health');
    expect(req.request.method).toBe('GET');
    req.flush({ status: 'Healthy', database: 'Connected' });
  });
});
