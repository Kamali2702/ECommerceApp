import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { roleGuard } from './guards/role.guard';

export const routes: Routes = [
  {
    path: '',
    redirectTo: 'login',
    pathMatch: 'full'
  },
  {
    path: 'login',
    loadComponent: () =>
      import('./components/login/login').then(m => m.Login)
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./components/register/register').then(m => m.Register)
  },
  {
    path: 'admin-dashboard',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () =>
      import('./components/admin-dashboard/admin-dashboard')
        .then(m => m.AdminDashboard)
  },
  {
    path: 'customer-dashboard',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
    loadComponent: () =>
      import('./components/customer-dashboard/customer-dashboard')
        .then(m => m.CustomerDashboard)
  },
  {
    path: 'products/new',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () =>
      import('./components/add-product/add-product')
        .then(m => m.AddProductComponent)
  },
  {
    path: 'categories',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () =>
      import('./components/category-management/category-management')
        .then(m => m.CategoryManagementComponent)
  },  {
    path: 'inventory',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Admin'] },
    loadComponent: () =>
      import('./components/inventory-management/inventory-management')
        .then(m => m.InventoryManagementComponent)
  },
  {
    path: 'cart',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
    loadComponent: () =>
      import('./components/shopping-cart/shopping-cart')
        .then(m => m.ShoppingCartComponent)
  },
  {
    path: 'checkout',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
    loadComponent: () =>
      import('./components/checkout/checkout')
        .then(m => m.CheckoutComponent)
  },
  {
    path: 'orders',
    canActivate: [authGuard, roleGuard],
    data: { roles: ['Customer'] },
    loadComponent: () =>
      import('./components/order-history/order-history')
        .then(m => m.OrderHistoryComponent)
  },
  {
    path: 'products',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/product-list/product-list')
        .then(m => m.ProductListComponent)
  },
  {
    path: 'status',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/system-status/system-status')
        .then(m => m.SystemStatusComponent)
  },
  {
    path: 'forbidden',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./components/forbidden/forbidden')
        .then(m => m.Forbidden)
  },
  {
    path: '**',
    redirectTo: 'login'
  }
];
