import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import {
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';
import { Order, PaymentMethod } from '../../models/order.model';
import { SharedMessageComponent } from '../shared-message/shared-message';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    SharedMessageComponent
  ],
  templateUrl: './checkout.html',
  styleUrl: './checkout.css'
})
export class CheckoutComponent implements OnInit {
  private readonly orderService = inject(OrderService);
  readonly cartService = inject(CartService);

  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly completedOrder = signal<Order | null>(null);

  readonly checkoutForm = new FormGroup({
    paymentMethod: new FormControl<PaymentMethod>(
      'CashOnDelivery',
      {
        nonNullable: true,
        validators: [Validators.required]
      }
    )
  });

  ngOnInit(): void {
    this.cartService.loadCart().subscribe({
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to load your cart.'
        );
      }
    });
  }

  submitCheckout(): void {
    if (this.checkoutForm.invalid || this.isSubmitting()) {
      this.checkoutForm.markAllAsTouched();
      return;
    }

    this.errorMessage.set(null);
    this.isSubmitting.set(true);

    this.orderService.checkout(
      this.checkoutForm.getRawValue()
    ).subscribe({
      next: order => {
        this.completedOrder.set(order);
        this.cartService.clearCartState();
        this.isSubmitting.set(false);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Checkout failed. Please try again.'
        );
        this.isSubmitting.set(false);
      }
    });
  }
}
