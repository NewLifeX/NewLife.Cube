<script setup lang="ts">
import { computed, type Component } from 'vue';
import { Clock, Coin, DataLine, Document, Grid, MagicStick, Monitor } from '@element-plus/icons-vue';

defineOptions({ name: 'WorkbenchIcon' });

const props = defineProps<{ name: string }>();

const icons: Record<string, Component> = {
  database: Coin,
  table: Grid,
  page: DataLine,
  query: Grid,
  dashboard: DataLine,
  custom: Monitor,
  suggestion: MagicStick,
  version: Document,
  ai: MagicStick,
  history: Clock,
};

const icon = computed<Component>(() => icons[props.name] ?? Grid);
</script>

<template>
  <el-icon><component :is="icon" /></el-icon>
</template>
