<script setup lang="ts">
/** 列表页默认模板：数据/列全部交给 CubeTable；本文件只补页头与图表/数字卡片扩展。 */
import { computed, defineAsyncComponent, inject, type Component } from 'vue';
import { useRoute } from 'vue-router';
import { ListPageHeaderKey, PageSectionRegistryKey } from '@newlifex/cube-vue/core/composables/useSections';
import DefaultListPageHeader from '@newlifex/cube-vue/core/views/components/ListPageHeader.vue';
import ListChartButton from '@newlifex/cube-vue/core/views/components/ListChartButton.vue';
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import { getPagePreset } from '@newlifex/cube-vue/core/engine/pagePreset';
import { routeToApiPrefix, pickQueryParams } from '@newlifex/cube-vue/core/utils/url';
import { pickZone } from '@newlifex/cube-vue/core/utils/visual';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';

type SectionRegistry = Record<string, Record<string, () => Promise<{ default: unknown }>>>;
interface Props {
  title?: string;
  subtitle?: string;
}

const props = withDefaults(defineProps<Props>(), { title: undefined, subtitle: undefined });
const route = useRoute();
const apiPrefix = computed(() => routeToApiPrefix(route.path));
/** 页面呈现配置里的表格开关（操作列宽等）。 */
const pageGrid = computed(() => getPagePreset(route.path)?.grid);
/** 下钻查询参数：URL query 作为附加筛选传给列表 API（如 ?tenantId=5）。 */
function queryParams(): Record<string, unknown> {
  return pickQueryParams(route.query as Record<string, unknown>);
}
/** 页头：本路由覆盖 > 全局注入 > 框架默认；随路由切换更新，避免串用上一个页面的覆盖。 */
const registry = inject(PageSectionRegistryKey, {} as SectionRegistry);
const fallbackHeader = inject(ListPageHeaderKey, DefaultListPageHeader);
const PageHeaderComp = computed<Component>(() => {
  const loader = registry[route.path.toLowerCase()]?.ListPageHeader;
  return loader ? defineAsyncComponent(loader as () => Promise<{ default: Component }>) : fallbackHeader;
});
/** 可视化声明按 zone 分流：上方卡片（内联/独立）、上方图表、下方卡片与图表。 */
const topCards = (ctx: { cards?: { value?: CubeCardItem[] } }) => pickZone<CubeCardItem>(ctx.cards?.value, 'top');
const toolbarCards = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar !== false);
const cardBoard = (ctx: { cards?: { value?: CubeCardItem[] } }) =>
  topCards(ctx).filter((item) => item.layout?.toolbar === false);
const topCharts = (ctx: { charts?: { value?: CubeChartItem[] } }) =>
  pickZone<CubeChartItem>(ctx.charts?.value, 'top');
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
