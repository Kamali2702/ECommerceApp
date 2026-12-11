import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  AdjustStockRequest,
  InventoryItem,
} from '../../models/inventory.model';
import { InventoryService } from '../../services/inventory.service';
import { SharedMessageComponent } from '../shared-message/shared-message';

@Component({
  selector: 'app-inventory-management',
  standalone: true,
  imports: [CommonModule, FormsModule, SharedMessageComponent],
  templateUrl: './inventory-management.html',
  styleUrl: './inventory-management.css',
})
export class InventoryManagementComponent implements OnInit {
  private readonly inventoryService = inject(InventoryService);

  readonly inventory = signal<InventoryItem[]>([]);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');
  readonly selectedProduct = signal<InventoryItem | null>(null);

  readonly lowStockCount = computed(
    () => this.inventory().filter(item => item.isLowStock).length
  );

  adjustmentType: 'Increase' | 'Decrease' = 'Increase';
  quantity = 1;
  reason = '';

  ngOnInit(): void {
    this.loadInventory();
  }

  loadInventory(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.inventoryService.getInventory().subscribe({
      next: items => {
        this.inventory.set(items);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(
          'Unable to load inventory. Check whether the API is running and you have Admin access.'
        );
        this.isLoading.set(false);
      },
    });
  }

  openAdjustment(item: InventoryItem): void {
    this.selectedProduct.set(item);
    this.adjustmentType = 'Increase';
    this.quantity = 1;
    this.reason = '';
    this.errorMessage.set('');
    this.successMessage.set('');
  }

  cancelAdjustment(): void {
    this.selectedProduct.set(null);
    this.quantity = 1;
    this.reason = '';
    this.adjustmentType = 'Increase';
  }

  saveAdjustment(): void {
    const product = this.selectedProduct();
    const trimmedReason = this.reason.trim();

    if (!product) {
      this.errorMessage.set('Select a product before adjusting stock.');
      return;
    }

    if (!Number.isInteger(this.quantity) || this.quantity < 1) {
      this.errorMessage.set('Quantity must be a positive whole number.');
      return;
    }

    if (trimmedReason.length < 3 || trimmedReason.length > 250) {
      this.errorMessage.set(
        'Reason must contain between 3 and 250 characters.'
      );
      return;
    }

    if (
      this.adjustmentType === 'Decrease' &&
      this.quantity > product.availableStock
    ) {
      this.errorMessage.set(
        'Decrease quantity cannot exceed the available stock.'
      );
      return;
    }

    const request: AdjustStockRequest = {
      adjustmentType: this.adjustmentType,
      quantity: this.quantity,
      reason: trimmedReason,
    };

    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    this.inventoryService.adjustStock(product.productId, request).subscribe({
      next: updatedItem => {
        this.successMessage.set(
          `Stock updated successfully for ${updatedItem.productName}. Available stock: ${updatedItem.availableStock}.`
        );

        this.cancelAdjustment();
        this.isSaving.set(false);
        this.loadInventory();
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message ||
          error.error?.title ||
          'Unable to adjust stock. Please check the quantity and try again.'
        );
        this.isSaving.set(false);
      },
    });
  }
}
