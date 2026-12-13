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

  it('should apply category, price and sorting filters', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    component.filterCategoryId.set(1);
    component.minPrice.set(1000);
    component.maxPrice.set(60000);
    component.sortBy.set('price');
    component.sortDirection.set('desc');

    component.applyFilters();

    expect(mock.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({
        categoryId: 1,
        minPrice: 1000,
        maxPrice: 60000,
        sortBy: 'price',
        sortDirection: 'desc',
        pageNumber: 1
      })
    );
  });

  it('should reject invalid price ranges without calling the API', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    const initialCalls = mock.searchProducts.mock.calls.length;

    component.minPrice.set(5000);
    component.maxPrice.set(1000);
    component.applyFilters();

    expect(component.errorMessage()).toBe(
      'Minimum price cannot exceed maximum price.'
    );
    expect(mock.searchProducts).toHaveBeenCalledTimes(initialCalls);
  });

  it('should reject negative prices without calling the API', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    const initialCalls = mock.searchProducts.mock.calls.length;

    component.minPrice.set(-100);
    component.applyFilters();

    expect(component.errorMessage()).toBe(
      'Prices cannot be negative or invalid.'
    );
    expect(mock.searchProducts).toHaveBeenCalledTimes(initialCalls);
  });
  it('should change sorting and reject invalid sorting values', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    const initialCalls = mock.searchProducts.mock.calls.length;

    component.changeSort('price');

    expect(component.sortBy()).toBe('price');
    expect(mock.searchProducts).toHaveBeenCalledTimes(initialCalls + 1);

    const callsAfterValidSort = mock.searchProducts.mock.calls.length;
    component.changeSort('invalid');

    expect(mock.searchProducts).toHaveBeenCalledTimes(callsAfterValidSort);
  });

  it('should navigate to valid pages and reject invalid pages', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    component.totalPages.set(3);

    component.goToPage(2);

    expect(component.pageNumber()).toBe(2);
    expect(mock.searchProducts).toHaveBeenLastCalledWith(
      expect.objectContaining({ pageNumber: 2 })
    );

    const calls = mock.searchProducts.mock.calls.length;
    component.goToPage(0);
    component.goToPage(4);
    component.goToPage(2);

    expect(mock.searchProducts).toHaveBeenCalledTimes(calls);
  });

  it('should show an error when categories fail to load', async () => {
    mock.getCategories.mockReturnValue(
      throwError(() => new Error('Category network error'))
    );

    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    expect(fixture.componentInstance.errorMessage())
      .toBe('Unable to load categories.');
  });

  it('should reject invalid product details before updating', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    component.editProduct(sampleProducts[0]);
    component.productName = '   ';
    component.updateProduct();

    expect(mock.updateProduct).not.toHaveBeenCalled();
    expect(component.errorMessage())
      .toBe('Enter valid product details before updating.');
  });

  it('should show an error when product update fails', async () => {
    mock.updateProduct.mockReturnValue(
      throwError(() => ({ error: { message: 'Update rejected' } }))
    );

    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const component = fixture.componentInstance;
    component.editProduct(sampleProducts[0]);
    component.productName = 'Updated Laptop';
    component.updateProduct();

    expect(component.errorMessage()).toBe('Update rejected');
    expect(component.isSaving()).toBe(false);
  });

  it('should not delete a product when confirmation is cancelled', async () => {
    vi.stubGlobal('confirm', () => false);

    try {
      const fixture = TestBed.createComponent(ProductListComponent);
      await fixture.whenStable();

      fixture.componentInstance.deleteProduct(sampleProducts[0]);

      expect(mock.deleteProduct).not.toHaveBeenCalled();
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('should show an error when product deletion fails', async () => {
    vi.stubGlobal('confirm', () => true);

    try {
      mock.deleteProduct.mockReturnValue(
        throwError(() => ({ error: { message: 'Delete rejected' } }))
      );

      const fixture = TestBed.createComponent(ProductListComponent);
      await fixture.whenStable();

      fixture.componentInstance.deleteProduct(sampleProducts[0]);

      expect(mock.deleteProduct).toHaveBeenCalledWith(1);
      expect(fixture.componentInstance.errorMessage())
        .toBe('Delete rejected');
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('should prevent customers from adding out-of-stock products to cart', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const auth = TestBed.inject(AuthService);
    vi.spyOn(auth, 'hasRole').mockImplementation(
      role => role === 'Customer'
    );

    const cart = TestBed.inject(CartService);
    const addItemSpy = vi.spyOn(cart, 'addItem');

    fixture.componentInstance.addToCart(sampleProducts[1]);

    expect(addItemSpy).not.toHaveBeenCalled();
  });});
