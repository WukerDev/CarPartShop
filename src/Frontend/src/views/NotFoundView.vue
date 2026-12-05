<template>
  <v-container class="py-16 text-center">
    <v-sheet color="surface" max-width="540" class="mx-auto pa-10 rounded-2xl border" elevation="6">
      <v-avatar color="rgba(239, 68, 68, 0.15)" size="84" class="mb-4">
        <v-icon icon="mdi-car-off" color="error" size="46"></v-icon>
      </v-avatar>
      <h1 class="text-h4 font-weight-black text-white mb-2">{{ $t('notFound.title') }}</h1>
      <p class="text-body-2 text-grey mb-6">{{ $t('notFound.desc') }}</p>
      <v-btn color="primary" variant="flat" to="/" rounded="lg" size="large" prepend-icon="mdi-arrow-left" class="text-none font-weight-bold px-6">
        {{ $t('notFound.backBtn') }}
      </v-btn>
    </v-sheet>
  </v-container>
</template>
