<script setup lang="ts">
import '../datastudio.css';

defineOptions({ name: 'DataStudioPage' });

defineProps<{
  eyebrow?: string;
  title: string;
  description?: string;
}>();
</script>

<template>
  <div class="ds-page">
    <div class="ds-page-head">
      <div>
        <div v-if="eyebrow" class="ds-eyebrow">{{ eyebrow }}</div>
        <h1 class="ds-page-title">{{ title }}</h1>
        <p v-if="description" class="ds-page-desc">{{ description }}</p>
      </div>
      <div v-if="$slots.actions" class="ds-page-actions">
        <slot name="actions" />
      </div>
    </div>
    <slot />
  </div>
</template>
