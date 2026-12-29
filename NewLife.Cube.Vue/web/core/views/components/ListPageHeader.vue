<script setup lang="ts">
/**
 * 列表页语义身份。
 *
 * 标准列表页的位置由多标签、侧栏选中项和面包屑表达，不再渲染可见大标题。
 * 本组件只保留读屏可读的 h1，并把标题/说明写回 CubeTable 的页面信息，供工具栏
 * “页面说明”使用。可见的嵌入分组标题应使用页面自己的 h2，而不是伪装成页头。
 */
import { computed, inject, watchEffect } from 'vue';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import { ListPageChromeKey } from '../../composables/useListPageChrome';

interface Props {
  title?: string;
  subtitle?: string;
}

const props = defineProps<Props>();
const menuStore = useMenuStore();
const chrome = inject(ListPageChromeKey, null);

const pageTitle = computed(() => {
  if (props.title) return props.title;
  const active = menuStore.activeMenu;
  return (active && renderMenuTitle(active)) || '';
});

const description = computed(() => props.subtitle ?? menuStore.activeMenu?.remark ?? '');

if (chrome) {
  watchEffect(() => {
    chrome.title.value = pageTitle.value;
    chrome.description.value = description.value;
  });
}
</script>

<template>
  <h1 class="lph-sr-only">{{ pageTitle }}</h1>
</template>

<style scoped>
.lph-sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip: rect(0 0 0 0);
  white-space: nowrap;
  border: 0;
}
</style>