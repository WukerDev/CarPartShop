<template>
  <v-container class="py-6">
    <div class="d-flex align-center justify-space-between mb-6 flex-wrap gap-3">
      <div class="d-flex align-center">
        <v-btn icon="mdi-arrow-left" variant="text" to="/" class="mr-2"></v-btn>
        <div>
          <h1 class="text-h5 font-weight-black text-white d-flex align-center">
            <v-icon icon="mdi-shield-crown-outline" color="secondary" class="mr-2"></v-icon>
            {{ $t('admin.title') }}
          </h1>
          <span class="text-caption text-grey">{{ $t('admin.subtitle') }}</span>
        </div>
      </div>

      <v-btn
        color="primary"
        variant="tonal"
        prepend-icon="mdi-refresh"
        rounded="lg"
        size="small"
        class="text-none font-weight-bold"
        :loading="loading"
        @click="loadAll"
      >
        {{ $t('admin.refreshBtn') }}
      </v-btn>
    </div>

    <v-tabs v-model="activeTab" color="primary" class="mb-6 border-b">
      <v-tab value="overview" prepend-icon="mdi-chart-box-outline" class="text-none font-weight-bold">
        {{ $t('admin.tabs.overview') }}
      </v-tab>
      <v-tab value="returns" prepend-icon="mdi-keyboard-return" class="text-none font-weight-bold">
        {{ $t('admin.tabs.returns') }}
        <v-chip v-if="dashboard && dashboard.pendingReturnsCount > 0" size="x-small" color="warning" class="ml-2 font-weight-black">
          {{ dashboard.pendingReturnsCount }}
        </v-chip>
      </v-tab>
      <v-tab value="coupons" prepend-icon="mdi-ticket-percent-outline" class="text-none font-weight-bold">
        {{ $t('admin.tabs.coupons') }}
      </v-tab>
      <v-tab value="tools" prepend-icon="mdi-wrench-cog-outline" class="text-none font-weight-bold">
        {{ $t('admin.tabs.tools') }}
      </v-tab>
    </v-tabs>

    <div v-if="loading && !dashboard" class="text-center py-12">
      <v-progress-circular indeterminate color="primary" size="48"></v-progress-circular>
    </div>

    <v-window v-else v-model="activeTab">
      <!-- TAB 1: ANALYTICS & INVENTORY -->
      <v-window-item value="overview">
        <v-row v-if="dashboard" class="mb-6">
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.revenue') }}</div>
              <div class="text-h6 font-weight-black text-primary mt-1">{{ dashboard.totalRevenue.toFixed(2) }} PLN</div>
            </v-card>
          </v-col>
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.orders') }}</div>
              <div class="text-h6 font-weight-black text-white mt-1">{{ dashboard.totalOrders }}</div>
            </v-card>
          </v-col>
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.avgOrder') }}</div>
              <div class="text-h6 font-weight-black text-secondary mt-1">{{ dashboard.averageOrderValue.toFixed(2) }} PLN</div>
            </v-card>
          </v-col>
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.stock') }}</div>
              <div class="text-h6 font-weight-black text-white mt-1">{{ dashboard.totalParts }} / {{ dashboard.totalStockUnits }}</div>
            </v-card>
          </v-col>
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.users') }}</div>
              <div class="text-h6 font-weight-black text-success mt-1">{{ dashboard.totalUsers }}</div>
            </v-card>
          </v-col>
          <v-col cols="12" sm="6" md="4" lg="2">
            <v-card color="surface" class="pa-4 rounded-xl border h-100">
              <div class="text-caption text-grey">{{ $t('admin.kpi.pendingReturns') }}</div>
              <div class="text-h6 font-weight-black text-warning mt-1">{{ dashboard.pendingReturnsCount }}</div>
            </v-card>
          </v-col>
        </v-row>

        <v-row v-if="dashboard">
          <v-col cols="12" md="6">
            <v-card color="surface" class="pa-5 rounded-2xl border h-100">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-4 d-flex align-center">
                <v-icon icon="mdi-trophy-outline" color="amber" class="mr-2"></v-icon>
                {{ $t('admin.topPartsTitle') }}
              </h2>
              <div v-if="dashboard.topSellingParts.length === 0" class="text-caption text-grey py-4 text-center">
                {{ $t('admin.topPartsEmpty') }}
              </div>
              <div v-else class="d-flex flex-column gap-2">
                <div
                  v-for="(item, idx) in dashboard.topSellingParts"
                  :key="item.partId"
                  class="d-flex justify-space-between align-center pa-3 rounded-lg bg-surface-variant"
                >
                  <div>
                    <div class="text-body-2 font-weight-bold text-white">{{ idx + 1 }}. {{ item.partName }}</div>
                    <div class="text-caption text-grey">{{ item.partNumber }} · {{ $t('admin.soldCount', { count: item.soldQuantity }) }}</div>
                  </div>
                  <div class="text-subtitle-2 font-weight-black text-primary">{{ item.revenue.toFixed(2) }} PLN</div>
                </div>
              </div>
            </v-card>
          </v-col>

          <v-col cols="12" md="6">
            <v-card color="surface" class="pa-5 rounded-2xl border h-100">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-4 d-flex align-center">
                <v-icon icon="mdi-alert-outline" color="error" class="mr-2"></v-icon>
                {{ $t('admin.lowStockTitle') }}
              </h2>
              <div v-if="dashboard.lowStockParts.length === 0" class="text-caption text-success py-4 text-center">
                {{ $t('admin.lowStockEmpty') }}
              </div>
              <div v-else class="d-flex flex-column gap-2">
                <div
                  v-for="p in dashboard.lowStockParts"
                  :key="p.id"
                  class="d-flex justify-space-between align-center pa-3 rounded-lg bg-surface-variant gap-2"
                >
                  <div class="min-width-0">
                    <div class="text-body-2 font-weight-bold text-white text-truncate">{{ p.name }}</div>
                    <div class="text-caption text-grey">{{ p.partNumber }} · {{ p.manufacturer }}</div>
                  </div>
                  <div class="d-flex align-center gap-2 flex-shrink-0">
                    <v-chip :color="p.stockQuantity <= 3 ? 'error' : 'warning'" size="x-small" variant="flat" class="font-weight-bold">
                      {{ p.stockQuantity }} {{ $t('common.pieces') }}
                    </v-chip>
                    <v-btn
                      size="x-small"
                      color="primary"
                      variant="tonal"
                      class="text-none font-weight-bold"
                      @click="quickRestock(p.id, p.stockQuantity + 10, p.name)"
                    >
                      {{ $t('admin.restockBtn') }}
                    </v-btn>
                  </div>
                </div>
              </div>
            </v-card>
          </v-col>
        </v-row>
      </v-window-item>

      <!-- TAB 2: RMA RETURNS -->
      <v-window-item value="returns">
        <v-card color="surface" class="pa-5 rounded-2xl border">
          <h2 class="text-subtitle-1 font-weight-bold text-white mb-4">{{ $t('admin.returnsTitle') }}</h2>
          <div v-if="!dashboard || dashboard.returnRequests.length === 0" class="text-caption text-grey text-center py-6">
            {{ $t('admin.returnsEmpty') }}
          </div>
          <div v-else class="d-flex flex-column gap-3">
            <v-sheet
              v-for="ret in dashboard.returnRequests"
              :key="ret.id"
              color="surface-variant"
              class="pa-4 rounded-xl border"
            >
              <div class="d-flex flex-column flex-md-row justify-space-between align-start align-md-center gap-3">
                <div>
                  <div class="d-flex align-center gap-2 mb-1">
                    <span class="font-weight-bold text-white">{{ $t('orders.orderNum', { id: ret.orderId }) }}</span>
                    <v-chip
                      size="x-small"
                      :color="ret.status === 'Approved' ? 'success' : ret.status === 'Rejected' ? 'error' : 'warning'"
                      variant="flat"
                      class="font-weight-bold"
                    >
                      {{ ret.status }}
                    </v-chip>
                    <span class="text-caption text-grey">{{ ret.requestedAt }}</span>
                  </div>
                  <div class="text-body-2 text-white">{{ ret.customerName }} ({{ ret.customerEmail }}) — <strong>{{ ret.orderTotal.toFixed(2) }} PLN</strong></div>
                  <div class="text-caption text-warning mt-1">{{ ret.reason }}</div>
                  <div v-if="ret.comments" class="text-caption text-grey">{{ ret.comments }}</div>
                </div>

                <div v-if="ret.status === 'Pending'" class="d-flex flex-column gap-2" style="min-width: 260px;">
                  <v-text-field
                    v-model="returnNotes[ret.orderId]"
                    :placeholder="$t('admin.adminNotesPlaceholder')"
                    density="compact"
                    variant="outlined"
                    hide-details
                  ></v-text-field>
                  <div class="d-flex gap-2">
                    <v-btn size="small" color="success" variant="flat" class="flex-grow-1 text-none font-weight-bold" @click="resolveReturn(ret.orderId, true)">
                      {{ $t('admin.approveBtn') }}
                    </v-btn>
                    <v-btn size="small" color="error" variant="tonal" class="text-none font-weight-bold" @click="resolveReturn(ret.orderId, false)">
                      {{ $t('admin.rejectBtn') }}
                    </v-btn>
                  </div>
                </div>
              </div>
            </v-sheet>
          </div>
        </v-card>
      </v-window-item>

      <!-- TAB 3: COUPONS -->
      <v-window-item value="coupons">
        <v-row>
          <v-col cols="12" md="4">
            <v-card color="surface" class="pa-5 rounded-2xl border">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-4">{{ $t('admin.newCouponTitle') }}</h2>
              <v-text-field v-model="couponForm.code" :label="$t('admin.couponCodeLabel')" variant="outlined" density="compact" class="mb-2"></v-text-field>
              <v-text-field v-model="couponForm.description" :label="$t('admin.couponDescLabel')" variant="outlined" density="compact" class="mb-2"></v-text-field>
              <v-row dense>
                <v-col cols="6">
                  <v-text-field v-model.number="couponForm.discountPercent" type="number" min="0" max="90" :label="$t('admin.couponPercentLabel')" variant="outlined" density="compact" class="mb-2"></v-text-field>
                </v-col>
                <v-col cols="6">
                  <v-text-field v-model.number="couponForm.discountFixed" type="number" min="0" :label="$t('admin.couponFixedLabel')" variant="outlined" density="compact" class="mb-2"></v-text-field>
                </v-col>
              </v-row>
              <v-text-field v-model.number="couponForm.minOrderAmount" type="number" min="0" :label="$t('admin.couponMinLabel')" variant="outlined" density="compact" class="mb-3"></v-text-field>
              <v-btn color="primary" variant="flat" block rounded="lg" class="text-none font-weight-bold" :loading="creatingCoupon" @click="handleCreateCoupon">
                {{ $t('admin.createCouponBtn') }}
              </v-btn>
            </v-card>
          </v-col>

          <v-col cols="12" md="8">
            <v-card color="surface" class="pa-5 rounded-2xl border">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-4">{{ $t('admin.couponsTitle') }}</h2>
              <div class="d-flex flex-column gap-2">
                <div
                  v-for="c in coupons"
                  :key="c.id"
                  class="d-flex justify-space-between align-center pa-3 rounded-lg bg-surface-variant gap-2"
                >
                  <div>
                    <div class="d-flex align-center gap-2">
                      <v-chip size="small" :color="c.isActive ? 'primary' : 'grey'" variant="flat" class="font-weight-black">{{ c.code }}</v-chip>
                      <span class="text-caption font-weight-bold text-success">
                        {{ c.discountPercent > 0 ? `-${c.discountPercent}%` : `-${c.discountFixed} PLN` }}
                      </span>
                      <span class="text-caption text-grey">{{ $t('admin.couponUses', { count: c.usedCount }) }}</span>
                    </div>
                    <div class="text-caption text-grey-lighten-1 mt-1">{{ c.description }}</div>
                  </div>
                  <div class="d-flex align-center gap-2">
                    <v-switch :model-value="c.isActive" color="success" density="compact" hide-details @update:model-value="handleToggleCoupon(c.id)"></v-switch>
                    <v-btn icon="mdi-delete-outline" size="x-small" color="error" variant="text" @click="handleDeleteCoupon(c.id)"></v-btn>
                  </div>
                </div>
              </div>
            </v-card>
          </v-col>
        </v-row>
      </v-window-item>

      <!-- TAB 4: BROADCASTS, GRPC-WEB DIAGNOSTICS & SEED -->
      <v-window-item value="tools">
        <v-row>
          <v-col cols="12" md="6">
            <v-card color="surface" class="pa-5 rounded-2xl border mb-6">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-1 d-flex align-center">
                <v-icon icon="mdi-bullhorn-outline" color="warning" class="mr-2"></v-icon>
                {{ $t('admin.broadcastTitle') }}
              </h2>
              <p class="text-caption text-grey mb-4">{{ $t('admin.broadcastDesc') }}</p>
              <v-text-field v-model="notifForm.title" :label="$t('admin.notifTitleLabel')" variant="outlined" density="compact" class="mb-2"></v-text-field>
              <v-textarea v-model="notifForm.message" :label="$t('admin.notifMessageLabel')" variant="outlined" density="compact" rows="2" class="mb-2"></v-textarea>
              <v-select
                v-model="notifForm.type"
                :items="['promo', 'info', 'order', 'warning']"
                :label="$t('admin.notifTypeLabel')"
                variant="outlined"
                density="compact"
                class="mb-3"
              ></v-select>
              <v-btn
                color="warning"
                variant="flat"
                rounded="lg"
                class="text-none font-weight-bold"
                prepend-icon="mdi-send"
                :loading="sendingBroadcast"
                :disabled="!notifForm.title.trim() || !notifForm.message.trim()"
                @click="handleSendBroadcast"
              >
                {{ $t('admin.sendBroadcastBtn') }}
              </v-btn>
            </v-card>
          </v-col>

          <v-col cols="12" md="6">
            <v-card color="surface" class="pa-5 rounded-2xl border mb-6">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-1 d-flex align-center">
                <v-icon icon="mdi-api" color="primary" class="mr-2"></v-icon>
                {{ $t('admin.grpcTitle') }}
              </h2>
              <p class="text-caption text-grey mb-4">{{ $t('admin.grpcDesc') }}</p>
              <v-btn
                color="primary"
                variant="flat"
                rounded="lg"
                class="text-none font-weight-bold mb-3"
                prepend-icon="mdi-flash"
                :loading="testingGrpc"
                @click="runGrpcTest"
              >
                {{ $t('admin.grpcTestBtn') }}
              </v-btn>

              <v-alert
                v-if="grpcDiag"
                :type="grpcDiag.ok ? 'success' : 'error'"
                variant="tonal"
                density="compact"
                class="text-caption"
              >
                <div class="font-weight-bold">{{ grpcDiag.service }}.{{ grpcDiag.method }} (gRPC status: {{ grpcDiag.grpcStatus }})</div>
                <div v-if="grpcDiag.ok">
                  Latency: <strong>{{ grpcDiag.latencyMs }} ms</strong> · Request: <strong>{{ grpcDiag.requestBytes }} B</strong> · Protobuf Response: <strong>{{ grpcDiag.responseBytes }} B</strong> · Parts decoded: <strong>{{ grpcDiag.itemsCount }}</strong>
                </div>
                <div v-else>{{ grpcDiag.error }}</div>
              </v-alert>
            </v-card>

            <v-card color="surface" class="pa-5 rounded-2xl border">
              <h2 class="text-subtitle-1 font-weight-bold text-white mb-1 d-flex align-center">
                <v-icon icon="mdi-database-refresh-outline" color="error" class="mr-2"></v-icon>
                {{ $t('admin.seedCardTitle') }}
              </h2>
              <p class="text-caption text-grey mb-4">{{ $t('admin.seedCardDesc') }}</p>
              <v-btn
                color="error"
                variant="outlined"
                rounded="lg"
                class="text-none font-weight-bold"
                prepend-icon="mdi-database-sync"
                :loading="seedingDb"
                @click="handleResetDemoDb"
              >
                {{ $t('navbar.seedDatabase') }}
              </v-btn>
            </v-card>
          </v-col>
        </v-row>
      </v-window-item>
    </v-window>
  </v-container>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useI18n } from 'vue-i18n';
import { api } from '@/services/api';
import { grpcWebClient, type GrpcBinaryDiagnostics } from '@/services/grpcWebClient';
import { useCatalogStore } from '@/stores/catalogStore';
import { useNotificationStore } from '@/stores/notificationStore';
import { useSignalRStore } from '@/stores/signalrStore';
import type { AdminDashboardData, CouponItem } from '@/types';

const { t } = useI18n();
const catalogStore = useCatalogStore();
const notificationStore = useNotificationStore();
const signalrStore = useSignalRStore();

const activeTab = ref('overview');
const loading = ref(false);
const dashboard = ref<AdminDashboardData | null>(null);
const coupons = ref<CouponItem[]>([]);
const returnNotes = reactive<Record<number, string>>({});

const creatingCoupon = ref(false);
const couponForm = reactive({
  code: '',
  description: '',
  discountPercent: 10,
  discountFixed: 0,
  minOrderAmount: 0
});

const sendingBroadcast = ref(false);
const notifForm = reactive({
  title: '',
  message: '',
  type: 'promo'
});

const testingGrpc = ref(false);
const grpcDiag = ref<GrpcBinaryDiagnostics | null>(null);
const seedingDb = ref(false);

onMounted(() => {
  loadAll();
});

async function loadAll() {
  loading.value = true;
  try {
    const [dashData, couponData] = await Promise.all([
      api.getAdminDashboard(),
      api.getAdminCoupons()
    ]);
    dashboard.value = dashData;
    coupons.value = couponData;
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.dashboardLoadError'));
  } finally {
    loading.value = false;
  }
}

async function quickRestock(partId: number, newStock: number, name: string) {
  try {
    await catalogStore.updatePart(partId, { stockQuantity: newStock });
    signalrStore.addNotification('success', t('admin.restockedSuccess', { name }));
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.partUpdateError'));
  }
}

async function resolveReturn(orderId: number, approved: boolean) {
  try {
    await api.resolveReturn(orderId, approved, returnNotes[orderId]);
    signalrStore.addNotification('success', t('admin.returnResolvedToast', { id: orderId }));
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.returnResolveError'));
  }
}

async function handleCreateCoupon() {
  creatingCoupon.value = true;
  try {
    const created = await api.createAdminCoupon({
      code: couponForm.code.trim().toUpperCase(),
      description: couponForm.description.trim(),
      discountPercent: couponForm.discountPercent,
      discountFixed: couponForm.discountFixed,
      minOrderAmount: couponForm.minOrderAmount
    });
    signalrStore.addNotification('success', t('admin.couponCreatedToast', { code: created.code }));
    couponForm.code = '';
    couponForm.description = '';
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.couponCreateError'));
  } finally {
    creatingCoupon.value = false;
  }
}

async function handleToggleCoupon(id: number) {
  try {
    await api.toggleAdminCoupon(id);
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.couponUpdateError'));
  }
}

async function handleDeleteCoupon(id: number) {
  try {
    await api.deleteAdminCoupon(id);
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.couponDeleteError'));
  }
}

async function handleSendBroadcast() {
  sendingBroadcast.value = true;
  try {
    await notificationStore.broadcastNotification({
      title: notifForm.title.trim(),
      message: notifForm.message.trim(),
      type: notifForm.type,
      link: '/'
    });
    notifForm.title = '';
    notifForm.message = '';
    signalrStore.addNotification('success', t('admin.broadcastSentToast'));
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.notificationCreateError'));
  } finally {
    sendingBroadcast.value = false;
  }
}

async function runGrpcTest() {
  testingGrpc.value = true;
  grpcDiag.value = await grpcWebClient.pingCatalogProtobuf(localStorage.getItem('carpart_token') || undefined);
  testingGrpc.value = false;
}

async function handleResetDemoDb() {
  if (!window.confirm(t('navbar.seedConfirm'))) return;
  seedingDb.value = true;
  try {
    await api.seedDatabase(true);
    signalrStore.addNotification('success', t('navbar.seedSuccess'));
    await catalogStore.fetchParts();
    await loadAll();
  } catch (err: any) {
    signalrStore.addNotification('error', err.message || t('errors.seedError'));
  } finally {
    seedingDb.value = false;
  }
}
</script>
