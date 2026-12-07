import { CategoryManagementComponent } from './components/category-management/category-management';
import { Routes } from '@angular/router';
import { AddProductComponent } from './components/add-product/add-product';
import { ProductListComponent } from './components/product-list/product-list';
import { SystemStatusComponent } from './components/system-status/system-status';

export const routes: Routes = [
  { path: '', redirectTo: 'products', pathMatch: 'full' },
  { path: 'categories', component: CategoryManagementComponent },
  { path: 'products', component: ProductListComponent },
  { path: 'products/new', component: AddProductComponent },
  { path: 'status', component: SystemStatusComponent },
  { path: '**', redirectTo: 'products' },
];

