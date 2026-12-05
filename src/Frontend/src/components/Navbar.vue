<template>
  <v-app-bar color="#0D191B" elevation="3" class="px-3" border="b">
    <v-container class="d-flex align-center py-0" fluid>
      <v-btn
        icon="mdi-menu"
        variant="text"
        class="d-flex d-md-none mr-2"
        @click="drawer = !drawer"
      ></v-btn>

      <router-link to="/" class="d-flex align-center text-decoration-none mr-6">
        <v-avatar color="primary" size="40" class="mr-2 elevation-2">
          <v-icon icon="mdi-car-turbocharger" color="white" size="24"></v-icon>
        </v-avatar>
        <div class="d-flex flex-column">
          <span class="text-h6 font-weight-bold text-white tracking-wide" style="line-height: 1.1;">
            {{ $t('common.brand') }}<span class="text-primary font-weight-black">{{ $t('common.brandSuffix') }}</span>
          </span>
          <span class="text-caption text-grey-lighten-1" style="font-size: 10px !important;">
            {{ $t('navbar.subtitle') }}
          </span>
        </div>
      </router-link>

      <div class="d-none d-md-flex align-center mr-4">
        <v-btn
          variant="text"
          prepend-icon="mdi-view-grid-outline"
          to="/"
          class="text-none"
        >
          {{ $t('navbar.catalog') }}
        </v-btn>
        <v-btn
          variant="text"
          prepend-icon="mdi-history"
          to="/orders"
          class="text-none"
        >
          {{ $t('navbar.orders') }}
        </v-btn>
        <v-btn
          variant="text"
          prepend-icon="mdi-keyboard-return"
          to="/returns"
          class="text-none"
        >
          {{ $t('navbar.returns') }}
        </v-btn>
        <v-btn
          v-if="authStore.isAdmin"
          variant="tonal"
          color="secondary"
          prepend-icon="mdi-shield-crown-outline"
          to="/admin"
          class="text-none font-weight-bold ml-1"
          rounded="lg"
          size="small"
        >
          {{ $t('navbar.adminPanel') }}
        </v-btn>
      </div>

      <v-spacer></v-spacer>

      <div class="d-none d-sm-flex align-center mr-4" style="flex: 1; max-width: 400px;">
        <v-text-field
          v-model="catalogStore.searchQuery"
          :placeholder="$t('navbar.searchPlaceholder')"
          prepend-inner-icon="mdi-magnify"
          variant="solo-filled"
          density="comfortable"
          hide-details
          rounded="lg"
          bg-color="#14272A"
          class="w-100"
          clearable
          @keyup.enter="onSearch"
          @click:clear="onClearSearch"
        >
          <template #append-inner>
            <v-btn
              color="primary"
              variant="flat"
              size="small"
              class="font-weight-bold text-none px-3"
              rounded="md"
              elevation="1"
              @click="onSearch"
            >
              <v-icon icon="mdi-magnify" start></v-icon>
              {{ $t('navbar.searchButton') }}
            </v-btn>
          </template>
        </v-text-field>
      </div>

      <v-menu location="bottom end">
        <template #activator="{ props }">
          <v-btn
            v-bind="props"
            variant="text"
            size="small"
            class="text-none mr-1 font-weight-bold"
            rounded="lg"
          >
            <v-icon icon="mdi-translate" class="mr-1"></v-icon>
            <span>{{ currentLocaleLabel }}</span>
          </v-btn>
        </template>
        <v-list bg-color="#14272A" elevation="4" rounded="lg">
          <v-list-item :active="currentLocale === 'pl'" @click="switchLanguage('pl')">
            <v-list-item-title>🇵🇱 {{ $t('common.polish') }}</v-list-item-title>
          </v-list-item>
          <v-list-item :active="currentLocale === 'en'" @click="switchLanguage('en')">
            <v-list-item-title>🇬🇧 {{ $t('common.english') }}</v-list-item-title>
          </v-list-item>
        </v-list>
      </v-menu>

      <!-- Dzwoneczek Powiadomień -->
      <v-menu
        v-model="notificationsMenuOpen"
        location="bottom end"
        :close-on-content-click="false"
        min-width="340"
        max-width="400"
      >
        <template #activator="{ props }">
          <v-btn
            icon
            variant="text"
            v-bind="props"
            class="mr-1"
            :title="$t('notifications.title')"
          >
            <v-badge
              :content="notificationStore.unreadCount"
              :model-value="notificationStore.unreadCount > 0"
              color="error"
              overlap
            >
              <v-icon
                :icon="notificationStore.unreadCount > 0 ? 'mdi-bell-ring-outline' : 'mdi-bell-outline'"
                :color="notificationStore.unreadCount > 0 ? 'warning' : undefined"
              ></v-icon>
            </v-badge>
          </v-btn>
        </template>

        <v-card bg-color="#0E1E21" class="border rounded-xl elevation-8 overflow-hidden">
          <v-card-title class="d-flex align-center justify-space-between px-4 py-3 border-b bg-surface-variant">
            <div class="d-flex align-center">
              <v-icon icon="mdi-bell-outline" color="primary" class="mr-2"></v-icon>
              <span class="text-subtitle-1 font-weight-bold text-white">{{ $t('notifications.title') }}</span>
              <v-chip v-if="notificationStore.unreadCount > 0" size="x-small" color="error" class="ml-2 font-weight-bold">
                {{ notificationStore.unreadCount }} {{ $t('notifications.new') }}
              </v-chip>
            </div>
            <v-btn
              v-if="notificationStore.unreadCount > 0"
              variant="text"
              size="x-small"
              color="primary"
              class="text-none font-weight-bold"
              @click="notificationStore.markAllAsRead"
            >
              {{ $t('notifications.markAllAsRead') }}
            </v-btn>
          </v-card-title>

          <v-card-text class="pa-0" style="max-height: 400px; overflow-y: auto;">
            <div v-if="notificationStore.loading" class="text-center py-6">
              <v-progress-circular indeterminate color="primary" size="28"></v-progress-circular>
            </div>

            <div v-else-if="notificationStore.notifications.length === 0" class="text-center py-8 px-4 text-grey">
              <v-icon icon="mdi-bell-sleep-outline" size="40" class="mb-2 text-grey-darken-1"></v-icon>
              <div class="text-body-2">{{ $t('notifications.empty') }}</div>
            </div>

            <v-list v-else lines="two" bg-color="transparent" class="pa-0">
              <v-list-item
                v-for="item in notificationStore.notifications"
                :key="item.id"
                :class="[
                  'px-4 py-3 border-b transition-all',
                  !item.isRead ? 'bg-primary-darken-4' : 'opacity-80'
                ]"
                style="cursor: pointer;"
                @click="markAndNavigate(item)"
              >
                <template #prepend>
                  <v-avatar :color="getNotificationColor(item.type)" size="36" class="mr-3 elevation-1">
                    <v-icon :icon="getNotificationIcon(item.type)" size="20" color="white"></v-icon>
                  </v-avatar>
                </template>

                <v-list-item-title class="font-weight-bold text-body-2 mb-1 d-flex align-center justify-space-between">
                  <span :class="!item.isRead ? 'text-white' : 'text-grey-lighten-2'">
                    {{ item.title }}
                  </span>
                  <v-badge v-if="!item.isRead" dot inline color="primary"></v-badge>
                </v-list-item-title>

                <v-list-item-subtitle class="text-caption text-grey-lighten-1" style="white-space: normal; line-height: 1.4;">
                  {{ item.message }}
                </v-list-item-subtitle>

                <div class="d-flex align-center justify-space-between mt-2 text-caption text-grey">
                  <span>{{ formatDate(item.createdAt) }}</span>
                  <v-btn
                    v-if="!item.isRead"
                    size="x-small"
                    variant="text"
                    color="primary"
                    class="text-none font-weight-bold pa-0"
                    @click.stop="notificationStore.markAsRead(item.id)"
                  >
                    {{ $t('notifications.markAsRead') }}
                  </v-btn>
                </div>
              </v-list-item>
            </v-list>
          </v-card-text>
        </v-card>
      </v-menu>

      <v-btn
        icon
        variant="text"
        to="/wishlist"
        class="mr-1"
        :title="$t('navbar.wishlist')"
      >
        <v-badge
          :content="wishlistStore.count"
          :model-value="wishlistStore.count > 0"
          color="pink-darken-1"
          overlap
        >
          <v-icon icon="mdi-heart-outline"></v-icon>
        </v-badge>
      </v-btn>

      <v-btn
        icon
        variant="text"
        to="/cart"
        class="mr-2"
        :title="$t('cart.title')"
      >
        <v-badge
          :content="cartStore.itemCount"
          :model-value="cartStore.itemCount > 0"
          color="primary"
          overlap
        >
          <v-icon icon="mdi-cart-outline"></v-icon>
        </v-badge>
      </v-btn>

      <template v-if="authStore.isAuthenticated">
        <v-menu location="bottom end">
          <template #activator="{ props }">
            <v-btn
              v-bind="props"
              variant="flat"
              color="#14272A"
              rounded="pill"
              class="text-none border px-3"
              style="border-color: rgba(45, 212, 191, 0.3) !important;"
            >
              <v-avatar size="24" :color="authStore.isAdmin ? 'secondary' : 'primary'" class="mr-2">
                <v-icon :icon="authStore.isAdmin ? 'mdi-shield-crown' : 'mdi-account'" size="15" color="white"></v-icon>
              </v-avatar>
              <div class="d-none d-md-flex flex-column text-left mr-1" style="line-height: 1.1;">
                <span class="text-caption font-weight-bold text-white">{{ authStore.userName }}</span>
                <span class="text-primary font-weight-bold" style="font-size: 9px !important; text-transform: uppercase;">
                  {{ authStore.isAdmin ? $t('navbar.adminRole') : $t('navbar.clientRole') }}
                </span>
              </div>
              <v-icon icon="mdi-chevron-down" size="16" class="text-grey ml-1"></v-icon>
            </v-btn>
          </template>

          <v-list bg-color="#14272A" elevation="6" rounded="xl" min-width="245" class="border py-2" style="border-color: rgba(45, 212, 191, 0.25) !important;">
            <v-list-item class="mb-1">
              <template #prepend>
                <v-avatar :color="authStore.isAdmin ? 'secondary' : 'primary'" size="36">
                  <v-icon icon="mdi-account" color="white" size="22"></v-icon>
                </v-avatar>
              </template>
              <v-list-item-title class="font-weight-bold text-white">{{ authStore.userName }}</v-list-item-title>
              <v-list-item-subtitle class="text-caption text-primary">
                {{ authStore.isAdmin ? $t('navbar.adminRole') : $t('navbar.clientRole') }}
              </v-list-item-subtitle>
            </v-list-item>
            <v-divider class="my-1 border-opacity-25"></v-divider>
            <v-list-item
              v-if="authStore.isAdmin"
              to="/admin"
              prepend-icon="mdi-shield-crown-outline"
              class="rounded-lg ma-1 bg-surface-variant font-weight-bold text-secondary"
            >
              <v-list-item-title class="font-weight-bold">{{ $t('navbar.adminPanel') }}</v-list-item-title>
            </v-list-item>
            <v-list-item
              to="/profile"
              prepend-icon="mdi-card-account-details-outline"
              class="rounded-lg ma-1 font-weight-bold text-primary"
            >
              <v-list-item-title class="font-weight-bold">{{ $t('navbar.userPanel') }}</v-list-item-title>
              <v-list-item-subtitle class="text-caption text-grey">{{ $t('navbar.userPanelSub') }}</v-list-item-subtitle>
            </v-list-item>
            <v-list-item to="/orders" prepend-icon="mdi-package-variant" class="rounded-lg ma-1">
              <v-list-item-title>{{ $t('navbar.orderHistory') }}</v-list-item-title>
            </v-list-item>
            <v-list-item to="/returns" prepend-icon="mdi-keyboard-return" class="rounded-lg ma-1">
              <v-list-item-title>{{ $t('navbar.reportedReturns') }}</v-list-item-title>
            </v-list-item>
            <v-list-item to="/wishlist" prepend-icon="mdi-heart-outline" class="rounded-lg ma-1">
              <v-list-item-title>{{ $t('navbar.wishlist') }}</v-list-item-title>
            </v-list-item>
            <v-divider class="my-1 border-opacity-25"></v-divider>
            <v-list-item prepend-icon="mdi-logout" class="rounded-lg ma-1" @click="handleLogout">
              <v-list-item-title class="text-error font-weight-bold">{{ $t('navbar.logout') }}</v-list-item-title>
            </v-list-item>
          </v-list>
        </v-menu>
      </template>

      <template v-else>
        <v-btn
          color="primary"
          variant="flat"
          to="/login"
          prepend-icon="mdi-login"
          rounded="lg"
          class="text-none font-weight-bold"
        >
          {{ $t('navbar.login') }}
        </v-btn>
      </template>
    </v-container>
  </v-app-bar>

  <v-navigation-drawer
    v-model="drawer"
    temporary
    location="left"
    color="#0D191B"
    class="border-r"
  >
    <div class="pa-4 border-b d-flex align-center justify-space-between">
      <div class="d-flex align-center">
        <v-avatar color="primary" size="32" class="mr-2">
          <v-icon icon="mdi-car-turbocharger" color="white" size="20"></v-icon>
        </v-avatar>
        <span class="text-subtitle-1 font-weight-bold text-white">
          {{ $t('common.brand') }}<span class="text-primary">{{ $t('common.brandSuffix') }}</span>
        </span>
      </div>
      <v-btn icon="mdi-close" variant="text" size="small" @click="drawer = false"></v-btn>
    </div>

    <v-list nav class="pa-3">
      <v-list-item to="/" prepend-icon="mdi-view-grid-outline" rounded="lg" @click="drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('navbar.catalog') }}</v-list-item-title>
      </v-list-item>

      <v-list-item
        v-if="authStore.isAdmin"
        to="/admin"
        prepend-icon="mdi-shield-crown-outline"
        rounded="lg"
        class="bg-surface-variant my-1"
        color="secondary"
        @click="drawer = false"
      >
        <v-list-item-title class="font-weight-bold text-secondary">{{ $t('navbar.adminPanel') }}</v-list-item-title>
      </v-list-item>

      <v-list-item
        to="/profile"
        prepend-icon="mdi-card-account-details-outline"
        rounded="lg"
        class="my-1"
        color="primary"
        @click="drawer = false"
      >
        <v-list-item-title class="font-weight-bold text-primary">{{ $t('navbar.userPanel') }}</v-list-item-title>
        <v-list-item-subtitle class="text-caption text-grey">{{ $t('navbar.userPanelSub') }}</v-list-item-subtitle>
      </v-list-item>

      <v-list-item to="/orders" prepend-icon="mdi-history" rounded="lg" @click="drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('navbar.orders') }}</v-list-item-title>
      </v-list-item>

      <v-list-item to="/returns" prepend-icon="mdi-keyboard-return" rounded="lg" @click="drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('navbar.returns') }}</v-list-item-title>
      </v-list-item>

      <v-list-item to="/wishlist" prepend-icon="mdi-heart-outline" rounded="lg" @click="drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('navbar.wishlist') }}</v-list-item-title>
        <template #append>
          <v-chip v-if="wishlistStore.count > 0" size="x-small" color="pink-darken-1" variant="flat">
            {{ wishlistStore.count }}
          </v-chip>
        </template>
      </v-list-item>

      <v-list-item to="/cart" prepend-icon="mdi-cart-outline" rounded="lg" @click="drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('cart.title') }}</v-list-item-title>
        <template #append>
          <v-chip v-if="cartStore.itemCount > 0" size="x-small" color="primary" variant="flat">
            {{ cartStore.itemCount }}
          </v-chip>
        </template>
      </v-list-item>

      <v-list-item prepend-icon="mdi-bell-outline" rounded="lg" @click="notificationsMenuOpen = true; drawer = false">
        <v-list-item-title class="font-weight-medium">{{ $t('notifications.title') }}</v-list-item-title>
        <template #append>
          <v-chip v-if="notificationStore.unreadCount > 0" size="x-small" color="error" variant="flat">
            {{ notificationStore.unreadCount }}
          </v-chip>
        </template>
      </v-list-item>
    </v-list>
  </v-navigation-drawer>
</template>

<script setup lang="ts">
import { ref, computed } from 'vue';
import { useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { setLanguage } from '@/plugins/i18n';
import { useAuthStore } from '@/stores/authStore';
import { useCartStore } from '@/stores/cartStore';
import { useCatalogStore } from '@/stores/catalogStore';
import { useWishlistStore } from '@/stores/wishlistStore';
import { useNotificationStore } from '@/stores/notificationStore';
import type { AppNotification } from '@/types';

const router = useRouter();
const authStore = useAuthStore();
const cartStore = useCartStore();
const catalogStore = useCatalogStore();
const wishlistStore = useWishlistStore();
const notificationStore = useNotificationStore();
const { locale } = useI18n();

const drawer = ref(false);
const notificationsMenuOpen = ref(false);

const currentLocale = computed(() => locale.value);
const currentLocaleLabel = computed(() => locale.value === 'pl' ? 'PL' : 'EN');

function switchLanguage(lang: 'pl' | 'en') {
  setLanguage(lang);
}

function onSearch() {
  catalogStore.fetchParts();
  if (router.currentRoute.value.path !== '/') {
    router.push('/');
  }
}

function onClearSearch() {
  catalogStore.setSearch('', true);
}

function handleLogout() {
  authStore.logout();
  router.push('/login');
}

function getNotificationIcon(type: string): string {
  switch (type) {
    case 'promo': return 'mdi-tag-percent';
    case 'order': return 'mdi-truck-fast';
    case 'warning': return 'mdi-alert-circle-outline';
    default: return 'mdi-information-outline';
  }
}

function getNotificationColor(type: string): string {
  switch (type) {
    case 'promo': return 'warning';
    case 'order': return 'primary';
    case 'warning': return 'error';
    default: return 'info';
  }
}

async function markAndNavigate(notification: AppNotification) {
  if (!notification.isRead) {
    await notificationStore.markAsRead(notification.id);
  }
  if (notification.link) {
    notificationsMenuOpen.value = false;
    const normalized = notification.link.replace(/^\/portal\/?/, '/');
    router.push(normalized || '/');
  }
}

function formatDate(dateStr: string): string {
  try {
    const d = new Date(dateStr);
    return d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }) + ', ' + d.toLocaleDateString();
  } catch {
    return dateStr;
  }
}
</script>
