import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BehaviorSubject, of, tap, throwError } from 'rxjs';
import { Cart } from '../../models/cart.model';
import { CartService } from '../../services/cart.service';
import { ShoppingCartComponent } from './shopping-cart';

describe('ShoppingCartComponent', () => {
  const sampleCart: Cart = {
    cartId: 1,
    items: [
      {
        cartItemId: 10,
        productId: 1,
        productName: 'Laptop',
        unitPrice: 55000,
        quantity: 2,
        lineTotal: 110000,
        availableStock: 10
      }
    ],
    totalItems: 2,
    totalAmount: 110000
  };

  let cartSubject: BehaviorSubject<Cart | null>;
  let mock: {
    cart$: ReturnType<BehaviorSubject<Cart | null>['asObservable']>;
    loadCart: ReturnType<typeof vi.fn>;
    updateItem: ReturnType<typeof vi.fn>;
    removeItem: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    cartSubject = new BehaviorSubject<Cart | null>(null);

    mock = {
      cart$: cartSubject.asObservable(),
      loadCart: vi.fn().mockImplementation(() =>
        of(sampleCart).pipe(tap(cart => cartSubject.next(cart)))
      ),
      updateItem: vi.fn().mockImplementation(() =>
        of(sampleCart).pipe(tap(cart => cartSubject.next(cart)))
      ),
      removeItem: vi.fn().mockImplementation(() => {
        const emptyCart: Cart = {
          cartId: 1,
          items: [],
          totalItems: 0,
          totalAmount: 0
        };
        return of(emptyCart).pipe(tap(cart => cartSubject.next(cart)));
      })
    };

    await TestBed.configureTestingModule({
      imports: [ShoppingCartComponent],
      providers: [
        provideRouter([]),
        { provide: CartService, useValue: mock }
      ]
    }).compileComponents();
  });

  it('should create and load the cart on initialization', async () => {
    const fixture = TestBed.createComponent(ShoppingCartComponent);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance).toBeTruthy();
    expect(mock.loadCart).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Laptop');
  });

  it('should display cart items and order summary', async () => {
    const fixture = TestBed.createComponent(ShoppingCartComponent);
    await fixture.whenStable();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelectorAll('.cart-item').length).toBe(1);
    expect(element.textContent).toContain('Laptop');
    expect(element.textContent).toContain('Order Summary');
    expect(element.textContent).toContain('110,000.00');
  });

  it('should display an empty-cart message when the cart has no items', async () => {
    mock.loadCart.mockImplementation(() =>
      of({ cartId: 1, items: [], totalItems: 0, totalAmount: 0 })
        .pipe(tap(cart => cartSubject.next(cart)))
    );

    const fixture = TestBed.createComponent(ShoppingCartComponent);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Your cart is empty');
    expect(fixture.nativeElement.querySelector('a[routerLink="/products"]')).toBeTruthy();
  });

  it('should reject invalid quantities without calling the service', () => {
    const fixture = TestBed.createComponent(ShoppingCartComponent);
    const component = fixture.componentInstance;

    component.updateQuantity(10, 0);

    expect(mock.updateItem).not.toHaveBeenCalled();
    expect(component.errorMessage()).toBe('Quantity must be at least 1.');
  });

  it('should update quantity and show a success message', async () => {
    const fixture = TestBed.createComponent(ShoppingCartComponent);
    const component = fixture.componentInstance;

    component.updateQuantity(10, 3);
    await fixture.whenStable();

    expect(mock.updateItem).toHaveBeenCalledWith(10, { quantity: 3 });
    expect(component.successMessage()).toBe('Cart quantity updated.');
  });

  it('should remove an item and show a success message', async () => {
    const fixture = TestBed.createComponent(ShoppingCartComponent);
    const component = fixture.componentInstance;

    await fixture.whenStable();
    fixture.detectChanges();

    component.removeItem(10);
    await fixture.whenStable();

    expect(mock.removeItem).toHaveBeenCalledWith(10);
    expect(component.successMessage()).toBe('Item removed from your cart.');
    expect(cartSubject.value?.items.length).toBe(0);
  });

  it('should display an error when cart loading fails', async () => {
    mock.loadCart.mockReturnValue(
      throwError(() => ({
        error: { message: 'Cart could not be loaded.' }
      }))
    );

    const fixture = TestBed.createComponent(ShoppingCartComponent);
    await fixture.whenStable();

    expect(fixture.componentInstance.errorMessage())
      .toBe('Cart could not be loaded.');
    expect(fixture.componentInstance.isLoading()).toBe(false);
  });
});
