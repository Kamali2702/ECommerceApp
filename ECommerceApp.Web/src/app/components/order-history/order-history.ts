import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Order } from '../../models/order.model';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-order-history',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './order-history.html',
  styleUrl: './order-history.css'
})
export class OrderHistoryComponent implements OnInit {
  private readonly orderService = inject(OrderService);

  readonly orders = signal<Order[]>([]);
  readonly selectedOrder = signal<Order | null>(null);
  readonly isLoading = signal(false);
  readonly isLoadingDetails = signal(false);
  readonly cancellingOrderId = signal<number | null>(null);
  readonly errorMessage = signal('');
  readonly detailsError = signal('');
  readonly successMessage = signal('');

  ngOnInit(): void {
    this.loadOrders();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.orderService.getOrders().subscribe({
      next: orders => {
        this.orders.set(orders);
        this.isLoading.set(false);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to load your orders. Please try again.'
        );
        this.isLoading.set(false);
      }
    });
  }

  viewDetails(orderId: number): void {
    if (this.selectedOrder()?.orderId === orderId) {
      this.selectedOrder.set(null);
      return;
    }

    this.isLoadingDetails.set(true);
    this.detailsError.set('');
    this.selectedOrder.set(null);

    this.orderService.getOrderById(orderId).subscribe({
      next: order => {
        this.selectedOrder.set(order);
        this.isLoadingDetails.set(false);
      },
      error: error => {
        this.detailsError.set(
          error.error?.message || 'Unable to load order details.'
        );
        this.isLoadingDetails.set(false);
      }
    });
  }

  cancelOrder(orderId: number): void {
    this.cancellingOrderId.set(orderId);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.orderService.cancelOrder(orderId).subscribe({
      next: updatedOrder => {
        this.orders.update(orders =>
          orders.map(order =>
            order.orderId === orderId ? updatedOrder : order
          )
        );

        if (this.selectedOrder()?.orderId === orderId) {
          this.selectedOrder.set(updatedOrder);
        }

        this.successMessage.set(`Order #${orderId} was cancelled successfully.`);
        this.cancellingOrderId.set(null);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to cancel this order.'
        );
        this.cancellingOrderId.set(null);
      }
    });
  }

  canCancel(order: Order): boolean {
    return order.orderStatus === 'Pending' || order.orderStatus === 'Paid';
  }
}
