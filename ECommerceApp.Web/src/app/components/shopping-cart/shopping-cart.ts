import { AsyncPipe, CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CartService } from '../../services/cart.service';
import { Cart } from '../../models/cart.model';
import { SharedMessageComponent } from '../shared-message/shared-message';

@Component({
  selector: 'app-shopping-cart',
  standalone: true,
  imports: [CommonModule, AsyncPipe, FormsModule, RouterLink, SharedMessageComponent],
  templateUrl: './shopping-cart.html',
  styleUrl: './shopping-cart.css'
})
export class ShoppingCartComponent implements OnInit {
  readonly cartService = inject(CartService);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.cartService.loadCart().subscribe({
      next: () => this.isLoading.set(false),
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to load your shopping cart.'
        );
        this.isLoading.set(false);
      }
    });
  }

  updateQuantity(cartItemId: number, quantity: number): void {
    if (!Number.isInteger(quantity) || quantity < 1) {
      this.errorMessage.set('Quantity must be at least 1.');
      return;
    }

    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.cartService.updateItem(cartItemId, { quantity }).subscribe({
      next: () => this.successMessage.set('Cart quantity updated.'),
      error: error => this.errorMessage.set(
        error.error?.message || 'Unable to update item quantity.'
      )
    });
  }

  removeItem(cartItemId: number): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.cartService.removeItem(cartItemId).subscribe({
      next: () => this.successMessage.set('Item removed from your cart.'),
      error: error => this.errorMessage.set(
        error.error?.message || 'Unable to remove this item.'
      )
    });
  }
}

