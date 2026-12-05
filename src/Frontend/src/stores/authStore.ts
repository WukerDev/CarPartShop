import { defineStore } from 'pinia';
import type { User, ShippingProfile } from '@/types';
import { api } from '@/services/api';
import { useWishlistStore } from './wishlistStore';
import { useOrderStore } from './orderStore';
import { useSignalRStore } from './signalrStore';
import i18n from '@/plugins/i18n';

export function parseJwtPayload(token: string | null): Record<string, any> | null {
  if (!token || token.startsWith('mock.')) return null;
  const parts = token.split('.');
  if (parts.length !== 3) return null;

  try {
    const base64Url = parts[1];
    const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=');
    const binary = atob(padded);
    const bytes = Uint8Array.from(binary, c => c.charCodeAt(0));
    const json = new TextDecoder().decode(bytes);
    return JSON.parse(json);
  } catch {
    return null;
  }
}

export function isJwtTokenValid(token: string | null): boolean {
  const payload = parseJwtPayload(token);
  if (!payload) return false;
  if (typeof payload.exp === 'number') {
    const nowSec = Math.floor(Date.now() / 1000);
    return payload.exp > nowSec + 10;
  }
  return true;
}

function loadInitialAuthState(): { user: User | null; token: string | null; shippingProfile: ShippingProfile | null } {
  const storedToken = localStorage.getItem('carpart_token');
  if (!isJwtTokenValid(storedToken)) {
    if (storedToken) {
      localStorage.removeItem('carpart_token');
      localStorage.removeItem('carpart_user');
    }
    return {
      user: null,
      token: null,
      shippingProfile: JSON.parse(localStorage.getItem('carpart_shipping_profile') || 'null')
    };
  }

  return {
    user: JSON.parse(localStorage.getItem('carpart_user') || 'null'),
    token: storedToken,
    shippingProfile: JSON.parse(localStorage.getItem('carpart_shipping_profile') || 'null')
  };
}

export const useAuthStore = defineStore('auth', {
  state: () => {
    const initial = loadInitialAuthState();
    return {
      user: initial.user,
      token: initial.token,
      shippingProfile: initial.shippingProfile,
      loading: false,
      error: null as string | null
    };
  },

  getters: {
    isAuthenticated: (state) => isJwtTokenValid(state.token),
    isAdmin: (state) =>
      isJwtTokenValid(state.token) &&
      (state.user?.roles?.some(r => r.toLowerCase() === 'admin') || state.user?.username?.toLowerCase() === 'admin'),
    userName: (state) => state.user?.fullName || state.user?.username || i18n.global.t('common.guest'),
    hasSavedProfile: (state) => !!state.shippingProfile
  },

  actions: {
    applyAuthenticatedSession(token: string, serverUser: Omit<User, 'token'>) {
      const userObj: User = {
        ...serverUser,
        token
      };

      this.token = token;
      this.user = userObj;
      localStorage.setItem('carpart_token', token);
      localStorage.setItem('carpart_user', JSON.stringify(userObj));

      if (serverUser.fullName || serverUser.shippingAddress || serverUser.phone) {
        const profile: ShippingProfile = {
          customerName: serverUser.fullName || serverUser.username,
          email: serverUser.email,
          phone: serverUser.phone || '',
          shippingAddress: serverUser.shippingAddress || '',
          courierName: serverUser.preferredCourier || 'InPost Paczkomaty 24/7',
          companyNip: serverUser.companyNip || ''
        };
        this.shippingProfile = profile;
        localStorage.setItem('carpart_shipping_profile', JSON.stringify(profile));
      }
    },

    async login(username: string, password: string): Promise<boolean> {
      this.loading = true;
      this.error = null;

      try {
        // 1. Primary: Backend Local/Hybrid JWT Auth
        try {
          const authRes = await api.authLogin(username, password);
          this.applyAuthenticatedSession(authRes.token, authRes.user);
          await this.postAuthSync();
          this.loading = false;
          return true;
        } catch (localErr: any) {
          // 2. Fallback: External Keycloak OIDC Direct Grant when running behind Gateway/Docker
          try {
            const body = new URLSearchParams({
              client_id: 'carpartshop-frontend',
              grant_type: 'password',
              username,
              password
            });

            const keycloakRes = await fetch('/identity/realms/carpartshop/protocol/openid-connect/token', {
              method: 'POST',
              headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
              body: body.toString()
            });

            if (keycloakRes.ok) {
              const data = await keycloakRes.json();
              const jwtToken = data.access_token as string;
              const decoded = parseJwtPayload(jwtToken) || {};
              const realmRoles: string[] = Array.isArray(decoded?.realm_access?.roles)
                ? decoded.realm_access.roles
                : Array.isArray(decoded?.roles)
                  ? decoded.roles
                  : ['customer'];

              this.applyAuthenticatedSession(jwtToken, {
                username: decoded.preferred_username || username,
                email: decoded.email || `${username}@autopartspro.pl`,
                fullName: decoded.name || decoded.preferred_username || username,
                roles: realmRoles.map(r => r.toLowerCase())
              });

              await this.fetchServerProfile().catch(() => {});
              await this.postAuthSync();
              this.loading = false;
              return true;
            }
          } catch {
            // Keycloak unavailable; report primary backend auth error
          }

          this.error = localErr?.message || i18n.global.t('errors.invalidCredentials');
          this.loading = false;
          return false;
        }
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.loginError');
        this.loading = false;
        return false;
      }
    },

    async register(payload: {
      username: string;
      email: string;
      password: string;
      fullName?: string;
      phone?: string;
      shippingAddress?: string;
    }): Promise<boolean> {
      this.loading = true;
      this.error = null;

      try {
        const res = await api.authRegister(payload);
        this.applyAuthenticatedSession(res.token, res.user);
        await this.postAuthSync();
        this.loading = false;
        return true;
      } catch (err: any) {
        this.error = err.message || i18n.global.t('errors.registerError');
        this.loading = false;
        return false;
      }
    },

    async fetchServerProfile() {
      if (!this.isAuthenticated) return;
      const serverUser = await api.getProfile();
      if (this.token) {
        this.applyAuthenticatedSession(this.token, serverUser);
      }
    },

    async postAuthSync() {
      try {
        const wishlistStore = useWishlistStore();
        await wishlistStore.syncWithServer();
      } catch {
        // Ignore wishlist sync errors
      }
      try {
        const signalrStore = useSignalRStore();
        await signalrStore.reconnectWithAuth();
      } catch {
        // Ignore signalr reconnect errors
      }
    },

    async saveShippingProfile(profile: ShippingProfile) {
      this.shippingProfile = profile;
      localStorage.setItem('carpart_shipping_profile', JSON.stringify(profile));

      if (this.isAuthenticated && this.token) {
        const updatedUser = await api.updateProfile({
          fullName: profile.customerName,
          email: profile.email,
          phone: profile.phone,
          shippingAddress: profile.shippingAddress,
          preferredCourier: profile.courierName,
          companyNip: profile.companyNip
        });
        this.applyAuthenticatedSession(this.token, updatedUser);
      }
    },

    async changePassword(currentPassword: string, newPassword: string) {
      return await api.changePassword(currentPassword, newPassword);
    },

    clearShippingProfile() {
      this.shippingProfile = null;
      localStorage.removeItem('carpart_shipping_profile');
    },

    logout() {
      this.user = null;
      this.token = null;
      this.shippingProfile = null;
      localStorage.removeItem('carpart_token');
      localStorage.removeItem('carpart_user');
      localStorage.removeItem('carpart_shipping_profile');

      try {
        const orderStore = useOrderStore();
        orderStore.orders = [];
      } catch {
        // Ignore if store not active
      }

      try {
        const signalrStore = useSignalRStore();
        signalrStore.reconnectWithAuth();
      } catch {
        // Ignore
      }
    }
  }
});
