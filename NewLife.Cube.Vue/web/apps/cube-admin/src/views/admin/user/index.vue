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
import { pickZone } from '@newlifex/cube-vue/core/utils/visual';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';
import type { Component } from 'vue';

type SectionRegistry = Record<string, Record<string, () => Promise<{ default: unknown }>>>;

const route = useRoute();
const apiPrefix = routeToApiPrefix(route.path);

const registry = inject(PageSectionRegistryKey, {} as SectionRegistry);
const headerLoader = registry[route.path.toLowerCase()]?.ListPageHeader;
const PageHeaderComp: Component = headerLoader
  ? defineAsyncComponent(headerLoader as () => Promise<{ default: Component }>)
  : inject(ListPageHeaderKey, DefaultListPageHeader);

/** 与默认列表模板同一分区口径：工具栏卡片留在工具栏，其余大块概览才可按页折叠。 */
const topCards = (ctx: { cards?: { value?: CubeCardItem[] } }) => pickZone<CubeCardItem>(ctx.cards?.value, 'top');
const toolbarCards = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar !== false);
const cardBoard = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar === false);
const topCharts = (ctx: { charts?: { value?: CubeChartItem[] } }) =>
  pickZone<CubeChartItem>(ctx.charts?.value, 'top');
const bottomCards = (ctx: { cards?: { value?: CubeCardItem[] } }) => pickZone<CubeCardItem>(ctx.cards?.value, 'bottom');
const bottomCharts = (ctx: { charts?: { value?: CubeChartItem[] } }) =>
  pickZone<CubeChartItem>(ctx.charts?.value, 'bottom');
</script>

<template>
  <CubeTable>
    <template #header>
      <component :is="PageHeaderComp" />
    </template>
    <template #header-extra="{ ctx }">
      <CardRow
        :items="cardBoard(ctx)"
        :api="apiPrefix"
        :query="ctx.query?.value ?? {}"
        :charts="ctx.charts?.value ?? []"
      />
      <ChartBoard :items="ctx.charts?.value ?? []" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
    </template>
    <template #inline-cards="{ ctx }">
      <CardRow
        compact
        :items="toolbarCards(ctx)"
        :api="apiPrefix"
        :query="ctx.query?.value ?? {}"
        :charts="ctx.charts?.value ?? []"
      />
    </template>
    <template #toolbar-extra="{ ctx }">
      <ListChartButton :api="apiPrefix" :items="ctx.charts?.value ?? []" :query="ctx.query?.value ?? {}" />
    </template>
    <template #below-table="{ ctx }">
      <CardRow :items="bottomCards(ctx)" :charts="ctx.charts?.value ?? []" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
      <ChartBoard :items="bottomCharts(ctx)" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
    </template>
  </CubeTable>
</template>
