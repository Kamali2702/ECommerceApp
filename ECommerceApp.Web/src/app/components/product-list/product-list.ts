import { CommonModule } from '@angular/common';
import {
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import {
  debounceTime,
  distinctUntilChanged,
  Subject
} from 'rxjs';

import {
  Category,
  Product,
  UpdateProductRequest
} from '../../models/product.model';
import { ProductSearchRequest } from '../../models/cart.model';
import { ProductService } from '../../services/product.service';
import { CartService } from '../../services/cart.service';
import { AuthService } from '../../services/auth.service';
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
  private readonly cartService = inject(CartService);
  private readonly authService = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  private readonly searchChanges = new Subject<string>();

  readonly products = signal<Product[]>([]);
  readonly categories = signal<Category[]>([]);
  readonly searchTerm = signal('');
  readonly selectedProduct = signal<Product | null>(null);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);
  readonly editingProductId = signal<number | null>(null);

  readonly filterCategoryId = signal(0);
  readonly minPrice = signal<number | null>(null);
  readonly maxPrice = signal<number | null>(null);
  readonly sortBy = signal<'name' | 'price' | 'newest'>('name');
  readonly sortDirection = signal<'asc' | 'desc'>('asc');
  readonly pageNumber = signal(1);
  readonly pageSize = 8;
  readonly totalCount = signal(0);
  readonly totalPages = signal(0);

  readonly filteredProducts = computed(() => this.products());
  readonly isAdmin = computed(() => this.authService.hasRole('Admin'));
  readonly isCustomer = computed(() => this.authService.hasRole('Customer'));

  categoryId = 0;
  productName = '';
  description = '';
  price = 0;
  stockQuantity = 0;

  ngOnInit(): void {
    this.searchChanges.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(() => {
      this.pageNumber.set(1);
      this.loadProducts();
    });

    this.loadProducts();
    this.loadCategories();
  }

  onSearchChange(value: string): void {
    this.searchTerm.set(value);
    this.searchChanges.next(value);
  }

  loadProducts(): void {
    const request: ProductSearchRequest = {
      searchTerm: this.searchTerm().trim() || undefined,
      categoryId: this.filterCategoryId() || undefined,
      minPrice: this.minPrice() ?? undefined,
      maxPrice: this.maxPrice() ?? undefined,
      sortBy: this.sortBy(),
      sortDirection: this.sortDirection(),
      pageNumber: this.pageNumber(),
      pageSize: this.pageSize
    };

    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.productService.searchProducts(request).subscribe({
      next: response => {
        this.products.set(response.items);
        this.totalCount.set(response.totalCount);
        this.totalPages.set(response.totalPages);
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

  applyFilters(): void {
    const min = this.minPrice();
    const max = this.maxPrice();

    if ((min !== null && (!Number.isFinite(min) || min < 0)) ||
        (max !== null && (!Number.isFinite(max) || max < 0))) {
      this.errorMessage.set('Prices cannot be negative or invalid.');
      return;
    }

    if (min !== null && max !== null && min > max) {
      this.errorMessage.set('Minimum price cannot exceed maximum price.');
      return;
    }

    this.pageNumber.set(1);
    this.loadProducts();
  }

  changeSort(value: string): void {
    if (value === 'name' || value === 'price' || value === 'newest') {
      this.sortBy.set(value);
      this.applyFilters();
    }
  }

  changeSortDirection(value: string): void {
    if (value === 'asc' || value === 'desc') {
      this.sortDirection.set(value);
      this.applyFilters();
    }
  }

  goToPage(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.pageNumber()) {
      return;
    }

    this.pageNumber.set(page);
    this.loadProducts();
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

  addToCart(product: Product): void {
    if (!this.isCustomer() || product.stockQuantity <= 0) {
      return;
    }

    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.cartService.addItem({
      productId: product.productId,
      quantity: 1
    }).subscribe({
      next: () => {
        this.successMessage.set(`${product.productName} added to your cart.`);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to add this product to your cart.'
        );
      }
    });
  }

  editProduct(product: Product): void {
    if (!this.isAdmin()) return;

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

    if (id === null || !this.isAdmin()) return;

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
        this.loadProducts();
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
    if (!this.isAdmin()) return;

    if (!confirm(`Are you sure you want to delete "${product.productName}"?`)) {
      return;
    }

    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.productService.deleteProduct(product.productId).subscribe({
      next: () => {
        if (this.selectedProduct()?.productId === product.productId) {
          this.selectedProduct.set(null);
        }

        if (this.editingProductId() === product.productId) {
          this.cancelEdit();
        }

        this.successMessage.set('Product deleted successfully.');
        this.loadProducts();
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
