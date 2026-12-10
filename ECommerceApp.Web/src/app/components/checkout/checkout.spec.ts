import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { BehaviorSubject, of, tap, throwError } from 'rxjs';
import { Cart } from '../../models/cart.model';
import { Order } from '../../models/order.model';
import { CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';
import { CheckoutComponent } from './checkout';

describe('CheckoutComponent', () => {
  const sampleCart: Cart = {
    cartId: 1,
    items: [
      {
        cartItemId: 10,
        productId: 3,
        productName: 'Wireless Mouse',
        unitPrice: 950,
        quantity: 1,
        lineTotal: 950,
        availableStock: 40
      }
    ],
    totalItems: 1,
    totalAmount: 950
  };

  const sampleOrder: Order = {
    orderId: 10,
    orderDate: '2026-12-10T08:00:00Z',
    orderStatus: 'Pending',
    totalAmount: 950,
    items: [
      {
        productId: 3,
        productName: 'Wireless Mouse',
        quantity: 1,
        unitPrice: 950,
        lineTotal: 950
      }
    ],
    payment: {
      paymentMethod: 'CashOnDelivery',
      amount: 950,
      paymentStatus: 'Pending',
      transactionReference: null,
      paymentDate: null
    }
  };

  let cartSubject: BehaviorSubject<Cart | null>;

  let cartMock: {
    cart$: ReturnType<BehaviorSubject<Cart | null>['asObservable']>;
    loadCart: ReturnType<typeof vi.fn>;
    clearCartState: ReturnType<typeof vi.fn>;
  };

  let orderMock: {
    checkout: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    cartSubject = new BehaviorSubject<Cart | null>(null);

    cartMock = {
      cart$: cartSubject.asObservable(),
      loadCart: vi.fn().mockImplementation(() =>
        of(sampleCart).pipe(
          tap(cart => cartSubject.next(cart))
        )
      ),
      clearCartState: vi.fn().mockImplementation(() =>
        cartSubject.next(null)
      )
    };

    orderMock = {
      checkout: vi.fn().mockReturnValue(of(sampleOrder))
    };

    await TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [
        provideRouter([]),
        { provide: CartService, useValue: cartMock },
        { provide: OrderService, useValue: orderMock }
      ]
    }).compileComponents();
  });

  it('should create and load the cart on initialization', async () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance).toBeTruthy();
    expect(cartMock.loadCart).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Wireless Mouse');
  });

  it('should select Cash on Delivery by default', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);

    expect(
      fixture.componentInstance.checkoutForm.controls.paymentMethod.value
    ).toBe('CashOnDelivery');
  });

  it('should require a payment method', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    component.checkoutForm.controls.paymentMethod.setValue('' as never);

    expect(component.checkoutForm.invalid).toBe(true);

    component.submitCheckout();

    expect(component.checkoutForm.controls.paymentMethod.touched).toBe(true);
    expect(orderMock.checkout).not.toHaveBeenCalled();
  });

  it('should submit checkout and display order confirmation', async () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    await fixture.whenStable();

    component.submitCheckout();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(orderMock.checkout).toHaveBeenCalledWith({
      paymentMethod: 'CashOnDelivery'
    });

    expect(component.completedOrder()).toEqual(sampleOrder);
    expect(cartMock.clearCartState).toHaveBeenCalled();
    expect(component.isSubmitting()).toBe(false);
    expect(fixture.nativeElement.textContent).toContain('Order placed successfully!');
    expect(fixture.nativeElement.textContent).toContain('Wireless Mouse');
  });

  it('should display an error when checkout fails', async () => {
    orderMock.checkout.mockReturnValue(
      throwError(() => ({
        error: { message: 'Your cart is empty.' }
      }))
    );

    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    await fixture.whenStable();

    component.submitCheckout();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(component.errorMessage()).toBe('Your cart is empty.');
    expect(component.completedOrder()).toBeNull();
    expect(component.isSubmitting()).toBe(false);
    expect(cartMock.clearCartState).not.toHaveBeenCalled();
  });

  it('should display an empty-cart message', async () => {
    cartMock.loadCart.mockImplementation(() =>
      of({
        cartId: 1,
        items: [],
        totalItems: 0,
        totalAmount: 0
      }).pipe(
        tap(cart => cartSubject.next(cart))
      )
    );

    const fixture = TestBed.createComponent(CheckoutComponent);
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Your cart is empty');
    expect(orderMock.checkout).not.toHaveBeenCalled();
  });

  it('should prevent duplicate checkout submissions', async () => {
    orderMock.checkout.mockReturnValue(
      new (await import('rxjs')).Observable<Order>(() => {})
    );

    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    await fixture.whenStable();

    component.submitCheckout();
    component.submitCheckout();

    expect(orderMock.checkout).toHaveBeenCalledTimes(1);
    expect(component.isSubmitting()).toBe(true);
  });
});
