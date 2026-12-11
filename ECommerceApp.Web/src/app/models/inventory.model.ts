export interface InventoryItem {
  productId: number;
  productName: string;
  categoryName: string;
  price: number;
  availableStock: number;
  reorderLevel: number;
  isLowStock: boolean;
  lastUpdatedAt: string;
}

export interface AdjustStockRequest {
  adjustmentType: 'Increase' | 'Decrease';
  quantity: number;
  reason: string;
}
