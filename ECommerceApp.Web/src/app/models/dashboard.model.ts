export interface DashboardSummary {
  totalProducts: number;
  totalStockUnits: number;
  lowStockProducts: number;
  outOfStockProducts: number;
  totalInventoryValue: number;
  productsByCategory: CategoryProductCount[];
  lowStockItems: LowStockProduct[];
}

export interface CategoryProductCount {
  categoryId: number;
  categoryName: string;
  productCount: number;
}

export interface LowStockProduct {
  productId: number;
  productName: string;
  categoryName: string;
  availableStock: number;
  reorderLevel: number;
}
