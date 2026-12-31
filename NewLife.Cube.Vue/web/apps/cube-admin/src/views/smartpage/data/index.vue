<script setup lang="ts">
/** 标准数据页：完全由 ModelTable/ModelColumn 元数据驱动，复用 CubeTable 与 /meta */
import { computed } from 'vue';
import { useRoute } from 'vue-router';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import { buildDataApiPrefix } from '../smartpage.logic';

const route = useRoute();
const apiPrefix = computed(() => buildDataApiPrefix(String(route.params.name ?? '')));
</script>

<template>
  <CubeTable :key="route.path" :api-prefix="apiPrefix" :route-path="route.path" />
</template>
