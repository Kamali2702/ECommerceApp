import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OrderService } from './order.service';
import { Order } from '../models/order.model';

describe('OrderService', () => {
  let service: OrderService;
  let httpMock: HttpTestingController;

  const baseUrl = 'http://localhost:5102/api/Orders';

  const sampleOrder: Order = {
    orderId: 1,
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

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(OrderService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should POST checkout request and return the created order', () => {
    const payload = { paymentMethod: 'CashOnDelivery' as const };

    service.checkout(payload).subscribe(order => {
      expect(order).toEqual(sampleOrder);
      expect(order.totalAmount).toBe(950);
    });

    const req = httpMock.expectOne(`${baseUrl}/checkout`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    req.flush(sampleOrder);
  });

  it('should GET all customer orders', () => {
    service.getOrders().subscribe(orders => {
      expect(orders).toEqual([sampleOrder]);
      expect(orders.length).toBe(1);
    });

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush([sampleOrder]);
  });

  it('should GET an order by ID', () => {
    service.getOrderById(1).subscribe(order => {
      expect(order).toEqual(sampleOrder);
    });

    const req = httpMock.expectOne(`${baseUrl}/1`);
    expect(req.request.method).toBe('GET');
    req.flush(sampleOrder);
  });

  it('should PATCH cancellation request and return the updated order', () => {
    const cancelledOrder: Order = {
      ...sampleOrder,
      orderStatus: 'Cancelled'
    };

    service.cancelOrder(1).subscribe(order => {
      expect(order.orderStatus).toBe('Cancelled');
    });

    const req = httpMock.expectOne(`${baseUrl}/1/cancel`);
    expect(req.request.method).toBe('PATCH');
    expect(req.request.body).toEqual({});
    req.flush(cancelledOrder);
  });

  it('should propagate checkout API errors', () => {
    let receivedStatus = 0;

    service.checkout({
      paymentMethod: 'CashOnDelivery'
    }).subscribe({
      error: error => {
        receivedStatus = error.status;
      }
    });

    const req = httpMock.expectOne(`${baseUrl}/checkout`);
    req.flush(
      { message: 'Your cart is empty.' },
      { status: 409, statusText: 'Conflict' }
    );

    expect(receivedStatus).toBe(409);
  });
});
