<template>
  <v-container class="py-10 d-flex justify-center">
    <v-card color="surface" max-width="500" width="100%" class="rounded-2xl pa-6 border" elevation="8">
      <div class="text-center mb-5">
        <v-avatar color="primary" size="56" class="mb-3 elevation-2">
          <v-icon icon="mdi-shield-lock-outline" color="white" size="32"></v-icon>
        </v-avatar>
        <h1 class="text-h5 font-weight-black text-white">{{ $t('login.title') }}</h1>
        <p class="text-caption text-grey mt-1">
          {{ $t('login.subtitle') }}
        </p>
      </div>

      <v-tabs v-model="activeTab" color="primary" grow class="mb-5 border-b">
        <v-tab value="login" class="text-none font-weight-bold">
          <v-icon icon="mdi-login" start size="18"></v-icon>
          {{ $t('login.loginTab') }}
        </v-tab>
        <v-tab value="register" class="text-none font-weight-bold">
          <v-icon icon="mdi-account-plus-outline" start size="18"></v-icon>
          {{ $t('login.registerTab') }}
        </v-tab>
      </v-tabs>

      <v-window v-model="activeTab">
        <!-- Login Tab -->
        <v-window-item value="login">
          <v-form @submit.prevent="onLogin">
            <v-text-field
              v-model="loginForm.username"
              :label="$t('login.usernameLabel')"
              :placeholder="$t('login.usernamePlaceholder')"
              prepend-inner-icon="mdi-account-outline"
              variant="outlined"
              density="compact"
              class="mb-3"
              :rules="[v => !!v || t('login.usernameRequired')]"
            ></v-text-field>

            <v-text-field
              v-model="loginForm.password"
              :label="$t('login.passwordLabel')"
              placeholder="••••••••"
              type="password"
              prepend-inner-icon="mdi-lock-outline"
              variant="outlined"
              density="compact"
              class="mb-4"
              :rules="[v => !!v || t('login.passwordRequired')]"
            ></v-text-field>

            <v-alert v-if="authStore.error" type="error" variant="tonal" density="compact" class="mb-4 text-caption">
              {{ authStore.error }}
            </v-alert>

            <v-btn
              type="submit"
              color="primary"
              variant="flat"
              block
              size="large"
              class="text-none font-weight-bold mb-4"
              rounded="lg"
              prepend-icon="mdi-login"
              :loading="authStore.loading"
            >
              {{ $t('login.submitBtn') }}
            </v-btn>
          </v-form>

          <v-divider class="my-4 border-opacity-25"></v-divider>

          <div class="text-caption text-grey text-center mb-2 font-weight-bold">
            {{ $t('login.demoAccountsTitle') }}
          </div>
          <div class="d-flex flex-column flex-sm-row gap-2 mb-4">
            <v-btn
              variant="tonal"
              color="primary"
              size="small"
              rounded="lg"
              class="flex-grow-1 text-none font-weight-bold"
              prepend-icon="mdi-account"
              :loading="authStore.loading"
              @click="quickLogin('klient', 'klient123')"
            >
              {{ $t('login.quickClientBtn') }}
            </v-btn>
            <v-btn
              variant="tonal"
              color="secondary"
              size="small"
              rounded="lg"
              class="flex-grow-1 text-none font-weight-bold"
              prepend-icon="mdi-shield-crown"
              :loading="authStore.loading"
              @click="quickLogin('admin', 'admin')"
            >
              {{ $t('login.quickAdminBtn') }}
            </v-btn>
          </div>
        </v-window-item>

        <!-- Register Tab -->
        <v-window-item value="register">
          <v-form ref="registerFormRef" @submit.prevent="onRegister">
            <v-text-field
              v-model="regForm.username"
              :label="$t('login.usernameLabel')"
              placeholder="jan_kowalski"
              prepend-inner-icon="mdi-account-outline"
              variant="outlined"
              density="compact"
              class="mb-2"
              :rules="[v => (!!v && v.trim().length >= 3) || t('login.usernameRequired')]"
            ></v-text-field>

            <v-text-field
              v-model="regForm.email"
              :label="$t('login.emailLabel')"
              :placeholder="$t('login.emailPlaceholder')"
              type="email"
              prepend-inner-icon="mdi-email-outline"
              variant="outlined"
              density="compact"
              class="mb-2"
              :rules="[v => (!!v && v.includes('@')) || t('login.emailRequired')]"
            ></v-text-field>

            <v-text-field
              v-model="regForm.fullName"
              :label="$t('login.fullNameLabel')"
              :placeholder="$t('login.fullNamePlaceholder')"
              prepend-inner-icon="mdi-card-account-details-outline"
              variant="outlined"
              density="compact"
              class="mb-2"
            ></v-text-field>

            <v-text-field
              v-model="regForm.password"
              :label="$t('login.passwordLabel')"
              placeholder="••••••••"
              type="password"
              prepend-inner-icon="mdi-lock-outline"
              variant="outlined"
              density="compact"
              class="mb-4"
              :rules="[v => (!!v && v.length >= 6) || t('login.passwordRequired')]"
            ></v-text-field>

            <v-alert v-if="authStore.error" type="error" variant="tonal" density="compact" class="mb-4 text-caption">
              {{ authStore.error }}
            </v-alert>

            <v-btn
              type="submit"
              color="success"
              variant="flat"
              block
              size="large"
              class="text-none font-weight-bold mb-4"
              rounded="lg"
              prepend-icon="mdi-account-check"
              :loading="authStore.loading"
            >
              {{ $t('login.registerSubmitBtn') }}
            </v-btn>
          </v-form>
        </v-window-item>
      </v-window>

      <div class="text-center text-caption text-grey">
        {{ $t('login.jwtNotice', { realm: 'carpartshop' }) }}
      </div>
    </v-card>
  </v-container>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue';
import { useRouter, useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { useAuthStore } from '@/stores/authStore';
import { useSignalRStore } from '@/stores/signalrStore';

const router = useRouter();
const route = useRoute();
const { t } = useI18n();
const authStore = useAuthStore();
const signalrStore = useSignalRStore();

const activeTab = ref<'login' | 'register'>('login');
const registerFormRef = ref<any>(null);

const loginForm = reactive({
  username: '',
  password: ''
});

const regForm = reactive({
  username: '',
  email: '',
  fullName: '',
  password: ''
});

async function onLogin() {
  const success = await authStore.login(loginForm.username.trim(), loginForm.password);
  if (success) {
    signalrStore.addNotification('success', t('notifications.loginSuccess', { name: authStore.userName }));
    const redirectPath = (route.query.redirect as string) || '/';
    router.push(redirectPath);
  }
}

async function quickLogin(username: string, password: string) {
  loginForm.username = username;
  loginForm.password = password;
  await onLogin();
}

async function onRegister() {
  const valid = registerFormRef.value ? (await registerFormRef.value.validate()).valid : true;
  if (!valid) return;

  const success = await authStore.register({
    username: regForm.username.trim(),
    email: regForm.email.trim(),
    fullName: regForm.fullName.trim() || undefined,
    password: regForm.password
  });

  if (success) {
    signalrStore.addNotification('success', t('login.registerSuccess', { name: authStore.userName }));
    const redirectPath = (route.query.redirect as string) || '/';
    router.push(redirectPath);
  }
}
</script>
