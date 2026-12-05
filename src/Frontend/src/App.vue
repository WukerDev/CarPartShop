<template>
  <v-app>
    <Navbar class="no-print" />
    <v-main class="bg-background">
      <router-view />
    </v-main>
    <Footer class="no-print" />
    <NotificationToast class="no-print" />
  </v-app>
</template>

<script setup lang="ts">
import { onMounted } from 'vue';
import Navbar from '@/components/Navbar.vue';
import Footer from '@/components/Footer.vue';
import NotificationToast from '@/components/NotificationToast.vue';
import { useSignalRStore } from '@/stores/signalrStore';
import { useNotificationStore } from '@/stores/notificationStore';
import { useAuthStore } from '@/stores/authStore';
import { useWishlistStore } from '@/stores/wishlistStore';

const signalrStore = useSignalRStore();
const notificationStore = useNotificationStore();
const authStore = useAuthStore();
const wishlistStore = useWishlistStore();

onMounted(async () => {
  signalrStore.init();
  notificationStore.fetchNotifications();
  if (authStore.isAuthenticated) {
    authStore.fetchServerProfile().catch(() => {});
    wishlistStore.syncWithServer().catch(() => {});
  }
});
</script>

<style>
body {
  font-family: 'Plus Jakarta Sans', sans-serif !important;
  background-color: #071314;
  color: #F0FDFA;
}

.gap-1 { gap: 4px; }
.gap-2 { gap: 8px; }
.gap-3 { gap: 12px; }
.gap-4 { gap: 16px; }

@media print {
  .no-print,
  header,
  footer,
  .v-navigation-drawer,
  .v-snackbar {
    display: none !important;
  }
}

::-webkit-scrollbar {
  width: 8px;
  height: 8px;
}
::-webkit-scrollbar-track {
  background: #071314;
}
::-webkit-scrollbar-thumb {
  background: #14272A;
  border-radius: 4px;
}
::-webkit-scrollbar-thumb:hover {
  background: #14B8A6;
}
</style>
