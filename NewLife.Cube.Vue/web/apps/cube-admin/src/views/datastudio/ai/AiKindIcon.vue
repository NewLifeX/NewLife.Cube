<script setup lang="ts">
import { computed } from 'vue';
import type { Component } from 'vue';
import { Coin, DataLine, Document, Grid } from '@element-plus/icons-vue';
import { normalizeSuggestionKind, suggestionKindTone } from './aiWorkbench.logic';

defineOptions({ name: 'AiKindIcon' });

const props = withDefaults(defineProps<{ kind?: string | null; size?: 'md' | 'lg' }>(), {
  kind: '',
  size: 'md',
});

const icons: Record<string, Component> = {
  metadata: Grid,
  sql: DataLine,
  html: Document,
  ddl: Coin,
};

const icon = computed<Component>(() => icons[normalizeSuggestionKind(props.kind)] || Document);
const toneClass = computed(() => `is-${suggestionKindTone(props.kind)}`);
</script>

<template>
  <span class="ds-ai-kind-icon" :class="[toneClass, { 'ds-ai-kind-icon--lg': props.size === 'lg' }]">
    <el-icon><component :is="icon" /></el-icon>
  </span>
</template>
