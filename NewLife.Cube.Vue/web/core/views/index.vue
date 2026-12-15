<script setup lang="ts">
/**
 * 列表页（框架默认模板）
 *
 * 只有一条渲染路径：整页交给 `CubeTable`（搜索条件 → 合并工具栏 → 表格 → 分页），
 * 字段元数据、取数、分页、增删改查、导入导出全部由页面引擎（`useCubeEngine`）按当前路由完成。
 *
 * 本文件只补两件 CubeTable 不该内置的事：
 *   - 页头（标题可由 `ListPageHeader` Section 覆盖，默认 `ListPageHeader.vue`）；
 *   - 「图表」按钮（`charts` 是魔方后台专属能力，放工具栏右侧、高级菜单左侧）；
 *   - 数字卡片默认以紧凑小卡片放工具栏操作按钮之后（`layout.toolbar` 可覆盖）。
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
import { getPagePreset } from '@newlifex/cube-vue/core/engine/pagePreset';
import { routeToApiPrefix, pickQueryParams } from '@newlifex/cube-vue/core/utils/url';
import { pickZone } from '@newlifex/cube-vue/core/utils/visual';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';
import type { Component } from 'vue';

type SectionRegistry = Record<string, Record<string, () => Promise<{ default: unknown }>>>;

interface Props {
  /** 页头标题（默认由菜单名给出） */
  title?: string;
  /** 页头副标题 */
  subtitle?: string;
}

const props = withDefaults(defineProps<Props>(), { title: undefined, subtitle: undefined });

const route = useRoute();
const apiPrefix = routeToApiPrefix(route.path);

/** 页面呈现配置里的表格开关（操作列宽等）；未注册时为 null */
const pageGrid = getPagePreset(route.path)?.grid;

/**
 * 下钻查询参数：把 URL query 作为附加筛选传给列表 API。
 * 从租户页进入成员页时携带 ?tenantId=5，后端 Search 直接按租户过滤；
 * 页面内搜索条件优先级更高，不会被 URL 参数覆盖。
 */
function queryParams(): Record<string, unknown> {
  return pickQueryParams(route.query as Record<string, unknown>);
}

/**
 * 页头组件：本路由的 ListPageHeader 覆盖 > 全局注入 > 框架默认。
 * 只在 setup 取一次：`inject` 不能在 computed 里延迟调用，
 * 而 `defineAsyncComponent` 放进 computed 会每次求值都造新构造器 → 页面反复重挂载。
 */
const registry = inject(PageSectionRegistryKey, {} as SectionRegistry);
const headerLoader = registry[route.path.toLowerCase()]?.ListPageHeader;
const PageHeaderComp: Component = headerLoader
  ? defineAsyncComponent(headerLoader as () => Promise<{ default: Component }>)
  : inject(ListPageHeaderKey, DefaultListPageHeader);

/** 列表上方的可视化声明（zone 为空视为 top） */
const topCards = (ctx: { cards?: { value?: CubeCardItem[] } }) => pickZone<CubeCardItem>(ctx.cards?.value, 'top');
/** 工具栏内联小卡片：默认启用，layout.toolbar 显式为 false 时仍按 zone 放上/下方 */
const toolbarCards = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar !== false);
const cardBoard = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar === false);
const topCharts = (ctx: { charts?: { value?: CubeChartItem[] } }) => pickZone<CubeChartItem>(ctx.charts?.value, 'top');
/** 列表下方的可视化声明（zone 显式声明 bottom） */
const bottomCards = (ctx: { cards?: { value?: CubeCardItem[] } }) => pickZone<CubeCardItem>(ctx.cards?.value, 'bottom');
const bottomCharts = (ctx: { charts?: { value?: CubeChartItem[] } }) => pickZone<CubeChartItem>(ctx.charts?.value, 'bottom');
</script>

<template>
  <!-- :key 让换页时重建引擎，避免上一个实体的搜索模型/勾选/分页残留 -->
  <CubeTable :key="route.path" :grid="pageGrid" :query-params="queryParams">
    <template #header>
      <component :is="PageHeaderComp" :title="props.title" :subtitle="props.subtitle" />
    </template>

    <template #header-extra="{ ctx }">
      <CardRow :items="cardBoard(ctx)" :charts="ctx.charts?.value ?? []" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
      <ChartBoard :items="topCharts(ctx)" :api="apiPrefix" :query="ctx.query?.value ?? {}" />
    </template>

    <template #inline-cards="{ ctx }">
      <CardRow
        compact
        :items="toolbarCards(ctx)"
        :charts="ctx.charts?.value ?? []"
        :api="apiPrefix"
        :query="ctx.query?.value ?? {}"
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
