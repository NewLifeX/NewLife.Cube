<script setup lang="ts">
/**
 * 部门管理（M2 局部定制页）。
 *
 * 列表、搜索、增删改全部由 `CubeTable` 按 `/meta` 渲染；这里只为操作列定一个下限宽度——
 * 部门有「详情 / 编辑 / 删除」三个按钮，窄屏下默认按内容估宽会被挤成两行。
 * 框架约定 `actionWidth` 只作下限，按钮实测更宽时仍以实测为准。
 */
import { defineAsyncComponent, inject } from 'vue';
import { useRoute } from 'vue-router';
import {
  ListPageHeaderKey,
  PageSectionRegistryKey,
} from '@newlifex/cube-vue/core/composables/useSections';
import DefaultListPageHeader from '@newlifex/cube-vue/core/views/components/ListPageHeader.vue';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import { getPagePreset } from '@newlifex/cube-vue/core/engine/pagePreset';
import type { CubeGridFlags } from '@newlifex/cube-vue/core/components/CubeTable/types';
import type { Component } from 'vue';

type SectionRegistry = Record<string, Record<string, () => Promise<{ default: unknown }>>>;

const route = useRoute();

/** 页面呈现配置，与框架默认列表模板同口径取用 */
const pageGrid = getPagePreset(route.path)?.grid as CubeGridFlags | undefined;

const registry = inject(PageSectionRegistryKey, {} as SectionRegistry);
const headerLoader = registry[route.path.toLowerCase()]?.ListPageHeader;
const PageHeaderComp: Component = headerLoader
  ? defineAsyncComponent(headerLoader as () => Promise<{ default: Component }>)
  : inject(ListPageHeaderKey, DefaultListPageHeader);

/** 操作列宽下限：详情/编辑/删除三个按钮加内边距，窄屏下不再换行挤压 */
const grid: CubeGridFlags = { actionWidth: 200, ...(pageGrid ?? {}) };
</script>

<template>
  <CubeTable :key="route.path" :grid="grid">
    <template #header>
      <component :is="PageHeaderComp" />
    </template>
  </CubeTable>
</template>
