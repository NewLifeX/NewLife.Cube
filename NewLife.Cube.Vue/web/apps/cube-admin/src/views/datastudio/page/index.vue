<script setup lang="ts">
/** 查询页 / 看板页 / 自定义 HTML 页面统一运行时入口 */
import { computed } from 'vue';
import { useRoute } from 'vue-router';
import PageRuntime from '../components/PageRuntime.vue';

const route = useRoute();
const pageCode = computed(() => String(route.params.code ?? ''));
</script>

<template>
  <PageRuntime :page-code="pageCode" />
</template>
