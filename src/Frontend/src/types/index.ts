export interface Category {
  id: number;
  name: string;
  slug: string;
  description: string;
  icon: string;
  partsCount?: number;
}

export interface CarPart {
  id: number;
  name: string;
  partNumber: string;
  categoryId: number;
  categoryName?: string;
  manufacturer: string;
  price: number;
  stockQuantity: number;
  description: string;
  compatibility: string;
  imageUrl: string;
  rating: number;
}

export interface CartItem {
  part: CarPart;
  quantity: number;
}

export interface OrderItem {
  id: number;
  partId: number;
  partName: string;
  partNumber: string;
  quantity: number;
  unitPrice: number;
  totalPrice: number;
}

export interface Order {
  id: number;
  userId?: string;
  customerName: string;
  email: string;
  phone: string;
  shippingAddress: string;
  buyerNip?: string;
  status: string;
  shippingCost?: number;
  totalPrice: number;
  createdAt: string;
  paymentMethod: string;
  transactionId?: string;
  returnStatus: string;
  returnReason?: string;
  returnComments?: string;
  trackingNumber?: string;
  courierName?: string;
  discountCode?: string;
  discountAmount?: number;
  invoiceNumber?: string;
  items: OrderItem[];
}

export interface ProductReview {
  id: number;
  carPartId: number;
  authorName: string;
  rating: number;
  comment: string;
  createdAt: string;
}

export interface CouponValidationResult {
  valid: boolean;
  code: string;
  discountPercent: number;
  discountFixed: number;
  minOrderAmount?: number;
  discountAmount: number;
  description: string;
  message?: string;
}

export interface ShippingProfile {
  customerName: string;
  email: string;
  phone: string;
  shippingAddress: string;
  courierName?: string;
  companyNip?: string;
}

export interface InvoiceSeller {
  name: string;
  nip: string;
  regon: string;
  address: string;
  bankName: string;
  bankAccount: string;
  email: string;
  phone: string;
}

export interface InvoiceBuyer {
  name: string;
  nip?: string;
  email: string;
  phone: string;
  address: string;
}

export interface InvoiceItem {
  id: number;
  partName: string;
  partNumber: string;
  quantity: number;
  netUnitPrice: number;
  grossUnitPrice: number;
  vatRate: string;
  netTotalPrice: number;
  vatTotalPrice: number;
  grossTotalPrice: number;
}

export interface InvoiceData {
  invoiceNumber: string;
  orderId: number;
  issueDate: string;
  saleDate: string;
  paymentDueDate: string;
  paymentMethod: string;
  transactionId?: string;
  paymentStatus: string;
  seller: InvoiceSeller;
  buyer: InvoiceBuyer;
  items: InvoiceItem[];
  shippingCost?: number;
  discountCode?: string;
  discountAmount?: number;
  trackingNumber?: string;
  courierName?: string;
  summary: {
    totalNet: number;
    totalVat: number;
    totalGross: number;
    currency: string;
  };
}

export interface ReturnRequestPayload {
  orderId: number;
  reason: string;
  comments?: string;
  autoApprove?: boolean;
}

export interface Vehicle {
  id: number;
  make: string;
  model: string;
  yearFrom: number;
  yearTo: number;
}

export interface VinDecodeResult {
  valid: boolean;
  vin: string;
  wmi: string;
  vds: string;
  make: string;
  model: string;
  year: number;
  summary: string;
  message?: string;
}

export interface SampleVin {
  vin: string;
  label: string;
}

export interface PaymentPayload {
  orderId: number;
  amount: number;
  paymentMethod: 'Card' | 'Blik' | 'Transfer' | string;
  cardNumber?: string;
  cardExpiry?: string;
  cardCvv?: string;
  blikCode?: string;
}

export interface User {
  id?: number;
  username: string;
  email: string;
  fullName?: string;
  phone?: string;
  shippingAddress?: string;
  preferredCourier?: string;
  companyNip?: string;
  roles: string[];
  token: string | null;
  createdAt?: string;
}

export interface CreatePartPayload {
  name: string;
  partNumber: string;
  categoryId: number;
  manufacturer: string;
  price: number;
  stockQuantity: number;
  description: string;
  compatibility: string;
  imageUrl?: string;
}

export interface UpdatePartPayload {
  name?: string;
  partNumber?: string;
  categoryId?: number;
  manufacturer?: string;
  price?: number;
  stockQuantity?: number;
  description?: string;
  compatibility?: string;
  imageUrl?: string;
}

export interface AppNotification {
  id: number;
  title: string;
  message: string;
  type: string;
  isRead: boolean;
  createdAt: string;
  link?: string;
}

export interface NotificationsResponse {
  unreadCount: number;
  totalCount: number;
  notifications: AppNotification[];
}

export interface CouponItem {
  id: number;
  code: string;
  description: string;
  discountPercent: number;
  discountFixed: number;
  minOrderAmount: number;
  isActive: boolean;
  maxUses?: number | null;
  usedCount: number;
  expiresAt?: string;
}

export interface AdminReturnItem {
  id: number;
  orderId: number;
  customerName: string;
  customerEmail: string;
  orderTotal: number;
  reason: string;
  comments: string;
  adminNotes: string;
  status: string;
  requestedAt: string;
  resolvedAt: string;
}

export interface AdminDashboardData {
  totalRevenue: number;
  totalOrders: number;
  paidOrdersCount: number;
  averageOrderValue: number;
  totalParts: number;
  totalStockUnits: number;
  totalUsers: number;
  totalReviews: number;
  activeCouponsCount: number;
  pendingReturnsCount: number;
  lowStockCount: number;
  ordersByStatus: Record<string, number>;
  topSellingParts: {
    partId: number;
    partName: string;
    partNumber: string;
    soldQuantity: number;
    revenue: number;
  }[];
  lowStockParts: {
    id: number;
    name: string;
    partNumber: string;
    manufacturer: string;
    categoryName: string;
    price: number;
    stockQuantity: number;
  }[];
  returnRequests: AdminReturnItem[];
}
