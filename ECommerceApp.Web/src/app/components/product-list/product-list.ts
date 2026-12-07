import { CommonModule } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Category,
  Product,
  UpdateProductRequest
} from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { SharedMessageComponent } from '../shared-message/shared-message';
import { LowStockDirective } from '../../directives/low-stock.directive';
import { StockStatusPipe } from '../../pipes/stock-status.pipe';

@Component({
  selector: 'app-product-list',
  imports: [
    CommonModule,
    FormsModule,
    SharedMessageComponent,
    LowStockDirective,
    StockStatusPipe
  ],
  templateUrl: './product-list.html',
  styleUrl: './product-list.css',
})
export class ProductListComponent implements OnInit {
  private readonly productService = inject(ProductService);

  readonly products = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly searchTerm = signal('');
  readonly selectedProduct = signal<Product | null>(null);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly editingProductId = signal<number | null>(null);

  categoryId = 0;
  productName = '';
  description = '';
  price = 0;
  stockQuantity = 0;

  readonly filteredProducts = computed(() => {
    const query = this.searchTerm().trim().toLowerCase();

    if (!query) return this.products();

    return this.products().filter(
      p =>
        p.productName.toLowerCase().includes(query) ||
        p.categoryName.toLowerCase().includes(query) ||
        p.description.toLowerCase().includes(query)
    );
  });

  ngOnInit(): void {
    this.loadProducts();
    this.loadCategories();
  }

  loadProducts(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.productService.getProducts().subscribe({
      next: items => {
        this.products.set(items);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set(
          'Unable to load products. Make sure ECommerceApp.Api is running on http://localhost:5102.'
        );
        this.isLoading.set(false);
      }
    });
  }

  loadCategories(): void {
    this.productService.getCategories().subscribe({
      next: items => this.categories.set(items),
      error: () => this.errorMessage.set('Unable to load categories.')
    });
  }

  selectProduct(product: Product): void {
    this.selectedProduct.set(product);
  }

  editProduct(product: Product): void {
    this.editingProductId.set(product.productId);
    this.categoryId = product.categoryId;
    this.productName = product.productName;
    this.description = product.description;
    this.price = product.price;
    this.stockQuantity = product.stockQuantity;
    this.successMessage.set(null);
    this.errorMessage.set(null);
  }

  updateProduct(): void {
    const id = this.editingProductId();

    if (id === null) return;

    if (
      !this.productName.trim() ||
      this.categoryId <= 0 ||
      this.price <= 0 ||
      this.stockQuantity < 0
    ) {
      this.errorMessage.set('Enter valid product details before updating.');
      return;
    }

    const payload: UpdateProductRequest = {
      categoryId: Number(this.categoryId),
      productName: this.productName.trim(),
      description: this.description.trim(),
      price: Number(this.price),
      stockQuantity: Number(this.stockQuantity)
    };

    this.isSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.productService.updateProduct(id, payload).subscribe({
      next: updated => {
        this.successMessage.set('Product updated successfully.');
        this.products.update(items =>
          items.map(item => item.productId === id ? updated : item)
        );

        if (this.selectedProduct()?.productId === id) {
          this.selectedProduct.set(updated);
        }

        this.cancelEdit();
        this.isSaving.set(false);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to update product. Check the entered details.'
        );
        this.isSaving.set(false);
      }
    });
  }

  deleteProduct(product: Product): void {
    if (!confirm(`Are you sure you want to delete "${product.productName}"?`)) {
      return;
    }

    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.productService.deleteProduct(product.productId).subscribe({
      next: () => {
        this.products.update(items =>
          items.filter(item => item.productId !== product.productId)
        );

        if (this.selectedProduct()?.productId === product.productId) {
          this.selectedProduct.set(null);
        }

        if (this.editingProductId() === product.productId) {
          this.cancelEdit();
        }

        this.successMessage.set('Product deleted successfully.');
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message ||
          'Unable to delete product. It may be associated with existing order items.'
        );
      }
    });
  }

  cancelEdit(): void {
    this.editingProductId.set(null);
    this.categoryId = 0;
    this.productName = '';
    this.description = '';
    this.price = 0;
    this.stockQuantity = 0;
  }
}
