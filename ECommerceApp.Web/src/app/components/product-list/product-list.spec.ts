import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Product } from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { ProductListComponent } from './product-list';

describe('ProductListComponent', () => {
  const sampleProducts: Product[] = [
    {
      productId: 1,
      categoryId: 1,
      categoryName: 'Electronics',
      productName: 'Laptop',
      description: 'Development Laptop',
      price: 55000,
      stockQuantity: 10,
      createdAt: '2026-12-07T00:00:00Z',
    },
    {
      productId: 2,
      categoryId: 2,
      categoryName: 'Accessories',
      productName: 'Keyboard',
      description: 'Mechanical Keyboard',
      price: 1500,
      stockQuantity: 0,
      createdAt: '2026-12-07T00:00:00Z',
    },
  ];

  let productServiceMock: { getProducts: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    productServiceMock = {
      getProducts: vi.fn().mockReturnValue(of(sampleProducts)),
    };

    await TestBed.configureTestingModule({
      imports: [ProductListComponent],
      providers: [{ provide: ProductService, useValue: productServiceMock }],
    }).compileComponents();
  });

  it('should create and load products during ngOnInit', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(productServiceMock.getProducts).toHaveBeenCalledTimes(1);
    expect(compiled.querySelectorAll('.product-card').length).toBe(2);
    expect(compiled.textContent).toContain('Laptop');
    expect(compiled.textContent).toContain('Keyboard');
  });

  it('should filter products when searchTerm changes', async () => {
    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    fixture.componentInstance.searchTerm.set('Laptop');
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelectorAll('.product-card').length).toBe(1);
    expect(compiled.textContent).toContain('Laptop');
    expect(compiled.textContent).not.toContain('Keyboard');
  });

  it('should display an error banner when API call fails', async () => {
    productServiceMock.getProducts.mockReturnValue(throwError(() => new Error('Network error')));

    const fixture = TestBed.createComponent(ProductListComponent);
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.error-banner')?.textContent).toContain('Unable to load products');
  });
});
