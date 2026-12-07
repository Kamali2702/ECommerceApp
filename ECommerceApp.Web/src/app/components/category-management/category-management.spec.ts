import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Category } from '../../models/product.model';
import { ProductService } from '../../services/product.service';
import { CategoryManagementComponent } from './category-management';

describe('CategoryManagementComponent', () => {
  const categories: Category[] = [
    { categoryId: 1, categoryName: 'Electronics', description: 'Devices' },
    { categoryId: 2, categoryName: 'Accessories', description: null }
  ];

  let mock: {
    getCategories: ReturnType<typeof vi.fn>;
    createCategory: ReturnType<typeof vi.fn>;
    updateCategory: ReturnType<typeof vi.fn>;
    deleteCategory: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    mock = {
      getCategories: vi.fn().mockReturnValue(of(categories)),
      createCategory: vi.fn(),
      updateCategory: vi.fn(),
      deleteCategory: vi.fn()
    };

    await TestBed.configureTestingModule({
      imports: [CategoryManagementComponent],
      providers: [{ provide: ProductService, useValue: mock }]
    }).compileComponents();
  });

  it('should load and display categories', async () => {
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    expect(mock.getCategories).toHaveBeenCalled();
    expect(fixture.nativeElement.textContent).toContain('Electronics');
  });

  it('should create a category', async () => {
    mock.createCategory.mockReturnValue(of({
      categoryId: 3, categoryName: 'Books', description: null
    }));
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    const component = fixture.componentInstance;
    component.categoryName = 'Books';
    component.description = 'Books and guides';
    component.saveCategory();
    expect(mock.createCategory).toHaveBeenCalledWith({
      categoryName: 'Books', description: 'Books and guides'
    });
    expect(component.successMessage()).toContain('created');
  });

  it('should load category details for editing', async () => {
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    fixture.componentInstance.editCategory(categories[0]);
    expect(fixture.componentInstance.categoryId).toBe(1);
    expect(fixture.componentInstance.categoryName).toBe('Electronics');
  });

  it('should update a category', async () => {
    mock.updateCategory.mockReturnValue(of(categories[0]));
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    const component = fixture.componentInstance;
    component.editCategory(categories[0]);
    component.categoryName = 'Updated Electronics';
    component.saveCategory();
    expect(mock.updateCategory).toHaveBeenCalledWith(1, {
      categoryName: 'Updated Electronics', description: 'Devices'
    });
  });

  it('should show validation error when category name is empty', async () => {
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    fixture.componentInstance.saveCategory();
    expect(fixture.componentInstance.errorMessage()).toContain('required');
    expect(mock.createCategory).not.toHaveBeenCalled();
  });

  it('should display an error when category loading fails', async () => {
    mock.getCategories.mockReturnValue(throwError(() => new Error('Network error')));
    const fixture = TestBed.createComponent(CategoryManagementComponent);
    await fixture.whenStable();
    expect(fixture.componentInstance.errorMessage()).toContain('Unable to load categories');
  });
});
