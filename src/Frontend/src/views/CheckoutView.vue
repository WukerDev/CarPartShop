<template>
  <v-container class="py-6">
    <v-sheet
      v-if="orderCompleted"
      color="surface"
      class="pa-8 pa-md-12 text-center rounded-2xl border my-8"
      max-width="650"
      style="margin: 0 auto;"
    >
      <v-avatar color="success" size="72" class="mb-4 elevation-3">
        <v-icon icon="mdi-check-bold" color="white" size="40"></v-icon>
      </v-avatar>

      <h1 class="text-h4 font-weight-black text-white mb-2">{{ $t('checkout.orderPlacedTitle') }}</h1>
      <p class="text-subtitle-1 text-grey-lighten-1 mb-4">
        {{ $t('checkout.orderPlacedSubtitle') }}
      </p>

      <v-sheet color="rgba(255,255,255,0.04)" class="pa-4 rounded-xl border mb-6 text-left">
        <div class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.orderNumber') }}</span>
          <span class="text-body-2 font-weight-black text-primary">#{{ completedOrderId }}</span>
        </div>
        <div class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.orderStatus') }}</span>
          <v-chip color="success" size="x-small" variant="flat">{{ $t('checkout.statusPaid') }}</v-chip>
        </div>
        <div v-if="completedTransactionId" class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.transactionId') }}</span>
          <span class="text-caption font-weight-bold text-secondary">{{ completedTransactionId }}</span>
        </div>
        <div class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.recipient') }}</span>
          <span class="text-body-2 font-weight-bold text-white">{{ form.customerName }}</span>
        </div>
        <div class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.courierName') }}</span>
          <span class="text-body-2 text-white font-weight-bold">{{ completedCourierName }}</span>
        </div>
        <div v-if="completedTrackingNumber" class="d-flex justify-space-between mb-2">
          <span class="text-caption text-grey">{{ $t('checkout.trackingNumber') }}</span>
          <v-chip size="x-small" color="primary" variant="tonal" class="font-weight-black">
            {{ completedTrackingNumber }}
          </v-chip>
        </div>
        <div class="d-flex justify-space-between">
          <span class="text-caption text-grey">{{ $t('checkout.shippingAddress') }}</span>
          <span class="text-body-2 text-white">{{ form.shippingAddress }}</span>
        </div>
      </v-sheet>

      <div class="d-flex justify-center flex-wrap gap-3">
        <v-btn
          color="primary"
          variant="flat"
          to="/orders"
          prepend-icon="mdi-history"
          rounded="lg"
          class="text-none font-weight-bold px-5"
        >
          {{ $t('checkout.goToOrders') }}
        </v-btn>
        <v-btn
          variant="outlined"
          to="/"
          prepend-icon="mdi-arrow-left"
          rounded="lg"
          class="text-none font-weight-bold px-5"
        >
          {{ $t('checkout.catalogLink') }}
        </v-btn>
      </div>
    </v-sheet>

    <v-sheet
      v-else-if="cartStore.itemCount === 0 && !pendingOrder"
      color="surface"
      class="pa-12 text-center rounded-2xl border my-8"
      max-width="560"
      style="margin: 0 auto;"
    >
      <v-icon icon="mdi-cart-off" size="64" color="grey" class="mb-3"></v-icon>
      <div class="text-h6 font-weight-bold text-white mb-2">{{ $t('cart.emptyTitle') }}</div>
      <p class="text-body-2 text-grey mb-4">{{ $t('checkout.emptyCartInfo') }}</p>
      <v-btn color="primary" variant="flat" to="/" rounded="lg" prepend-icon="mdi-arrow-left">
        {{ $t('cart.backToCatalog') }}
      </v-btn>
    </v-sheet>

    <div v-else>
      <div class="d-flex align-center mb-6">
        <v-btn icon="mdi-arrow-left" variant="text" to="/cart" class="mr-2"></v-btn>
        <h1 class="text-h5 font-weight-bold text-white d-flex align-center">
          <v-icon icon="mdi-credit-card-check" color="primary" class="mr-2"></v-icon>
          {{ $t('checkout.pageTitle') }}
        </h1>
      </div>

      <v-row>
        <v-col cols="12" md="7">
          <v-card color="surface" class="rounded-2xl pa-6 mb-6" border>
            <div class="d-flex align-center justify-space-between mb-4 flex-wrap gap-2">
              <h2 class="text-subtitle-1 font-weight-bold text-white d-flex align-center mb-0">
                <v-icon icon="mdi-account-outline" color="primary" class="mr-2"></v-icon>
                {{ $t('checkout.deliveryDetails') }}
              </h2>
              <div class="d-flex align-center gap-2">
                <v-chip v-if="hasSavedProfile" size="x-small" color="success" variant="tonal" class="font-weight-bold">
                  <v-icon icon="mdi-check-decagram" size="12" class="mr-1"></v-icon>
                  {{ $t('checkout.savedAddressLoaded') }}
                </v-chip>
                <v-btn
                  v-if="authStore.isAuthenticated"
                  size="x-small"
                  variant="outlined"
                  color="primary"
                  to="/profile"
                  prepend-icon="mdi-card-account-details-outline"
                  class="text-none font-weight-bold"
                >
                  {{ $t('checkout.editInProfile') }}
                </v-btn>
              </div>
            </div>

            <v-form ref="formRef" @submit.prevent="proceedToPayment">
              <v-text-field
                v-model="form.customerName"
                :label="$t('checkout.nameLabel')"
                :placeholder="$t('checkout.namePlaceholder')"
                variant="outlined"
                density="compact"
                class="mb-3"
                :rules="[v => !!v?.trim() || t('checkout.nameRequired')]"
              ></v-text-field>

              <v-row dense>
                <v-col cols="12" sm="6">
                  <v-text-field
                    v-model="form.email"
                    :label="$t('checkout.emailLabel')"
                    :placeholder="$t('checkout.emailPlaceholder')"
                    type="email"
                    variant="outlined"
                    density="compact"
                    class="mb-3"
                    :rules="[v => (!!v && v.includes('@')) || t('checkout.emailRequired')]"
                  ></v-text-field>
                </v-col>
                <v-col cols="12" sm="6">
                  <v-text-field
                    v-model="form.phone"
                    :label="$t('checkout.phoneLabel')"
                    :placeholder="$t('checkout.phonePlaceholder')"
                    variant="outlined"
                    density="compact"
                    class="mb-3"
                  ></v-text-field>
                </v-col>
              </v-row>

              <v-text-field
                v-model="form.shippingAddress"
                :label="$t('checkout.addressLabel')"
                :placeholder="$t('checkout.addressPlaceholder')"
                variant="outlined"
                density="compact"
                class="mb-3"
                :rules="[v => !!v?.trim() || t('checkout.addressRequired')]"
              ></v-text-field>

              <v-text-field
                v-model="form.buyerNip"
                :label="$t('checkout.nipLabel')"
                :placeholder="$t('checkout.nipPlaceholder')"
                prepend-inner-icon="mdi-domain"
                variant="outlined"
                density="compact"
                class="mb-4"
              ></v-text-field>

              <h2 class="text-subtitle-1 font-weight-bold text-white mb-2 d-flex align-center">
                <v-icon icon="mdi-truck-delivery" color="primary" class="mr-2"></v-icon>
                {{ $t('checkout.shippingMethodTitle') }}
              </h2>

              <v-radio-group v-model="form.courierName" class="mb-2">
                <v-radio value="InPost Paczkomaty 24/7" :label="$t('checkout.inpostOption')" color="primary"></v-radio>
                <v-radio value="Kurier DPD 24h" :label="$t('checkout.dpdOption')" color="primary"></v-radio>
              </v-radio-group>

              <v-checkbox
                v-model="saveProfile"
                :label="$t('checkout.saveAddressCheckbox')"
                color="primary"
                density="compact"
                hide-details
                class="mb-4"
              ></v-checkbox>

              <h2 class="text-subtitle-1 font-weight-bold text-white mb-3 d-flex align-center">
                <v-icon icon="mdi-cash" color="secondary" class="mr-2"></v-icon>
                {{ $t('checkout.paymentMethodTitle') }}
              </h2>

              <v-radio-group v-model="form.paymentMethod" class="mb-2">
                <v-radio value="Card" :label="$t('checkout.paymentCardLabel')" color="primary"></v-radio>
                <v-radio value="Blik" :label="$t('checkout.paymentBlikLabel')" color="primary"></v-radio>
                <v-radio value="Transfer" :label="$t('checkout.paymentTransferLabel')" color="primary"></v-radio>
              </v-radio-group>
            </v-form>
          </v-card>
        </v-col>

        <v-col cols="12" md="5">
          <v-card color="surface" class="rounded-2xl pa-6" border>
            <h2 class="text-subtitle-1 font-weight-bold text-white mb-4">
              {{ $t('checkout.yourCart', { count: summaryItemCount }) }}
            </h2>

            <div class="mb-4 overflow-y-auto" style="max-height: 260px;">
              <div
                v-for="item in cartStore.items"
                :key="item.part.id"
                class="d-flex justify-space-between align-center py-2 border-b"
              >
                <div class="d-flex align-center">
                  <v-avatar size="36" rounded="lg" class="mr-2 border bg-white pa-1">
                    <v-img :src="item.part.imageUrl || '/images/parts/generic-part.svg'" contain></v-img>
                  </v-avatar>
                  <div>
                    <div class="text-caption font-weight-bold text-white text-truncate" style="max-width: 170px;">
                      {{ item.part.name }}
                    </div>
                    <div class="text-caption text-grey">
                      {{ item.quantity }} x {{ item.part.price.toFixed(2) }} {{ $t('common.currency') }}
                    </div>
                  </div>
                </div>
                <div class="text-caption font-weight-bold text-primary">
                  {{ (item.part.price * item.quantity).toFixed(2) }} {{ $t('common.currency') }}
                </div>
              </div>
            </div>

            <div class="d-flex justify-space-between text-body-2 text-grey mb-1">
              <span>{{ $t('checkout.orderValue') }}</span>
              <span class="text-white font-weight-bold">{{ cartStore.totalPrice.toFixed(2) }} {{ $t('common.currency') }}</span>
            </div>

            <div v-if="cartStore.discountAmount > 0" class="d-flex justify-space-between text-body-2 text-success font-weight-bold mb-1">
              <span>{{ $t('checkout.discountAmount') }} ({{ cartStore.couponCode }})</span>
              <span>-{{ cartStore.discountAmount.toFixed(2) }} {{ $t('common.currency') }}</span>
            </div>

            <div class="d-flex justify-space-between text-body-2 text-grey mb-3">
              <span>{{ $t('checkout.shippingCost') }}</span>
              <span :class="cartStore.shippingCost === 0 ? 'text-success font-weight-bold' : 'text-white font-weight-bold'">
                {{ cartStore.shippingCost === 0 ? $t('cart.free') : `${cartStore.shippingCost.toFixed(2)} ${$t('common.currency')}` }}
              </span>
            </div>

            <v-divider class="my-3"></v-divider>

            <div class="d-flex justify-space-between align-center mb-6">
              <span class="text-subtitle-1 font-weight-bold text-white">{{ $t('checkout.amountToPay') }}</span>
              <span class="text-h5 font-weight-black text-primary">{{ amountToPay.toFixed(2) }} {{ $t('common.currency') }}</span>
            </div>

            <v-btn
              color="primary"
              variant="flat"
              block
              size="large"
              class="text-none font-weight-bold py-3"
              rounded="lg"
              prepend-icon="mdi-lock-check"
              :loading="orderStore.loading"
              @click="proceedToPayment"
            >
              {{ $t('checkout.submitOrder') }}
            </v-btn>

            <v-alert
              v-if="orderStore.error"
              type="error"
              variant="tonal"
              density="compact"
              class="mt-3 text-caption"
            >
              {{ orderStore.error }}
            </v-alert>
          </v-card>
        </v-col>
      </v-row>
    </div>

    <PaymentModal
      v-model="paymentModalOpen"
      :order-id="pendingOrder?.id || 0"
      :amount="pendingOrder?.totalPrice || cartStore.grandTotal"
      :initial-method="form.paymentMethod"
      @success="onPaymentApproved"
      @cancel="paymentModalOpen = false"
    />
  </v-container>
</template>

<script setup lang="ts">
import { ref, reactive, computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { useCartStore } from '@/stores/cartStore';
import { useOrderStore } from '@/stores/orderStore';
import { useAuthStore } from '@/stores/authStore';
import { useSignalRStore } from '@/stores/signalrStore';
import PaymentModal from '@/components/PaymentModal.vue';
import type { Order } from '@/types';

const { t } = useI18n();
const cartStore = useCartStore();
const orderStore = useOrderStore();
const authStore = useAuthStore();
const signalrStore = useSignalRStore();

const formRef = ref<any>(null);
const paymentModalOpen = ref(false);
const pendingOrder = ref<Order | null>(null);
const orderCompleted = ref(false);
const completedOrderId = ref(0);
const completedTransactionId = ref('');
const completedCourierName = ref('');
const completedTrackingNumber = ref('');
const saveProfile = ref(true);

const hasSavedProfile = computed(() => authStore.hasSavedProfile);
const summaryItemCount = computed(() => pendingOrder.value ? pendingOrder.value.items.reduce((s, i) => s + i.quantity, 0) : cartStore.itemCount);
const amountToPay = computed(() => pendingOrder.value ? pendingOrder.value.totalPrice : cartStore.grandTotal);

const form = reactive({
  customerName: authStore.shippingProfile?.customerName || authStore.user?.fullName || t('checkout.defaultCustomerName'),
  email: authStore.shippingProfile?.email || authStore.user?.email || 'jan.kowalski@autopartspro.pl',
  phone: authStore.shippingProfile?.phone || authStore.user?.phone || '+48 501 602 703',
  shippingAddress: authStore.shippingProfile?.shippingAddress || authStore.user?.shippingAddress || t('checkout.defaultAddress'),
  buyerNip: authStore.shippingProfile?.companyNip || authStore.user?.companyNip || '',
  courierName: authStore.shippingProfile?.courierName || authStore.user?.preferredCourier || 'InPost Paczkomaty 24/7',
  paymentMethod: 'Card'
});

async function proceedToPayment() {
  if (pendingOrder.value) {
    paymentModalOpen.value = true;
    return;
  }

  if (cartStore.itemCount === 0) return;

  const valid = formRef.value ? (await formRef.value.validate()).valid : true;
  if (!valid) return;

  try {
    const created = await orderStore.createPendingOrder({
      customerName: form.customerName.trim(),
      email: form.email.trim(),
      phone: form.phone.trim(),
      shippingAddress: form.shippingAddress.trim(),
      buyerNip: form.buyerNip.trim() || undefined,
      paymentMethod: form.paymentMethod,
      courierName: form.courierName,
      discountCode: cartStore.couponCode || undefined
    });

    if (saveProfile.value) {
      authStore.saveShippingProfile({
        customerName: form.customerName.trim(),
        email: form.email.trim(),
        phone: form.phone.trim(),
        shippingAddress: form.shippingAddress.trim(),
        courierName: form.courierName,
        companyNip: form.buyerNip.trim() || undefined
      }).catch(() => {});
    }

    pendingOrder.value = created;
    paymentModalOpen.value = true;
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.orderCreateError'));
  }
}

function onPaymentApproved(payload: { transactionId: string; paymentMethod: string; trackingNumber?: string }) {
  paymentModalOpen.value = false;
  if (!pendingOrder.value) return;

  completedOrderId.value = pendingOrder.value.id;
  completedTransactionId.value = payload.transactionId;
  completedCourierName.value = pendingOrder.value.courierName || form.courierName;
  completedTrackingNumber.value = payload.trackingNumber || pendingOrder.value.trackingNumber || '';
  orderCompleted.value = true;
  signalrStore.addNotification('success', t('notifications.orderSuccess', { id: pendingOrder.value.id, txId: payload.transactionId }));
}
</script>
