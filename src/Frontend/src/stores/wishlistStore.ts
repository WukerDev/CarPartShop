import { defineStore } from 'pinia';
import type { CarPart } from '@/types';
import { api } from '@/services/api';
import { isJwtTokenValid } from './authStore';

export const useWishlistStore = defineStore('wishlist', {
  state: () => ({
    items: JSON.parse(localStorage.getItem('carpart_wishlist') || '[]') as CarPart[],
    loading: false
  }),

  getters: {
    count: (state) => state.items.length,
    hasItem: (state) => (partId: number) => state.items.some(item => item.id === partId)
  },

  actions: {
    isLoggedIn(): boolean {
      return isJwtTokenValid(localStorage.getItem('carpart_token'));
    },

    async syncWithServer() {
      if (!this.isLoggedIn()) return;
      this.loading = true;
      try {
        const localIds = this.items.map(i => i.id);
        const synced = localIds.length > 0
          ? await api.syncWishlist(localIds)
          : await api.getWishlist();
        this.items = synced;
        this.save();
      } catch {
        // Keep local wishlist if offline
      } finally {
        this.loading = false;
      }
    },

    toggle(part: CarPart): boolean {
      const index = this.items.findIndex(item => item.id === part.id);
      let added = false;
      if (index >= 0) {
        this.items.splice(index, 1);
        added = false;
        if (this.isLoggedIn()) {
          api.removeFromWishlist(part.id).catch(() => {});
        }
      } else {
        this.items.push({ ...part });
        added = true;
        if (this.isLoggedIn()) {
          api.addToWishlist(part.id).catch(() => {});
        }
      }
      this.save();
      return added;
    },

    remove(partId: number) {
      this.items = this.items.filter(item => item.id !== partId);
      this.save();
      if (this.isLoggedIn()) {
        api.removeFromWishlist(partId).catch(() => {});
      }
    },

    updateStock(partId: number, newStock: number) {
      const item = this.items.find(i => i.id === partId);
      if (item) {
        item.stockQuantity = newStock;
        this.save();
      }
    },

    clear() {
      const oldIds = this.items.map(i => i.id);
      this.items = [];
      this.save();
      if (this.isLoggedIn()) {
        oldIds.forEach(id => api.removeFromWishlist(id).catch(() => {}));
      }
    },

    save() {
      localStorage.setItem('carpart_wishlist', JSON.stringify(this.items));
    }
  }
});
