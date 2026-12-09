import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CartService } from './cart.service';
import { Cart } from '../models/cart.model';

describe('CartService', () => {
  let service: CartService;
  let httpMock: HttpTestingController;

  const baseUrl = 'http://localhost:5102/api/Cart';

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

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should start with an empty cart state', () => {
    expect(service.cartSnapshot).toBeNull();
  });

  it('should GET the cart and update shared state', () => {
    service.loadCart().subscribe(cart => {
      expect(cart).toEqual(sampleCart);
    });

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush(sampleCart);

    expect(service.cartSnapshot).toEqual(sampleCart);
  });

  it('should POST an item and update shared state', () => {
    const payload = { productId: 1, quantity: 2 };

    service.addItem(payload).subscribe(cart => {
      expect(cart.totalAmount).toBe(110000);
    });

    const req = httpMock.expectOne(`${baseUrl}/items`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush(sampleCart);

    expect(service.cartSnapshot).toEqual(sampleCart);
  });

  it('should PUT an updated item quantity', () => {
    const updatedCart: Cart = {
      ...sampleCart,
      items: [{
        ...sampleCart.items[0],
        quantity: 3,
        lineTotal: 165000
      }],
      totalItems: 3,
      totalAmount: 165000
    };

    service.updateItem(10, { quantity: 3 }).subscribe(cart => {
      expect(cart.totalAmount).toBe(165000);
    });

    const req = httpMock.expectOne(`${baseUrl}/items/10`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual({ quantity: 3 });
    req.flush(updatedCart);

    expect(service.cartSnapshot).toEqual(updatedCart);
  });

  it('should DELETE an item and update shared state', () => {
    const updatedCart: Cart = {
      cartId: 1,
      items: [],
      totalItems: 0,
      totalAmount: 0
    };

    service.removeItem(10).subscribe(cart => {
      expect(cart.items.length).toBe(0);
    });

    const req = httpMock.expectOne(`${baseUrl}/items/10`);
    expect(req.request.method).toBe('DELETE');
    req.flush(updatedCart);

    expect(service.cartSnapshot).toEqual(updatedCart);
  });

  it('should clear the shared cart state', () => {
    service.loadCart().subscribe();
    httpMock.expectOne(baseUrl).flush(sampleCart);

    service.clearCartState();

    expect(service.cartSnapshot).toBeNull();
  });

  it('should emit cart updates to cart subscribers', () => {
    const emittedCarts: (Cart | null)[] = [];
    const subscription = service.cart$.subscribe(cart => {
      emittedCarts.push(cart);
    });

    service.loadCart().subscribe();
    httpMock.expectOne(baseUrl).flush(sampleCart);

    expect(emittedCarts).toEqual([null, sampleCart]);

    subscription.unsubscribe();
  });
});
