import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Product, Category } from '../../models/product.model';
import { ProductSearchRequest, PagedResponse } from '../../models/cart.model';
import { ProductService } from '../../services/product.service';
import { CartService } from '../../services/cart.service';
import { AuthService } from '../../services/auth.service';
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

  const pagedResponse = (items: Product[]): PagedResponse<Product> => ({
    items,
    totalCount: items.length,
    pageNumber: 1,
    pageSize: 8,
    totalPages: items.length > 0 ? 1 : 0
  });

  let mock: {
    searchProducts: ReturnType<typeof vi.fn>;
    getCategories: ReturnType<typeof vi.fn>;
    updateProduct: ReturnType<typeof vi.fn>;
    deleteProduct: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    mock = {
      searchProducts: vi.fn().mockImplementation(
        (request: ProductSearchRequest) => {
          const term = request.searchTerm?.toLowerCase();

          const items = term
            ? sampleProducts.filter(product =>
                product.productName.toLowerCase().includes(term) ||
                product.description.toLowerCase().includes(term)
              )
            : sampleProducts;

          return of(pagedResponse(items));
        }
      ),
      getCategories: vi.fn().mockReturnValue(of(sampleCategories)),
      updateProduct: vi.fn(),
      deleteProduct: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [ProductListComponent],
      providers: [
        { provide: ProductService, useValue: mock },
        {
          provide: CartService,
          useValue: { addItem: vi.fn().mockReturnValue(of({})) }
        },
        {
          provide: AuthService,
          useValue: { hasRole: vi.fn((role: string) => role === 'Admin') }
        }
      ]
    }).compileComponents();
  });

  it('should create and load products and categories', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    expect(mock.searchProducts).toHaveBeenCalled();
    expect(mock.getCategories).toHaveBeenCalled();
    expect(fixture.nativeElement.querySelectorAll('.product-card').length).toBe(2);
  });

  it('should filter products through the debounced search API', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    component.onSearchChange('Laptop');

    await new Promise(resolve => setTimeout(resolve, 350));
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.searchTerm()).toBe('Laptop');
    expect(mock.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({ searchTerm: 'Laptop', pageNumber: 1 })
    );
    expect(component.products().length).toBe(1);
    expect(component.products()[0].productName).toBe('Laptop');
  });

  it('should show an error when product loading fails', async () => {
    mock.searchProducts.mockReturnValue(
      throwError(() => new Error('Network error'))
    );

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
    const updatedProduct = {
      ...sampleProducts[0],
      productName: 'Updated Laptop'
    };

    mock.updateProduct.mockReturnValue(of(updatedProduct));
    mock.searchProducts
      .mockReturnValueOnce(of(pagedResponse(sampleProducts)))
      .mockReturnValueOnce(of(pagedResponse([updatedProduct])));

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

    try {
      mock.deleteProduct.mockReturnValue(of(void 0));
      mock.searchProducts
        .mockReturnValueOnce(of(pagedResponse(sampleProducts)))
        .mockReturnValueOnce(of(pagedResponse([sampleProducts[1]])));

      const fixture = TestBed.createComponent(ProductListComponent);
      await fixture.whenStable();

      fixture.componentInstance.deleteProduct(sampleProducts[0]);

      expect(mock.deleteProduct).toHaveBeenCalledWith(1);
      expect(fixture.componentInstance.products().length).toBe(1);
      expect(fixture.componentInstance.successMessage()).toContain('deleted');
    } finally {
      vi.unstubAllGlobals();
    }
  });
});
