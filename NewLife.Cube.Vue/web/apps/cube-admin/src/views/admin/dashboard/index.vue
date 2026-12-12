<!--
  用户中心看板

  数据完全由后端 /Admin/Dashboard/meta 声明驱动：卡片走 meta.cards，图表走 meta.charts。
  本页只负责布局与欢迎区，不硬编码任何图表数据——这正是多渲染器能并存的前提。

  渲染器：多数图用默认 ECharts，少数图在后端声明 renderer: "antv"，
  由 ChartCard 按名字解析组件；本端不认识的渲染器只坏那一张卡。
-->
<template>
  <div class="dash-page">
    <header class="dash-banner">
      <div class="dash-banner__main">
        <el-avatar :size="44">{{ greetInitial }}</el-avatar>
        <div>
          <h1 class="dash-banner__title">{{ greeting }}</h1>
          <p class="dash-banner__sub">{{ t('dashboard.subtitle') }}</p>
        </div>
      </div>
      <div class="dash-banner__actions">
        <el-button v-if="dialogCharts.length" size="small" @click="dialogVisible = true">
          {{ t('listChart.title') }}
        </el-button>
        <el-button size="small" :icon="Refresh" :loading="refreshing" @click="refresh">
          {{ t('grid.refresh') }}
        </el-button>
      </div>
    </header>

    <CardRow :items="cards" :charts="charts" :api="api" :query="{}" />
    <ChartBoard :items="charts" :api="api" :query="{}" />

    <ListChartDialog v-model="dialogVisible" :items="dialogCharts" :api="api" :query="{}" />
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { Refresh } from '@element-plus/icons-vue';
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';
import ListChartDialog from '@newlifex/cube-vue/core/views/components/ListChartDialog.vue';
import { request } from '@newlifex/cube-vue/core/utils/request';
import { unwrapApiData } from '@newlifex/cube-vue/core/utils/response';
import type { CubeCardItem, CubeChartItem } from '@newlifex/cube-vue/core/engine/types';

const { t, locale } = useI18n();
const api = '/api/Admin/Dashboard';

const cards = ref<CubeCardItem[]>([]);
const charts = ref<CubeChartItem[]>([]);
const dialogVisible = ref(false);
const refreshing = ref(false);

/** 弹窗型图表：ChartBoard 只画 card 模式，dialog 的由按钮唤起 */
const dialogCharts = computed(() => charts.value.filter((e) => (e.mode ?? 'dialog') === 'dialog'));

/** 按时段给问候语；文案走 vue-i18n，跟随语言切换 */
const greeting = computed(() => {
  const hour = new Date().getHours();
  const key =
    hour < 6
      ? 'dashboard.greetNight'
      : hour < 12
        ? 'dashboard.greetMorning'
        : hour < 18
          ? 'dashboard.greetAfternoon'
          : 'dashboard.greetEvening';
  return t(key);
});

const greetInitial = computed(() => greeting.value.slice(0, 1));

async function load() {
  try {
    const res = await request.get('/Admin/Dashboard/meta');
    const body = unwrapApiData<{ cards?: CubeCardItem[]; charts?: CubeChartItem[] }>(res) ?? {};
    cards.value = body.cards ?? [];
    charts.value = body.charts ?? [];
  } catch {
    // 声明取不到时页面保持欢迎区与空图表区，不弹错误打断进入
    cards.value = [];
    charts.value = [];
  }
}

async function refresh() {
  refreshing.value = true;
  try {
    await load();
  } finally {
    refreshing.value = false;
  }
}

onMounted(() => {
  void load();
});

// 显式依赖 locale：切换语言后问候语立即更新，图例由后端按请求语言下发
void locale;
</script>

<style scoped>
.dash-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 16px;
}

.dash-banner {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 16px 20px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-bg-color);
}

.dash-banner__main {
  display: flex;
  align-items: center;
  gap: 14px;
  min-width: 0;
}

.dash-banner__title {
  margin: 0;
  font-size: 20px;
  color: var(--el-text-color-primary);
}

.dash-banner__sub {
  margin: 4px 0 0;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.dash-banner__actions {
  flex-shrink: 0;
  display: flex;
  gap: 8px;
}

@media (max-width: 768px) {
  .dash-banner {
    flex-direction: column;
    align-items: flex-start;
  }
}
</style>
