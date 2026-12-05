import type {
  Category,
  CarPart,
  Order,
  ReturnRequestPayload,
  PaymentPayload,
  ProductReview,
  CouponValidationResult,
  InvoiceData,
  CreatePartPayload,
  UpdatePartPayload,
  AppNotification,
  NotificationsResponse,
  VinDecodeResult,
  SampleVin,
  AdminDashboardData,
  CouponItem,
  User
} from '@/types';
import i18n from '@/plugins/i18n';

class ApiService {
  private getBaseUrl(): string {
    return '';
  }

  private getHeaders(): HeadersInit {
    const headers: Record<string, string> = {
      'Content-Type': 'application/json'
    };
    const token = localStorage.getItem('carpart_token');
    if (token) {
      headers['Authorization'] = `Bearer ${token}`;
    }
    return headers;
  }

  // --- AUTH & PROFILE ---
  async authLogin(username: string, password: string): Promise<{ token: string; user: Omit<User, 'token'> }> {
    const res = await fetch(`${this.getBaseUrl()}/api/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.invalidCredentials') }));
      throw new Error(err.message || i18n.global.t('errors.invalidCredentials'));
    }
    return await res.json();
  }

  async authRegister(payload: {
    username: string;
    email: string;
    password: string;
    fullName?: string;
    phone?: string;
    shippingAddress?: string;
  }): Promise<{ token: string; user: Omit<User, 'token'> }> {
    const res = await fetch(`${this.getBaseUrl()}/api/auth/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.registerError') }));
      throw new Error(err.message || i18n.global.t('errors.registerError'));
    }
    return await res.json();
  }

  async getProfile(): Promise<Omit<User, 'token'>> {
    const res = await fetch(`${this.getBaseUrl()}/api/auth/profile`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.profileLoadError'));
    return await res.json();
  }

  async updateProfile(payload: {
    fullName: string;
    email: string;
    phone?: string;
    shippingAddress?: string;
    preferredCourier?: string;
    companyNip?: string;
  }): Promise<Omit<User, 'token'>> {
    const res = await fetch(`${this.getBaseUrl()}/api/auth/profile`, {
      method: 'PUT',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.profileSaveError') }));
      throw new Error(err.message || i18n.global.t('errors.profileSaveError'));
    }
    return await res.json();
  }

  async changePassword(currentPassword: string, newPassword: string): Promise<{ success: boolean; message: string }> {
    const res = await fetch(`${this.getBaseUrl()}/api/auth/password`, {
      method: 'PUT',
      headers: this.getHeaders(),
      body: JSON.stringify({ currentPassword, newPassword })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.passwordChangeError') }));
      throw new Error(err.message || i18n.global.t('errors.passwordChangeError'));
    }
    return await res.json();
  }

  // --- CATALOG & VEHICLES ---
  async getCategories(): Promise<Category[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/categories`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.categoriesLoadError'));
    return await res.json();
  }

  async getParts(params?: {
    categoryId?: number;
    search?: string;
    minPrice?: number;
    maxPrice?: number;
    inStockOnly?: boolean;
    carMake?: string;
    carModel?: string;
    carYear?: number;
    sortBy?: string;
  }): Promise<{ parts: CarPart[]; totalCount: number }> {
    const query = new URLSearchParams();
    if (params?.categoryId) query.append('categoryId', params.categoryId.toString());
    if (params?.search) query.append('search', params.search);
    if (params?.minPrice && params.minPrice > 0) query.append('minPrice', params.minPrice.toString());
    if (params?.maxPrice && params.maxPrice > 0) query.append('maxPrice', params.maxPrice.toString());
    if (params?.inStockOnly) query.append('inStockOnly', 'true');
    if (params?.carMake) query.append('carMake', params.carMake);
    if (params?.carModel) query.append('carModel', params.carModel);
    if (params?.carYear) query.append('carYear', params.carYear.toString());
    if (params?.sortBy) query.append('sortBy', params.sortBy);

    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts?${query.toString()}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.catalogLoadError'));
    return await res.json();
  }

  async getVehicleMakes(): Promise<string[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/vehicle/makes`, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async getVehicleModels(make: string): Promise<string[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/vehicle/models?make=${encodeURIComponent(make)}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async getVehicleYears(make: string, model?: string): Promise<number[]> {
    let url = `${this.getBaseUrl()}/api/vehicle/years?make=${encodeURIComponent(make)}`;
    if (model) url += `&model=${encodeURIComponent(model)}`;
    const res = await fetch(url, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async decodeVin(vin: string): Promise<VinDecodeResult> {
    const res = await fetch(`${this.getBaseUrl()}/api/vehicle/vin/${encodeURIComponent(vin.trim())}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.vinDecodeError') }));
      throw new Error(err.message || i18n.global.t('errors.vinDecodeError'));
    }
    return await res.json();
  }

  async getSampleVins(): Promise<SampleVin[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/vehicle/sample-vins`, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async getPartById(id: number): Promise<CarPart> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts/${id}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.partLoadError', { id }));
    return await res.json();
  }

  // --- WISHLIST ---
  async getWishlist(): Promise<CarPart[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/wishlist`, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async addToWishlist(partId: number): Promise<CarPart> {
    const res = await fetch(`${this.getBaseUrl()}/api/wishlist/${partId}`, {
      method: 'POST',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.wishlistError'));
    return await res.json();
  }

  async removeFromWishlist(partId: number): Promise<{ success: boolean }> {
    const res = await fetch(`${this.getBaseUrl()}/api/wishlist/${partId}`, {
      method: 'DELETE',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.wishlistError'));
    return await res.json();
  }

  async syncWishlist(partIds: number[]): Promise<CarPart[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/wishlist/sync`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify({ partIds })
    });
    if (!res.ok) return [];
    return await res.json();
  }

  // --- ORDERS, PAYMENTS & RETURNS ---
  async createOrder(payload: {
    customerName: string;
    email: string;
    phone: string;
    shippingAddress: string;
    paymentMethod: string;
    courierName?: string;
    discountCode?: string;
    deferPayment?: boolean;
    buyerNip?: string;
    items: { partId: number; quantity: number }[];
  }): Promise<Order> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.orderCreateError') }));
      throw new Error(err.message || i18n.global.t('errors.orderCreateError'));
    }
    return await res.json();
  }

  async getOrders(userId?: string): Promise<Order[]> {
    const query = userId ? `?userId=${encodeURIComponent(userId)}` : '';
    const res = await fetch(`${this.getBaseUrl()}/api/orders${query}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.ordersFetchError'));
    return await res.json();
  }

  async requestReturn(payload: ReturnRequestPayload): Promise<{
    success: boolean;
    message: string;
    orderId: number;
    newStatus: string;
    returnStatus?: string;
  }> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders/return`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.returnRequestError') }));
      throw new Error(err.message || i18n.global.t('errors.returnRequestError'));
    }
    return await res.json();
  }

  async resolveReturn(orderId: number, approved: boolean, adminNotes?: string): Promise<Order> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders/${orderId}/return-decision`, {
      method: 'PUT',
      headers: this.getHeaders(),
      body: JSON.stringify({ approved, adminNotes })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.returnResolveError') }));
      throw new Error(err.message || i18n.global.t('errors.returnResolveError'));
    }
    return await res.json();
  }

  async processPayment(payload: PaymentPayload): Promise<{
    success: boolean;
    transactionId: string;
    trackingNumber?: string;
    message: string;
  }> {
    const res = await fetch(`${this.getBaseUrl()}/api/payment/process`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.paymentError') }));
      throw new Error(err.message || i18n.global.t('errors.paymentError'));
    }
    return await res.json();
  }

  async seedDatabase(reset = true): Promise<{
    success: boolean;
    message: string;
    categoriesCount: number;
    partsCount: number;
    ordersCount: number;
    returnsCount: number;
  }> {
    const res = await fetch(`${this.getBaseUrl()}/api/seed?reset=${reset}`, {
      method: 'POST',
      headers: this.getHeaders()
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.seedError') }));
      throw new Error(err.message || i18n.global.t('errors.seedError'));
    }
    return await res.json();
  }

  async getSeedStatus(): Promise<{
    isSeeded: boolean;
    categoriesCount: number;
    partsCount: number;
    ordersCount: number;
    returnsCount: number;
  }> {
    const res = await fetch(`${this.getBaseUrl()}/api/seed/status`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.seedStatusError'));
    return await res.json();
  }

  async getPartReviews(partId: number): Promise<ProductReview[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts/${partId}/reviews`, {
      headers: this.getHeaders()
    });
    if (!res.ok) return [];
    return await res.json();
  }

  async addPartReview(partId: number, authorName: string, rating: number, comment: string): Promise<any> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts/${partId}/reviews`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify({ authorName, rating, comment })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.reviewAddError') }));
      throw new Error(err.message || i18n.global.t('errors.reviewAddError'));
    }
    return await res.json();
  }

  async validateCoupon(code: string, amount: number): Promise<CouponValidationResult> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders/coupons/validate`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify({ code, amount })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.invalidCoupon') }));
      throw new Error(err.message || i18n.global.t('errors.invalidCoupon'));
    }
    return await res.json();
  }

  async getOrderInvoice(orderId: number): Promise<InvoiceData> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders/${orderId}/invoice`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.invoiceFetchError'));
    return await res.json();
  }

  async updateOrderStatus(
    orderId: number,
    status: string,
    trackingNumber?: string,
    courierName?: string
  ): Promise<Order> {
    const res = await fetch(`${this.getBaseUrl()}/api/orders/${orderId}/status`, {
      method: 'PUT',
      headers: this.getHeaders(),
      body: JSON.stringify({ status, trackingNumber, courierName })
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.orderStatusError') }));
      throw new Error(err.message || i18n.global.t('errors.orderStatusError'));
    }
    return await res.json();
  }

  async createPart(payload: CreatePartPayload): Promise<CarPart> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.partCreateError') }));
      throw new Error(err.message || i18n.global.t('errors.partCreateError'));
    }
    return await res.json();
  }

  async updatePart(id: number, payload: UpdatePartPayload): Promise<CarPart> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts/${id}`, {
      method: 'PUT',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.partUpdateError') }));
      throw new Error(err.message || i18n.global.t('errors.partUpdateError'));
    }
    return await res.json();
  }

  async deletePart(id: number): Promise<{ success: boolean; message: string }> {
    const res = await fetch(`${this.getBaseUrl()}/api/catalog/parts/${id}`, {
      method: 'DELETE',
      headers: this.getHeaders()
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.partDeleteError') }));
      throw new Error(err.message || i18n.global.t('errors.partDeleteError'));
    }
    return await res.json();
  }

  // --- NOTIFICATIONS ---
  async getNotifications(unreadOnly = false): Promise<NotificationsResponse> {
    const query = unreadOnly ? '?unreadOnly=true' : '';
    const res = await fetch(`${this.getBaseUrl()}/api/notifications${query}`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.notificationsLoadError'));
    return await res.json();
  }

  async markNotificationAsRead(id: number): Promise<{ success: boolean; unreadCount: number }> {
    const res = await fetch(`${this.getBaseUrl()}/api/notifications/${id}/read`, {
      method: 'PUT',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.notificationsMarkError'));
    return await res.json();
  }

  async markAllNotificationsAsRead(): Promise<{ success: boolean; updatedCount: number; unreadCount: number }> {
    const res = await fetch(`${this.getBaseUrl()}/api/notifications/read-all`, {
      method: 'PUT',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.notificationsMarkError'));
    return await res.json();
  }

  async createNotification(payload: { title: string; message: string; type?: string; link?: string }): Promise<AppNotification> {
    const res = await fetch(`${this.getBaseUrl()}/api/notifications`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.notificationCreateError') }));
      throw new Error(err.message || i18n.global.t('errors.notificationCreateError'));
    }
    return await res.json();
  }

  async deleteNotification(id: number): Promise<{ success: boolean; unreadCount: number }> {
    const res = await fetch(`${this.getBaseUrl()}/api/notifications/${id}`, {
      method: 'DELETE',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.notificationDeleteError'));
    return await res.json();
  }

  // --- ADMIN DASHBOARD & COUPONS ---
  async getAdminDashboard(): Promise<AdminDashboardData> {
    const res = await fetch(`${this.getBaseUrl()}/api/admin/dashboard`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.dashboardLoadError'));
    return await res.json();
  }

  async getAdminCoupons(): Promise<CouponItem[]> {
    const res = await fetch(`${this.getBaseUrl()}/api/admin/coupons`, {
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.couponsLoadError'));
    return await res.json();
  }

  async createAdminCoupon(payload: {
    code: string;
    description: string;
    discountPercent?: number;
    discountFixed?: number;
    minOrderAmount?: number;
    maxUses?: number | null;
  }): Promise<CouponItem> {
    const res = await fetch(`${this.getBaseUrl()}/api/admin/coupons`, {
      method: 'POST',
      headers: this.getHeaders(),
      body: JSON.stringify(payload)
    });
    if (!res.ok) {
      const err = await res.json().catch(() => ({ message: i18n.global.t('errors.couponCreateError') }));
      throw new Error(err.message || i18n.global.t('errors.couponCreateError'));
    }
    return await res.json();
  }

  async toggleAdminCoupon(id: number): Promise<{ id: number; code: string; isActive: boolean }> {
    const res = await fetch(`${this.getBaseUrl()}/api/admin/coupons/${id}/toggle`, {
      method: 'PUT',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.couponUpdateError'));
    return await res.json();
  }

  async deleteAdminCoupon(id: number): Promise<{ success: boolean }> {
    const res = await fetch(`${this.getBaseUrl()}/api/admin/coupons/${id}`, {
      method: 'DELETE',
      headers: this.getHeaders()
    });
    if (!res.ok) throw new Error(i18n.global.t('errors.couponDeleteError'));
    return await res.json();
  }
}

export const api = new ApiService();
