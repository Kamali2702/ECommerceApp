export type PaymentMethod = 'CashOnDelivery' | 'SimulatedOnline';

export type OrderStatus =
  | 'Pending'
  | 'Paid'
  | 'Shipped'
  | 'Delivered'
  | 'Cancelled';

export type PaymentStatus =
  | 'Pending'
  | 'Successful'
  | 'Failed'
  | 'Refunded';

export interface CheckoutRequest {
  paymentMethod: PaymentMethod;
}

export interface OrderItem {
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface Payment {
  paymentMethod: PaymentMethod;
  amount: number;
  paymentStatus: PaymentStatus;
  transactionReference: string | null;
  paymentDate: string | null;
}

export interface Order {
  orderId: number;
  orderDate: string;
  orderStatus: OrderStatus;
  totalAmount: number;
  items: OrderItem[];
  payment: Payment;
}
