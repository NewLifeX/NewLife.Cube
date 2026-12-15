<script setup lang="ts">
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import SwitcherDropdown from './SwitcherDropdown.vue';
import { density, parseDensity, setDensity, type CubeDisplayDensity } from './CubeTable/useCubeDisplayDensity';

const { t } = useI18n();
const options = computed<Array<{ id: string; label: string; icon: string }>>(() => [
  { id: 'compact', label: t('density.compact'), icon: '▤' },
  { id: 'medium', label: t('density.medium'), icon: '▥' },
  { id: 'comfortable', label: t('density.comfortable'), icon: '▦' },
]);
const title = computed(() => t('density.label', [t(`density.${density.value}`)]));
const select = (id: unknown) => setDensity(parseDensity(id));
</script>

<template>
  <SwitcherDropdown :model-value="density" :options="options" :title="title" @update:model-value="select">
    <template #icon><span aria-hidden="true">▤</span></template>
  </SwitcherDropdown>
</template>
