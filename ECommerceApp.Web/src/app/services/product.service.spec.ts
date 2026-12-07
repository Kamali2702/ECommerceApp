import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProductService } from './product.service';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;

  const baseUrl = 'http://localhost:5102/api';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should GET all products', () => {
    service.getProducts().subscribe(items => expect(items.length).toBe(1));
    const req = httpMock.expectOne(`${baseUrl}/products`);
    expect(req.request.method).toBe('GET');
    req.flush([{ productId: 1, productName: 'Laptop' }]);
  });

  it('should GET a product by id', () => {
    service.getProductById(1).subscribe(item => expect(item.productId).toBe(1));
    const req = httpMock.expectOne(`${baseUrl}/products/1`);
    expect(req.request.method).toBe('GET');
    req.flush({ productId: 1 });
  });

  it('should POST a product', () => {
    const payload = {
      categoryId: 1, productName: 'Monitor',
      description: '4K Display', price: 24500, stockQuantity: 8
    };
    service.createProduct(payload).subscribe(result => expect(result.productName).toBe('Monitor'));
    const req = httpMock.expectOne(`${baseUrl}/products`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...payload, productId: 4, categoryName: 'Electronics' });
  });

  it('should PUT an updated product', () => {
    const payload = {
      categoryId: 1, productName: 'Updated Laptop',
      description: 'Updated description', price: 60000, stockQuantity: 5
    };
    service.updateProduct(1, payload).subscribe(result =>
      expect(result.productName).toBe('Updated Laptop')
    );
    const req = httpMock.expectOne(`${baseUrl}/products/1`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...payload, productId: 1, categoryName: 'Electronics' });
  });

  it('should DELETE a product', () => {
    service.deleteProduct(1).subscribe();
    const req = httpMock.expectOne(`${baseUrl}/products/1`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('should GET all categories', () => {
    service.getCategories().subscribe(items => expect(items.length).toBe(1));
    const req = httpMock.expectOne(`${baseUrl}/categories`);
    expect(req.request.method).toBe('GET');
    req.flush([{ categoryId: 1, categoryName: 'Electronics' }]);
  });

  it('should GET a category by id', () => {
    service.getCategoryById(1).subscribe(item => expect(item.categoryId).toBe(1));
    const req = httpMock.expectOne(`${baseUrl}/categories/1`);
    expect(req.request.method).toBe('GET');
    req.flush({ categoryId: 1 });
  });

  it('should POST a category', () => {
    const payload = { categoryName: 'Books', description: 'Books and guides' };
    service.createCategory(payload).subscribe(result =>
      expect(result.categoryName).toBe('Books')
    );
    const req = httpMock.expectOne(`${baseUrl}/categories`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...payload, categoryId: 3 });
  });

  it('should PUT an updated category', () => {
    const payload = { categoryName: 'Updated Books', description: 'Updated' };
    service.updateCategory(3, payload).subscribe(result =>
      expect(result.categoryName).toBe('Updated Books')
    );
    const req = httpMock.expectOne(`${baseUrl}/categories/3`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    req.flush({ ...payload, categoryId: 3 });
  });

  it('should DELETE a category', () => {
    service.deleteCategory(3).subscribe();
    const req = httpMock.expectOne(`${baseUrl}/categories/3`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null);
  });

  it('should check backend health', () => {
    service.checkHealth().subscribe(result => {
      expect(result.status).toBe('Healthy');
      expect(result.database).toBe('Connected');
    });
    const req = httpMock.expectOne(`${baseUrl}/health`);
    expect(req.request.method).toBe('GET');
    req.flush({ status: 'Healthy', database: 'Connected' });
  });
});
