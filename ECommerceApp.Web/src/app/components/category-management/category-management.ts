import { CommonModule } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest
} from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { SharedMessageComponent } from '../shared-message/shared-message';

@Component({
  selector: 'app-category-management',
  imports: [CommonModule, FormsModule, SharedMessageComponent],
  templateUrl: './category-management.html',
  styleUrl: './category-management.css'
})
export class CategoryManagementComponent implements OnInit {
  private readonly productService = inject(ProductService);

  readonly categories = signal<Category[]>([]);
  readonly isLoading = signal(false);
  readonly isSaving = signal(false);
  readonly errorMessage = signal('');
  readonly successMessage = signal('');

  categoryId: number | null = null;
  categoryName = '';
  description = '';

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.productService.getCategories().subscribe({
      next: categories => {
        this.categories.set(categories);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Unable to load categories. Check whether the API is running.');
        this.isLoading.set(false);
      }
    });
  }

  saveCategory(): void {
    if (!this.categoryName.trim()) {
      this.errorMessage.set('Category name is required.');
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const payload: CreateCategoryRequest = {
      categoryName: this.categoryName.trim(),
      description: this.description.trim() || null
    };

    const request = this.categoryId === null
      ? this.productService.createCategory(payload)
      : this.productService.updateCategory(this.categoryId, payload as UpdateCategoryRequest);

    request.subscribe({
      next: () => {
        this.successMessage.set(
          this.categoryId === null
            ? 'Category created successfully.'
            : 'Category updated successfully.'
        );
        this.resetForm();
        this.loadCategories();
        this.isSaving.set(false);
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to save category. Check the entered details.'
        );
        this.isSaving.set(false);
      }
    });
  }

  editCategory(category: Category): void {
    this.categoryId = category.categoryId;
    this.categoryName = category.categoryName;
    this.description = category.description ?? '';
    this.successMessage.set('');
    this.errorMessage.set('');
  }

  deleteCategory(category: Category): void {
    if (!confirm(`Delete category "${category.categoryName}"?`)) {
      return;
    }

    this.productService.deleteCategory(category.categoryId).subscribe({
      next: () => {
        this.successMessage.set('Category deleted successfully.');
        this.loadCategories();
        if (this.categoryId === category.categoryId) {
          this.resetForm();
        }
      },
      error: error => {
        this.errorMessage.set(
          error.error?.message || 'Unable to delete category. It may be associated with products.'
        );
      }
    });
  }

  resetForm(): void {
    this.categoryId = null;
    this.categoryName = '';
    this.description = '';
  }
}
