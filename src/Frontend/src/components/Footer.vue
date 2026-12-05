<template>
  <v-footer color="#071314" border="t" class="py-6 mt-12">
    <v-container>
      <v-row>
        <v-col cols="12" md="4">
          <div class="d-flex align-center mb-3">
            <v-icon icon="mdi-car-turbocharger" color="primary" class="mr-2"></v-icon>
            <span class="text-h6 font-weight-bold text-white">{{ $t('common.brand') }} {{ $t('common.brandSuffix') }}</span>
          </div>
          <p class="text-body-2 text-grey">
            {{ $t('footer.about') }}
          </p>
          <div class="d-flex flex-wrap gap-2 mt-3">
            <v-chip size="small" color="primary" variant="outlined">{{ $t('footer.badges.warranty') }}</v-chip>
            <v-chip size="small" color="secondary" variant="outlined">{{ $t('footer.badges.shipping') }}</v-chip>
            <v-chip size="small" color="success" variant="outlined">{{ $t('footer.badges.easyReturns') }}</v-chip>
          </div>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <div class="text-subtitle-1 font-weight-bold text-white mb-2">{{ $t('footer.categoriesTitle') }}</div>
          <div class="d-flex flex-column gap-1 text-caption text-grey">
            <span class="cursor-pointer hover-text" @click="goToCategory('hamulce')">{{ $t('footer.categories.brakes') }}</span>
            <span class="cursor-pointer hover-text" @click="goToCategory('zawieszenie')">{{ $t('footer.categories.suspension') }}</span>
            <span class="cursor-pointer hover-text" @click="goToCategory('filtry-i-oleje')">{{ $t('footer.categories.filters') }}</span>
            <span class="cursor-pointer hover-text" @click="goToCategory('silnik-i-rozrzad')">{{ $t('footer.categories.engine') }}</span>
            <span class="cursor-pointer hover-text" @click="goToCategory('zaplon-elektryka')">{{ $t('footer.categories.ignition') }}</span>
          </div>
        </v-col>

        <v-col cols="12" sm="6" md="2">
          <div class="text-subtitle-1 font-weight-bold text-white mb-2">{{ $t('footer.accountTitle') }}</div>
          <div class="d-flex flex-column gap-1 text-caption text-grey">
            <router-link to="/profile" class="text-decoration-none text-primary font-weight-bold hover-text d-flex align-center">
              <v-icon icon="mdi-card-account-details-outline" size="14" class="mr-1"></v-icon>
              {{ $t('footer.account.profile') }}
            </router-link>
            <router-link to="/orders" class="text-decoration-none text-grey hover-text">
              {{ $t('footer.account.orders') }}
            </router-link>
            <router-link to="/returns" class="text-decoration-none text-grey hover-text">
              {{ $t('footer.account.returns') }}
            </router-link>
            <router-link to="/wishlist" class="text-decoration-none text-grey hover-text">
              {{ $t('footer.account.wishlist') }}
            </router-link>
          </div>
        </v-col>

        <v-col cols="12" sm="6" md="3">
          <div class="text-subtitle-1 font-weight-bold text-white mb-2">{{ $t('footer.contactTitle') }}</div>
          <div class="text-body-2 text-grey mb-1">
            <v-icon icon="mdi-phone" size="18" class="mr-1"></v-icon>
            {{ $t('footer.helpline') }}
          </div>
          <div class="text-body-2 text-grey mb-1">
            <v-icon icon="mdi-email" size="18" class="mr-1"></v-icon>
            {{ $t('footer.email') }}
          </div>
          <div class="text-body-2 text-grey">
            <v-icon icon="mdi-clock-outline" size="18" class="mr-1"></v-icon>
            {{ $t('footer.hours') }}
          </div>
        </v-col>
      </v-row>

      <v-divider class="my-6 border-opacity-25"></v-divider>

      <div class="text-center text-caption text-grey">
        <span>{{ $t('footer.copyright') }}</span>
      </div>
    </v-container>
  </v-footer>
</template>

<script setup lang="ts">
import { useRouter } from 'vue-router';
import { useCatalogStore } from '@/stores/catalogStore';

const router = useRouter();
const catalogStore = useCatalogStore();

async function goToCategory(slug: string) {
  if (catalogStore.categories.length === 0) {
    await catalogStore.fetchCategories();
  }
  const cat = catalogStore.categories.find(c => c.slug === slug);
  catalogStore.setCategory(cat ? cat.id : null);
  await router.push('/');
  window.scrollTo({ top: 0, behavior: 'smooth' });
}
</script>

<style scoped>
.hover-text:hover {
  color: #fff !important;
}
.cursor-pointer {
  cursor: pointer;
}
</style>
