<script setup lang="ts">
/**
 * 用户管理。角色在主角色与角色组字段上直接编辑，列表不再额外提供快捷入口。
 */
import { defineAsyncComponent, inject } from 'vue';
import { useRoute } from 'vue-router';
import {
  ListPageHeaderKey,
  PageSectionRegistryKey,
} from '@newlifex/cube-vue/core/composables/useSections';
import DefaultListPageHeader from '@newlifex/cube-vue/core/views/components/ListPageHeader.vue';
import ListChartButton from '@newlifex/cube-vue/core/views/components/ListChartButton.vue';
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import { routeToApiPrefix } from '@newlifex/cube-vue/core/utils/url';
import type { Component } from 'vue';

type SectionRegistry = Record<string, Record<string, () => Promise<{ default: unknown }>>>;

const route = useRoute();
const apiPrefix = routeToApiPrefix(route.path);

const registry = inject(PageSectionRegistryKey, {} as SectionRegistry);
const headerLoader = registry[route.path.toLowerCase()]?.ListPageHeader;
const PageHeaderComp: Component = headerLoader
  ? defineAsyncComponent(headerLoader as () => Promise<{ default: Component }>)
  : inject(ListPageHeaderKey, DefaultListPageHeader);
</script>

<template>
  <CubeTable>
    <template #header>
      <component :is="PageHeaderComp" />
    </template>
    <template #header-extra="{ ctx }">
      <CardRow
        :items="(ctx.cards?.value ?? []).filter((item) => item.layout?.toolbar === false)"
        :api="apiPrefix"
        :query="ctx.query?.value ?? {}"
        :charts="ctx.charts?.value ?? []"
      />
      <ChartBoard :items="ctx.charts?.value ?? []" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
    </template>
    <template #inline-cards="{ ctx }">
      <CardRow
        compact
        :items="(ctx.cards?.value ?? []).filter((item) => item.layout?.toolbar !== false)"
        :api="apiPrefix"
        :query="ctx.query?.value ?? {}"
        :charts="ctx.charts?.value ?? []"
      />
    </template>
    <template #toolbar-extra="{ ctx }">
      <ListChartButton :api="apiPrefix" :items="ctx.charts?.value ?? []" :query="ctx.query?.value ?? {}" />
    </template>
  </CubeTable>
</template>
