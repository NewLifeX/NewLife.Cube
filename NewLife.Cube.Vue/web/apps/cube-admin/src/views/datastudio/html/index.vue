<script setup lang="ts">
/** 独立沙箱宿主 /p/:code：无侧栏布局，仅渲染已发布 HTML 的 sandbox iframe 与消息桥 */
import { computed } from 'vue';
import { useRoute } from 'vue-router';
import HtmlSandbox from '../components/HtmlSandbox.vue';

const route = useRoute();
const pageCode = computed(() => String(route.params.code ?? ''));
</script>

<template>
  <HtmlSandbox :page-code="pageCode" standalone />
</template>
