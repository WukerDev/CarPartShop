import { defineStore } from 'pinia';
import type { CarPart, CartItem } from '@/types';
import { api } from '@/services/api';

export const useCartStore = defineStore('cart', {
  state: () => ({
    items: (JSON.parse(localStorage.getItem('carpart_cart') || '[]') as CartItem[]),
    couponCode: (localStorage.getItem('carpart_coupon') || null) as string | null,
    discountAmount: Number(localStorage.getItem('carpart_discount') || '0'),
    couponPercent: Number(localStorage.getItem('carpart_coupon_pct') || '0'),
    couponFixed: Number(localStorage.getItem('carpart_coupon_fix') || '0'),
    couponMinAmount: Number(localStorage.getItem('carpart_coupon_min') || '0'),
    couponDescription: (localStorage.getItem('carpart_coupon_desc') || '') as string
  }),

  getters: {
    itemCount: (state) => state.items.reduce((total, i) => total + i.quantity, 0),
    totalPrice: (state) => state.items.reduce((total, i) => total + (i.part.price * i.quantity), 0),
    shippingCost(): number {
      if (this.totalPrice === 0) return 0;
      return this.totalPrice >= 300 ? 0 : 19.99;
    },
    effectiveTotal(): number {
      return Math.max(0, this.totalPrice - this.discountAmount);
    },
    grandTotal(): number {
      if (this.totalPrice === 0) return 0;
      return this.effectiveTotal + this.shippingCost;
    }
  },

  actions: {
    async applyCoupon(code: string): Promise<boolean> {
      const res = await api.validateCoupon(code, this.totalPrice);
      if (res.valid) {
        this.couponCode = res.code;
        this.couponPercent = res.discountPercent || 0;
        this.couponFixed = res.discountFixed || 0;
        this.couponMinAmount = res.minOrderAmount || 0;
        this.discountAmount = res.discountAmount;
        this.couponDescription = res.description;
        this.persistCoupon();
        return true;
      }
      return false;
    },

    recalculateCoupon() {
      if (!this.couponCode) return;
      if (this.totalPrice <= 0 || (this.couponMinAmount > 0 && this.totalPrice < this.couponMinAmount)) {
        if (this.totalPrice <= 0) {
          this.removeCoupon();
        } else {
          this.discountAmount = 0;
          this.persistCoupon();
        }
        return;
      }

      if (this.couponPercent > 0) {
        this.discountAmount = Math.round(this.totalPrice * (this.couponPercent / 100) * 100) / 100;
        this.persistCoupon();
      } else if (this.couponFixed > 0) {
        this.discountAmount = Math.min(this.totalPrice, this.couponFixed);
        this.persistCoupon();
      }
    },

    persistCoupon() {
      if (this.couponCode) {
        localStorage.setItem('carpart_coupon', this.couponCode);
        localStorage.setItem('carpart_discount', String(this.discountAmount));
        localStorage.setItem('carpart_coupon_pct', String(this.couponPercent));
        localStorage.setItem('carpart_coupon_fix', String(this.couponFixed));
        localStorage.setItem('carpart_coupon_min', String(this.couponMinAmount));
        localStorage.setItem('carpart_coupon_desc', this.couponDescription);
      }
    },

    removeCoupon() {
      this.couponCode = null;
      this.discountAmount = 0;
      this.couponPercent = 0;
      this.couponFixed = 0;
      this.couponMinAmount = 0;
      this.couponDescription = '';
      localStorage.removeItem('carpart_coupon');
      localStorage.removeItem('carpart_discount');
      localStorage.removeItem('carpart_coupon_pct');
      localStorage.removeItem('carpart_coupon_fix');
      localStorage.removeItem('carpart_coupon_min');
      localStorage.removeItem('carpart_coupon_desc');
    },

    addItem(part: CarPart, quantity = 1) {
      if (quantity <= 0 || part.stockQuantity <= 0) return;

      const existing = this.items.find(i => i.part.id === part.id);
      if (existing) {
        existing.part = { ...part };
        const newQty = existing.quantity + quantity;
        existing.quantity = Math.min(newQty, part.stockQuantity);
      } else {
        const initialQty = Math.min(quantity, part.stockQuantity);
        if (initialQty > 0) {
          this.items.push({ part: { ...part }, quantity: initialQty });
        }
      }
      this.recalculateCoupon();
      this.saveToStorage();
    },

    updateQuantity(partId: number, quantity: number) {
      const item = this.items.find(i => i.part.id === partId);
      if (item) {
        if (quantity <= 0) {
          this.removeItem(partId);
        } else {
          item.quantity = Math.min(quantity, item.part.stockQuantity);
          this.recalculateCoupon();
          this.saveToStorage();
        }
      }
    },

    removeItem(partId: number) {
      this.items = this.items.filter(i => i.part.id !== partId);
      this.recalculateCoupon();
      this.saveToStorage();
    },

    clearCart() {
      this.items = [];
      this.removeCoupon();
      this.saveToStorage();
    },

    saveToStorage() {
      localStorage.setItem('carpart_cart', JSON.stringify(this.items));
    }
  }
});
