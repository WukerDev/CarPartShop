<template>
  <v-container class="py-6">
    <div class="d-flex align-center justify-space-between mb-6 flex-wrap gap-3">
      <div class="d-flex align-center">
        <v-btn icon="mdi-arrow-left" variant="text" to="/" class="mr-2"></v-btn>
        <div>
          <div class="d-flex align-center flex-wrap">
            <h1 class="text-h5 font-weight-bold text-white d-flex align-center mr-3">
              <v-icon icon="mdi-card-account-details" color="primary" class="mr-2"></v-icon>
              {{ $t('profile.title') }}
            </h1>
            <v-chip size="small" color="primary" variant="flat" class="font-weight-black">
              {{ $t('profile.newBadge') }}
            </v-chip>
          </div>
          <span class="text-caption text-grey-lighten-1">{{ $t('profile.subtitle') }}</span>
        </div>
      </div>
      <div class="d-flex align-center gap-2">
        <v-btn variant="tonal" color="primary" to="/" prepend-icon="mdi-view-grid-outline" class="text-none font-weight-bold rounded-lg" size="small">
          {{ $t('navbar.catalog') }}
        </v-btn>
        <v-btn variant="tonal" color="secondary" to="/orders" prepend-icon="mdi-history" class="text-none font-weight-bold rounded-lg" size="small">
          {{ $t('navbar.orders') }}
        </v-btn>
      </div>
    </div>

    <v-row>
      <v-col cols="12" md="4">
        <v-card color="surface" class="rounded-2xl pa-6 border mb-6 text-center" elevation="3">
          <v-avatar color="#14272A" size="84" class="mb-3 border" style="border-color: rgba(45, 212, 191, 0.4) !important;">
            <v-icon :icon="authStore.isAdmin ? 'mdi-shield-crown' : 'mdi-account'" :color="authStore.isAdmin ? 'secondary' : 'primary'" size="46"></v-icon>
          </v-avatar>

          <h2 class="text-h6 font-weight-bold text-white mb-1">{{ authStore.userName }}</h2>
          <div class="text-caption text-grey mb-3">{{ authStore.user?.email }}</div>

          <v-chip
            size="small"
            :color="authStore.isAdmin ? 'secondary' : 'primary'"
            variant="flat"
            class="font-weight-bold mb-4"
          >
            {{ authStore.isAdmin ? $t('navbar.adminRole') : $t('navbar.clientRole') }}
          </v-chip>

          <v-divider class="my-4"></v-divider>

          <div class="d-flex flex-column gap-2 text-left">
            <v-btn
              v-if="authStore.isAdmin"
              variant="tonal"
              color="secondary"
              to="/admin"
              class="d-flex justify-space-between text-none font-weight-bold px-4 py-2 rounded-xl w-100"
              prepend-icon="mdi-shield-crown-outline"
            >
              <span>{{ $t('profile.adminStat') }}</span>
              <v-icon icon="mdi-chevron-right" size="18" class="ml-auto"></v-icon>
            </v-btn>

            <v-btn
              variant="tonal"
              color="surface-variant"
              to="/orders"
              class="d-flex justify-space-between text-none font-weight-bold px-4 py-2 rounded-xl text-white w-100"
              prepend-icon="mdi-history"
            >
              <span>{{ $t('profile.ordersStat') }}</span>
              <v-chip size="x-small" color="primary" variant="flat" class="font-weight-black ml-auto">
                {{ orderStore.orders.length }}
              </v-chip>
            </v-btn>

            <v-btn
              variant="tonal"
              color="surface-variant"
              to="/wishlist"
              class="d-flex justify-space-between text-none font-weight-bold px-4 py-2 rounded-xl text-white w-100"
              prepend-icon="mdi-heart-outline"
            >
              <span>{{ $t('profile.wishlistStat') }}</span>
              <v-chip size="x-small" color="pink-darken-1" variant="flat" class="font-weight-black ml-auto">
                {{ wishlistStore.count }}
              </v-chip>
            </v-btn>

            <v-btn
              variant="tonal"
              color="surface-variant"
              to="/returns"
              class="d-flex justify-space-between text-none font-weight-bold px-4 py-2 rounded-xl text-white w-100"
              prepend-icon="mdi-keyboard-return"
            >
              <span>{{ $t('profile.returnsStat') }}</span>
              <v-icon icon="mdi-chevron-right" size="18" class="ml-auto"></v-icon>
            </v-btn>
          </div>

          <div class="mt-6 pa-3 rounded-lg border bg-surface-variant text-caption text-grey d-flex align-center text-left">
            <v-icon icon="mdi-database-check" color="success" size="18" class="mr-2 flex-shrink-0"></v-icon>
            <span>{{ $t('profile.authNotice') }}</span>
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" md="8">
        <v-card color="surface" class="rounded-2xl pa-6 border mb-6" elevation="3">
          <div class="d-flex align-center justify-space-between mb-2">
            <h2 class="text-subtitle-1 font-weight-bold text-white d-flex align-center">
              <v-icon icon="mdi-truck-delivery-outline" color="primary" class="mr-2"></v-icon>
              {{ $t('profile.shippingCardTitle') }}
            </h2>

            <v-chip v-if="authStore.shippingProfile" size="x-small" color="success" variant="tonal" class="font-weight-bold">
              <v-icon icon="mdi-check-decagram" size="12" class="mr-1"></v-icon>
              {{ $t('checkout.savedAddressLoaded') }}
            </v-chip>
          </div>

          <p class="text-caption text-grey mb-6">
            {{ $t('profile.shippingCardDesc') }}
          </p>

          <v-form ref="formRef" @submit.prevent="saveProfile">
            <v-text-field
              v-model="form.customerName"
              :label="$t('profile.nameLabel')"
              :placeholder="$t('profile.namePlaceholder')"
              variant="outlined"
              density="compact"
              class="mb-3"
              :rules="[v => !!v?.trim() || t('profile.nameRequired')]"
            ></v-text-field>

            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.email"
                  :label="$t('profile.emailLabel')"
                  :placeholder="$t('profile.emailPlaceholder')"
                  type="email"
                  variant="outlined"
                  density="compact"
                  class="mb-3"
                  :rules="[v => (!!v && v.includes('@')) || t('profile.emailRequired')]"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="form.phone"
                  :label="$t('profile.phoneLabel')"
                  :placeholder="$t('profile.phonePlaceholder')"
                  variant="outlined"
                  density="compact"
                  class="mb-3"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-text-field
              v-model="form.shippingAddress"
              :label="$t('profile.addressLabel')"
              :placeholder="$t('profile.addressPlaceholder')"
              variant="outlined"
              density="compact"
              class="mb-3"
              :rules="[v => !!v?.trim() || t('profile.addressRequired')]"
            ></v-text-field>

            <v-text-field
              v-model="form.companyNip"
              :label="$t('profile.nipLabel')"
              :placeholder="$t('profile.nipPlaceholder')"
              prepend-inner-icon="mdi-domain"
              variant="outlined"
              density="compact"
              class="mb-4"
            ></v-text-field>

            <div class="text-caption font-weight-bold text-white mb-2 d-flex align-center">
              <v-icon icon="mdi-truck-fast" color="primary" class="mr-2" size="16"></v-icon>
              {{ $t('profile.courierLabel') }}
            </div>

            <v-radio-group v-model="form.courierName" class="mb-6">
              <v-radio value="InPost Paczkomaty 24/7" :label="$t('profile.courierInPost')" color="primary"></v-radio>
              <v-radio value="Kurier DPD 24h" :label="$t('profile.courierDpd')" color="primary"></v-radio>
            </v-radio-group>

            <div class="d-flex flex-wrap gap-3">
              <v-btn
                color="primary"
                variant="flat"
                prepend-icon="mdi-content-save-check"
                rounded="lg"
                class="text-none font-weight-bold px-6 py-2"
                type="submit"
                :loading="savingProfile"
              >
                {{ $t('profile.saveBtn') }}
              </v-btn>

              <v-btn
                v-if="authStore.shippingProfile"
                variant="outlined"
                color="error"
                prepend-icon="mdi-trash-can-outline"
                rounded="lg"
                class="text-none px-4"
                @click="clearProfile"
              >
                {{ $t('profile.clearBtn') }}
              </v-btn>
            </div>
          </v-form>
        </v-card>

        <!-- Change Password Card -->
        <v-card color="surface" class="rounded-2xl pa-6 border" elevation="3">
          <h2 class="text-subtitle-1 font-weight-bold text-white d-flex align-center mb-4">
            <v-icon icon="mdi-lock-reset" color="secondary" class="mr-2"></v-icon>
            {{ $t('profile.passwordCardTitle') }}
          </h2>

          <v-form @submit.prevent="handleChangePassword">
            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="pwdForm.currentPassword"
                  :label="$t('profile.currentPasswordLabel')"
                  type="password"
                  variant="outlined"
                  density="compact"
                  class="mb-2"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="pwdForm.newPassword"
                  :label="$t('profile.newPasswordLabel')"
                  type="password"
                  variant="outlined"
                  density="compact"
                  class="mb-2"
                ></v-text-field>
              </v-col>
            </v-row>
            <v-btn
              color="secondary"
              variant="tonal"
              rounded="lg"
              class="text-none font-weight-bold"
              prepend-icon="mdi-key-change"
              type="submit"
              :loading="changingPassword"
              :disabled="!pwdForm.currentPassword || pwdForm.newPassword.length < 6"
            >
              {{ $t('profile.changePasswordBtn') }}
            </v-btn>
          </v-form>
        </v-card>
      </v-col>
    </v-row>
  </v-container>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useI18n } from 'vue-i18n';
import { useAuthStore } from '@/stores/authStore';
import { useOrderStore } from '@/stores/orderStore';
import { useWishlistStore } from '@/stores/wishlistStore';
import { useSignalRStore } from '@/stores/signalrStore';

const { t } = useI18n();
const authStore = useAuthStore();
const orderStore = useOrderStore();
const wishlistStore = useWishlistStore();
const signalrStore = useSignalRStore();

const formRef = ref<any>(null);
const savingProfile = ref(false);
const changingPassword = ref(false);

const form = reactive({
  customerName: authStore.shippingProfile?.customerName || authStore.user?.fullName || '',
  email: authStore.shippingProfile?.email || authStore.user?.email || '',
  phone: authStore.shippingProfile?.phone || authStore.user?.phone || '',
  shippingAddress: authStore.shippingProfile?.shippingAddress || authStore.user?.shippingAddress || '',
  companyNip: authStore.shippingProfile?.companyNip || authStore.user?.companyNip || '',
  courierName: authStore.shippingProfile?.courierName || authStore.user?.preferredCourier || 'InPost Paczkomaty 24/7'
});

const pwdForm = reactive({
  currentPassword: '',
  newPassword: ''
});

onMounted(async () => {
  try {
    await authStore.fetchServerProfile();
    if (authStore.user) {
      form.customerName = authStore.user.fullName || form.customerName;
      form.email = authStore.user.email || form.email;
      form.phone = authStore.user.phone || form.phone;
      form.shippingAddress = authStore.user.shippingAddress || form.shippingAddress;
      form.companyNip = authStore.user.companyNip || form.companyNip;
      form.courierName = authStore.user.preferredCourier || form.courierName;
    }
  } catch {
    // Fallback to cached profile
  }
  await orderStore.fetchOrders(authStore.user?.username);
});

async function saveProfile() {
  const valid = formRef.value ? (await formRef.value.validate()).valid : true;
  if (!valid) return;

  savingProfile.value = true;
  try {
    await authStore.saveShippingProfile({
      customerName: form.customerName.trim(),
      email: form.email.trim(),
      phone: form.phone.trim(),
      shippingAddress: form.shippingAddress.trim(),
      courierName: form.courierName,
      companyNip: form.companyNip.trim() || undefined
    });
    signalrStore.addNotification('success', t('profile.savedSuccess'));
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.profileSaveError'));
  } finally {
    savingProfile.value = false;
  }
}

function clearProfile() {
  authStore.clearShippingProfile();
  form.phone = '';
  form.shippingAddress = '';
  form.companyNip = '';
  signalrStore.addNotification('info', t('profile.clearedSuccess'));
}

async function handleChangePassword() {
  changingPassword.value = true;
  try {
    await authStore.changePassword(pwdForm.currentPassword, pwdForm.newPassword);
    pwdForm.currentPassword = '';
    pwdForm.newPassword = '';
    signalrStore.addNotification('success', t('profile.passwordChangedSuccess'));
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.passwordChangeError'));
  } finally {
    changingPassword.value = false;
  }
}
</script>
