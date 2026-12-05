<template>
  <v-card
    class="product-card h-100 d-flex flex-column rounded-xl"
    color="surface"
    elevation="4"
    border
    @click="$emit('view-details', part)"
  >
    <div class="product-image-container position-relative overflow-hidden w-100 d-flex align-center justify-center">
      <v-img
        :src="part.imageUrl || '/images/parts/generic-part.svg'"
        aspect-ratio="1"
        contain
        class="align-center w-100 h-100 pa-3"
      >
        <template #placeholder>
          <div class="d-flex align-center justify-center fill-height">
            <v-progress-circular indeterminate color="primary"></v-progress-circular>
          </div>
        </template>
        <template #error>
          <v-img src="/images/parts/generic-part.svg" contain class="w-100 h-100 pa-2"></v-img>
        </template>
      </v-img>

      <v-chip
        size="x-small"
        color="primary"
        variant="flat"
        class="position-absolute top-0 left-0 ma-3 font-weight-bold"
      >
        {{ part.manufacturer }}
      </v-chip>

      <v-chip
        size="x-small"
        :color="part.stockQuantity > 0 ? 'success' : 'error'"
        variant="flat"
        class="position-absolute top-0 right-0 ma-3 font-weight-bold"
      >
        <v-icon
          :icon="part.stockQuantity > 0 ? 'mdi-check-circle' : 'mdi-alert-circle'"
          size="12"
          class="mr-1"
        ></v-icon>
        {{ part.stockQuantity > 0 ? `${part.stockQuantity} ${$t('common.pieces')}` : $t('common.outOfStock') }}
      </v-chip>

      <div v-if="authStore.isAdmin" class="position-absolute bottom-0 right-0 ma-2 d-flex gap-1">
        <v-btn
          icon="mdi-pencil"
          size="x-small"
          color="secondary"
          variant="flat"
          :title="$t('common.edit')"
          @click.stop="$emit('edit-part', part)"
        ></v-btn>
        <v-btn
          icon="mdi-delete"
          size="x-small"
          color="error"
          variant="flat"
          :title="$t('common.delete')"
          @click.stop="$emit('delete-part', part)"
        ></v-btn>
      </div>
    </div>

    <v-card-text class="flex-grow-1 pb-2">
      <div class="d-flex align-center justify-space-between mb-1">
        <div class="text-caption text-secondary font-weight-bold d-flex align-center">
          <v-icon icon="mdi-barcode" size="14" class="mr-1"></v-icon>
          {{ $t('common.oem') }}: {{ part.partNumber }}
        </div>
        <v-chip
          v-if="catalogStore.hasVehicleSelected && isVehicleMatch"
          size="x-small"
          color="teal-accent-4"
          variant="flat"
          class="font-weight-black text-black"
          prepend-icon="mdi-check-decagram"
        >
          {{ $t('catalog.fitsYourVehicle') }}
        </v-chip>
      </div>

      <h3 class="text-subtitle-1 font-weight-bold text-white mb-2 line-clamp-2">
        {{ part.name }}
      </h3>

      <div class="compatibility-box pa-2 rounded-lg mb-3">
        <div class="text-caption text-grey-lighten-1 font-weight-medium d-flex align-center">
          <v-icon icon="mdi-car-info" size="14" class="mr-1 text-primary"></v-icon>
          {{ $t('catalog.fitsTo') }}
        </div>
        <div class="text-caption text-white text-truncate font-weight-bold">
          {{ part.compatibility }}
        </div>
      </div>

      <div class="d-flex align-center mb-2">
        <v-rating
          :model-value="part.rating"
          color="amber"
          density="compact"
          size="small"
          half-increments
          readonly
        ></v-rating>
        <span class="text-caption text-grey ml-1 font-weight-bold">({{ part.rating.toFixed(1) }})</span>
      </div>
    </v-card-text>

    <v-card-actions class="px-4 pb-4 pt-0 d-flex justify-space-between align-center">
      <div>
        <div class="text-caption text-grey">{{ $t('common.grossPrice') }}</div>
        <div class="text-h6 font-weight-black text-primary">
          {{ part.price.toFixed(2) }} <span class="text-body-2 font-weight-medium">{{ $t('common.currency') }}</span>
        </div>
      </div>

      <div class="d-flex gap-2">
        <v-btn
          icon
          size="small"
          :variant="isWishlisted ? 'flat' : 'tonal'"
          :color="isWishlisted ? 'error' : 'grey-lighten-1'"
          :title="isWishlisted ? $t('wishlist.tooltipRemove') : $t('wishlist.tooltipAdd')"
          @click.stop="toggleWishlist"
        >
          <v-icon :icon="isWishlisted ? 'mdi-heart' : 'mdi-heart-outline'"></v-icon>
        </v-btn>

        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-cart-plus"
          :disabled="part.stockQuantity <= 0"
          class="text-none font-weight-bold"
          rounded="lg"
          @click.stop="addToCart"
        >
          {{ $t('catalog.addToCart') }}
        </v-btn>
      </div>
    </v-card-actions>
  </v-card>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import type { CarPart } from '@/types';
import { useAuthStore } from '@/stores/authStore';
import { useCartStore } from '@/stores/cartStore';
import { useCatalogStore } from '@/stores/catalogStore';
import { useSignalRStore } from '@/stores/signalrStore';
import { useWishlistStore } from '@/stores/wishlistStore';

const VAG_BRANDS = new Set(['volkswagen', 'vw', 'audi', 'skoda', 'seat', 'porsche', 'cupra']);

const props = defineProps<{
  part: CarPart;
}>();

defineEmits<{
  (e: 'view-details', part: CarPart): void;
  (e: 'edit-part', part: CarPart): void;
  (e: 'delete-part', part: CarPart): void;
}>();

const { t } = useI18n();
const authStore = useAuthStore();
const cartStore = useCartStore();
const catalogStore = useCatalogStore();
const signalrStore = useSignalRStore();
const wishlistStore = useWishlistStore();

const isWishlisted = computed(() => wishlistStore.hasItem(props.part.id));

function toggleWishlist() {
  const added = wishlistStore.toggle(props.part);
  signalrStore.addNotification(
    'info',
    added
      ? t('wishlist.addedToast', { name: props.part.name })
      : t('wishlist.removedToast', { name: props.part.name })
  );
}

const isVehicleMatch = computed(() => {
  if (!catalogStore.selectedMake) return false;
  const comp = (props.part.compatibility || '').toLowerCase();
  if (comp.includes('uniwersaln')) return true;
  const make = catalogStore.selectedMake.toLowerCase();
  const isVw = make === 'volkswagen' || make === 'vw';
  const isVag = VAG_BRANDS.has(make);
  const matchesMake =
    comp.includes(make) ||
    (isVw && (comp.includes('vw') || comp.includes('volkswagen'))) ||
    (isVag && comp.includes('vag'));
  if (!matchesMake) return false;
  if (catalogStore.selectedModel) {
    const model = catalogStore.selectedModel.toLowerCase();
    const baseToken = model.split(' ')[0];
    if (!comp.includes(model) && !(isVag && comp.includes('vag') && baseToken.length >= 3 && comp.includes(baseToken))) {
      return false;
    }
  }
  return true;
});

function addToCart() {
  cartStore.addItem(props.part, 1);
  signalrStore.addNotification('success', t('notifications.addedToCart', { name: props.part.name }));
}
</script>

<style scoped>
.product-card {
  transition: transform 0.2s ease, box-shadow 0.2s ease, border-color 0.2s ease;
  border-color: rgba(45, 212, 191, 0.12) !important;
  cursor: pointer;
}

.product-card:hover {
  transform: translateY(-4px);
  border-color: rgba(20, 184, 166, 0.6) !important;
  box-shadow: 0 12px 24px -10px rgba(20, 184, 166, 0.25) !important;
}

.product-image-container {
  aspect-ratio: 1 / 1;
  background-color: #ffffff;
}

.compatibility-box {
  background-color: rgba(20, 184, 166, 0.08);
  border-left: 3px solid #14B8A6;
}

.line-clamp-2 {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  min-height: 44px;
}
</style>
