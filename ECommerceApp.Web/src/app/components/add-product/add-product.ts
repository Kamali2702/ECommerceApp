import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Category } from '../../models/product.model';
import { ProductService } from '../../services/product.service';

@Component({
  selector: 'app-add-product',
  imports: [CommonModule, FormsModule],
  templateUrl: './add-product.html',
  styleUrl: './add-product.css',
})
export class AddProductComponent implements OnInit {
  private readonly productService = inject(ProductService);
  private readonly router = inject(Router);

  readonly categories = signal<Category[]>([]);
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal<string | null>(null);

  categoryId = 1;
  productName = '';
  description = '';
  price = 1000;
  stockQuantity = 10;

  ngOnInit(): void {
    this.productService.getCategories().subscribe({
      next: (items) => {
        this.categories.set(items);
        if (items.length > 0) {
          this.categoryId = items[0].categoryId;
        }
      },
      error: () => {
        this.errorMessage.set('Could not load categories from the API.');
      },
    });
  }

  submitProduct(): void {
    if (!this.productName.trim() || this.price <= 0 || this.stockQuantity < 0) {
      this.errorMessage.set('Please enter a valid product name, positive price, and non-negative stock.');
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    this.productService
      .createProduct({
        categoryId: Number(this.categoryId),
        productName: this.productName.trim(),
        description: this.description.trim(),
        price: Number(this.price),
        stockQuantity: Number(this.stockQuantity),
      })
      .subscribe({
        next: () => {
          this.isSubmitting.set(false);
          this.router.navigate(['/products']);
        },
        error: () => {
          this.errorMessage.set('Failed to save product. Verify the API and SQL Server are running.');
          this.isSubmitting.set(false);
        },
      });
  }
}
