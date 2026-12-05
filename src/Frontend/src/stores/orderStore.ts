import { defineStore } from 'pinia';
import { api } from '@/services/api';
import type { Order, ReturnRequestPayload, PaymentPayload } from '@/types';
import { useCartStore } from './cartStore';
import i18n from '@/plugins/i18n';

export const useOrderStore = defineStore('orders', {
  state: () => ({
    orders: [] as Order[],
    loading: false,
    error: null as string | null,
    lastCreatedOrder: null as Order | null
  }),

  actions: {
    async fetchOrders(userId?: string) {
      this.loading = true;
      this.error = null;
      try {
        this.orders = await api.getOrders(userId);
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.ordersFetchError');
      } finally {
        this.loading = false;
      }
    },

    async createPendingOrder(customerInfo: {
      customerName: string;
      email: string;
      phone: string;
      shippingAddress: string;
      paymentMethod: string;
      courierName?: string;
      discountCode?: string;
      buyerNip?: string;
    }): Promise<Order> {
      const cartStore = useCartStore();
      this.loading = true;
      this.error = null;

      try {
        const items = cartStore.items.map(i => ({
          partId: i.part.id,
          quantity: i.quantity
        }));

        const newOrder = await api.createOrder({
          ...customerInfo,
          deferPayment: true,
          discountCode: customerInfo.discountCode || (cartStore.couponCode || undefined),
          items
        });

        this.lastCreatedOrder = newOrder;
        this.orders.unshift(newOrder);
        cartStore.clearCart();
        return newOrder;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.orderCreateError');
        throw err;
      } finally {
        this.loading = false;
      }
    },

    async checkout(customerInfo: {
      customerName: string;
      email: string;
      phone: string;
      shippingAddress: string;
      paymentMethod: string;
      courierName?: string;
      discountCode?: string;
      buyerNip?: string;
    }): Promise<Order> {
      const cartStore = useCartStore();
      this.loading = true;
      this.error = null;

      try {
        const items = cartStore.items.map(i => ({
          partId: i.part.id,
          quantity: i.quantity
        }));

        const newOrder = await api.createOrder({
          ...customerInfo,
          discountCode: customerInfo.discountCode || (cartStore.couponCode || undefined),
          items
        });

        this.lastCreatedOrder = newOrder;
        this.orders.unshift(newOrder);
        cartStore.clearCart();
        return newOrder;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.orderCreateError');
        throw err;
      } finally {
        this.loading = false;
      }
    },

    async processPayment(payload: PaymentPayload) {
      const res = await api.processPayment(payload);
      const order = this.orders.find(o => o.id === payload.orderId);
      if (order && res.success) {
        order.status = 'Paid';
        order.paymentMethod = payload.paymentMethod;
        order.transactionId = res.transactionId;
        if (res.trackingNumber) {
          order.trackingNumber = res.trackingNumber;
        }
      }
      if (this.lastCreatedOrder && this.lastCreatedOrder.id === payload.orderId && res.success) {
        this.lastCreatedOrder.status = 'Paid';
        this.lastCreatedOrder.paymentMethod = payload.paymentMethod;
        this.lastCreatedOrder.transactionId = res.transactionId;
        if (res.trackingNumber) {
          this.lastCreatedOrder.trackingNumber = res.trackingNumber;
        }
      }
      return res;
    },

    async processMockPayment(payload: PaymentPayload) {
      return await this.processPayment(payload);
    },

    async requestReturn(payload: ReturnRequestPayload) {
      this.loading = true;
      this.error = null;
      try {
        const result = await api.requestReturn(payload);
        const order = this.orders.find(o => o.id === payload.orderId);
        if (order) {
          order.status = result.newStatus || 'Returned';
          order.returnStatus = result.returnStatus || (order.status === 'Returned' ? 'Approved' : 'Pending');
          order.returnReason = payload.reason;
          order.returnComments = payload.comments;
        }
        return result;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.returnRequestError');
        throw err;
      } finally {
        this.loading = false;
      }
    },

    async resolveReturn(orderId: number, approved: boolean, adminNotes?: string) {
      this.loading = true;
      this.error = null;
      try {
        const updated = await api.resolveReturn(orderId, approved, adminNotes);
        const idx = this.orders.findIndex(o => o.id === orderId);
        if (idx !== -1) {
          this.orders[idx] = updated;
        }
        return updated;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.returnResolveError');
        throw err;
      } finally {
        this.loading = false;
      }
    },

    updateOrderStatus(orderId: number, status: string) {
      const order = this.orders.find(o => o.id === orderId);
      if (order) {
        order.status = status;
        if (status === 'Returned') {
          order.returnStatus = 'Approved';
        }
      }
    },

    async changeOrderStatus(
      orderId: number,
      status: string,
      trackingNumber?: string,
      courierName?: string
    ) {
      this.loading = true;
      this.error = null;
      try {
        const updated = await api.updateOrderStatus(orderId, status, trackingNumber, courierName);
        const idx = this.orders.findIndex(o => o.id === orderId);
        if (idx !== -1) {
          this.orders[idx] = updated;
        }
        return updated;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.orderStatusError');
        throw err;
      } finally {
        this.loading = false;
      }
    }
  }
});
