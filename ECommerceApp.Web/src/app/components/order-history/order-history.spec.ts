import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { Order, PaymentMethod } from '../../models/order.model';
import { OrderService } from '../../services/order.service';
import { OrderHistoryComponent } from './order-history';

describe('OrderHistoryComponent', () => {
  let orderService: {
    getOrders: ReturnType<typeof vi.fn>;
    getOrderById: ReturnType<typeof vi.fn>;
    cancelOrder: ReturnType<typeof vi.fn>;
  };

  let fixture: ReturnType<typeof TestBed.createComponent<OrderHistoryComponent>>;
  let component: OrderHistoryComponent;

  const sampleOrder: Order = {
    orderId: 10,
    orderDate: '2026-12-10T08:00:00Z',
    orderStatus: 'Pending',
    totalAmount: 1900,
    items: [
      {
        productId: 3,
        productName: 'Wireless Mouse',
        quantity: 2,
        unitPrice: 950,
        lineTotal: 1900
      }
    ],
    payment: {
      paymentMethod: 'CashOnDelivery' as PaymentMethod,
      amount: 1900,
      paymentStatus: 'Pending',
      transactionReference: null,
      paymentDate: null
    }
  };

  beforeEach(async () => {
    orderService = {
      getOrders: vi.fn().mockReturnValue(of([sampleOrder])),
      getOrderById: vi.fn().mockReturnValue(of(sampleOrder)),
      cancelOrder: vi.fn().mockReturnValue(
        of({ ...sampleOrder, orderStatus: 'Cancelled' })
      )
    };

    await TestBed.configureTestingModule({
      imports: [OrderHistoryComponent],
      providers: [
        provideRouter([]),
        { provide: OrderService, useValue: orderService }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(OrderHistoryComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the component and load customer orders', () => {
    expect(component).toBeTruthy();
    expect(orderService.getOrders).toHaveBeenCalled();
    expect(component.orders()).toEqual([sampleOrder]);
    expect(fixture.nativeElement.textContent).toContain('Order History');
    expect(fixture.nativeElement.textContent).toContain('#10');
  });

  it('should display an empty state when there are no orders', () => {
    orderService.getOrders.mockReturnValue(of([]));

    component.loadOrders();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No orders yet');
  });

  it('should load and display order details', () => {
    component.viewDetails(10);
    fixture.detectChanges();

    expect(orderService.getOrderById).toHaveBeenCalledWith(10);
    expect(component.selectedOrder()).toEqual(sampleOrder);
    expect(fixture.nativeElement.textContent).toContain('Wireless Mouse');
    expect(fixture.nativeElement.textContent).toContain('Payment Details');
  });

  it('should cancel an eligible order and update the order list', () => {
    const cancelledOrder: Order = {
      ...sampleOrder,
      orderStatus: 'Cancelled'
    };

    orderService.cancelOrder.mockReturnValue(of(cancelledOrder));

    component.cancelOrder(10);
    fixture.detectChanges();

    expect(orderService.cancelOrder).toHaveBeenCalledWith(10);
    expect(component.orders()[0].orderStatus).toBe('Cancelled');
    expect(component.successMessage()).toContain('cancelled successfully');
  });

  it('should display an error when order cancellation fails', () => {
    orderService.cancelOrder.mockReturnValue(
      throwError(() => ({
        error: { message: 'Order cannot be cancelled.' }
      }))
    );

    component.cancelOrder(10);
    fixture.detectChanges();

    expect(component.errorMessage()).toBe('Order cannot be cancelled.');
    expect(component.cancellingOrderId()).toBeNull();
  });

  it('should display an error when loading orders fails', () => {
    orderService.getOrders.mockReturnValue(
      throwError(() => ({
        error: { message: 'Unable to connect to the server.' }
      }))
    );

    component.loadOrders();
    fixture.detectChanges();

    expect(component.errorMessage()).toBe(
      'Unable to connect to the server.'
    );
    expect(component.isLoading()).toBe(false);
  });

  it('should allow cancellation only for Pending and Paid orders', () => {
    expect(component.canCancel(sampleOrder)).toBe(true);
    expect(component.canCancel({
      ...sampleOrder,
      orderStatus: 'Paid'
    })).toBe(true);
    expect(component.canCancel({
      ...sampleOrder,
      orderStatus: 'Shipped'
    })).toBe(false);
    expect(component.canCancel({
      ...sampleOrder,
      orderStatus: 'Delivered'
    })).toBe(false);
    expect(component.canCancel({
      ...sampleOrder,
      orderStatus: 'Cancelled'
    })).toBe(false);
  });
});
