import { createRouter, createWebHistory } from 'vue-router';
import CatalogView from '@/views/CatalogView.vue';
import CartView from '@/views/CartView.vue';
import CheckoutView from '@/views/CheckoutView.vue';
import OrdersView from '@/views/OrdersView.vue';
import ReturnsView from '@/views/ReturnsView.vue';
import WishlistView from '@/views/WishlistView.vue';
import ProfileView from '@/views/ProfileView.vue';
import LoginView from '@/views/LoginView.vue';
import AdminView from '@/views/AdminView.vue';
import NotFoundView from '@/views/NotFoundView.vue';
import { isJwtTokenValid } from '@/stores/authStore';

const router = createRouter({
  history: createWebHistory('/portal/'),
  routes: [
    {
      path: '/',
      name: 'catalog',
      component: CatalogView
    },
    {
      path: '/cart',
      name: 'cart',
      component: CartView
    },
    {
      path: '/checkout',
      name: 'checkout',
      component: CheckoutView
    },
    {
      path: '/orders',
      name: 'orders',
      component: OrdersView,
      meta: { requiresAuth: true }
    },
    {
      path: '/returns',
      name: 'returns',
      component: ReturnsView,
      meta: { requiresAuth: true }
    },
    {
      path: '/wishlist',
      name: 'wishlist',
      component: WishlistView
    },
    {
      path: '/profile',
      name: 'profile',
      component: ProfileView,
      meta: { requiresAuth: true }
    },
    {
      path: '/admin',
      name: 'admin',
      component: AdminView,
      meta: { requiresAuth: true, requiresAdmin: true }
    },
    {
      path: '/login',
      name: 'login',
      component: LoginView
    },
    {
      path: '/:pathMatch(.*)*',
      name: 'not-found',
      component: NotFoundView
    }
  ],
  scrollBehavior() {
    return { top: 0 };
  }
});

router.beforeEach((to, _from, next) => {
  const token = localStorage.getItem('carpart_token');
  const authenticated = isJwtTokenValid(token);

  if (!authenticated && token) {
    localStorage.removeItem('carpart_token');
    localStorage.removeItem('carpart_user');
  }

  if (to.meta.requiresAuth && !authenticated) {
    next({ name: 'login', query: { redirect: to.fullPath } });
    return;
  }

  if (to.meta.requiresAdmin) {
    const rawUser = localStorage.getItem('carpart_user');
    const user = rawUser ? JSON.parse(rawUser) : null;
    const isAdmin = user?.roles?.some((r: string) => r.toLowerCase() === 'admin') || user?.username?.toLowerCase() === 'admin';
    if (!isAdmin) {
      next({ name: 'catalog' });
      return;
    }
  }

  if (to.name === 'login' && authenticated) {
    next({ name: 'catalog' });
    return;
  }

  next();
});

export default router;
