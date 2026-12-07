import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Product, Category } from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { ProductListComponent } from './product-list';

describe('ProductListComponent', () => {
  const sampleProducts: Product[] = [
    {
      productId: 1, categoryId: 1, categoryName: 'Electronics',
      productName: 'Laptop', description: 'Development Laptop',
      price: 55000, stockQuantity: 10, createdAt: '2026-12-07T00:00:00Z'
    },
    {
      productId: 2, categoryId: 2, categoryName: 'Accessories',
      productName: 'Keyboard', description: 'Mechanical Keyboard',
      price: 1500, stockQuantity: 0, createdAt: '2026-12-07T00:00:00Z'
    }
  ];

  const sampleCategories: Category[] = [
    { categoryId: 1, categoryName: 'Electronics', description: null },
    { categoryId: 2, categoryName: 'Accessories', description: null }
  ];

  let mock: {
    getProducts: ReturnType<typeof vi.fn>;
    getCategories: ReturnType<typeof vi.fn>;
    updateProduct: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    mock = {
      getProducts: vi.fn().mockReturnValue(of(sampleProducts)),
      getCategories: vi.fn().mockReturnValue(of(sampleCategories)),
      updateProduct: vi.fn(),
      deleteProduct: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [ProductListComponent],
      providers: [{ provide: ProductService, useValue: mock }]
    }).compileComponents();
  });

  it('should create and load products and categories', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    expect(mock.getProducts).toHaveBeenCalled();
    expect(mock.getCategories).toHaveBeenCalled();
    expect(fixture.nativeElement.querySelectorAll('.product-card').length).toBe(2);
  });

  it('should filter products by search term', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    fixture.componentInstance.searchTerm.set('Laptop');
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelectorAll('.product-card').length).toBe(1);
  });

  it('should show an error when product loading fails', async () => {
    mock.getProducts.mockReturnValue(throwError(() => new Error('Network error')));
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('.error-banner')).toBeTruthy();
  });

  it('should populate the edit form for a selected product', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    fixture.componentInstance.editProduct(sampleProducts[0]);
    expect(fixture.componentInstance.editingProductId()).toBe(1);
    expect(fixture.componentInstance.productName).toBe('Laptop');
  });

  it('should update a product successfully', async () => {
    mock.updateProduct.mockReturnValue(of({
      ...sampleProducts[0], productName: 'Updated Laptop'
    }));
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    const component = fixture.componentInstance;
    component.editProduct(sampleProducts[0]);
    component.productName = 'Updated Laptop';
    component.updateProduct();
    expect(mock.updateProduct).toHaveBeenCalled();
    expect(component.products()[0].productName).toBe('Updated Laptop');
    expect(component.successMessage()).toContain('updated');
  });

  it('should delete a product successfully', async () => {
    vi.stubGlobal('confirm', () => true);
    mock.deleteProduct.mockReturnValue(of(void 0));
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();
    fixture.componentInstance.deleteProduct(sampleProducts[0]);
    expect(mock.deleteProduct).toHaveBeenCalledWith(1);
    expect(fixture.componentInstance.products().length).toBe(1);
    vi.unstubAllGlobals();
  });
});
