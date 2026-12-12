<!--
  服务器信息。元数据表达不了会话、缓存、进程模块和程序集，因此整页自定义。

  布局参考 ACE：一屏看完主要信息，细节（服务器变量、会话、进程模块、程序集）点按钮开弹层。
  指标名称一律走前端词表，后端只下发原始值，避免出现 Path / Host / IsServerGC 这类未翻译字段名。
-->
<template>
  <div v-loading="loading" class="server-page">
    <div class="page-header">
      <h1>{{ t('serverInfo.title') }}</h1>
      <div class="page-header__actions">
        <ListChartButton v-if="model" api="Admin/Index" :items="model.visual?.charts ?? []" />
        <el-button :loading="loading" @click="load">{{ t('serverInfo.retry') }}</el-button>
      </div>
    </div>

    <el-alert v-if="denied" :title="t('serverInfo.noPermission')" type="warning" show-icon :closable="false" />
    <el-alert v-else-if="error" :title="error" type="error" show-icon :closable="false" />

    <template v-else-if="model">
      <CardRow
        v-if="model.visual?.cards.length"
        api="Admin/Index"
        :items="model.visual.cards"
        :charts="model.visual.charts"
      />
      <ChartBoard v-if="model.visual?.charts.length" api="Admin/Index" :items="model.visual.charts" />

      <!-- 一屏概览：系统、主机、操作系统、处理器、内存、时间 -->
      <div class="server-grid">
        <section v-for="group in overviewGroups" :key="group.key" class="server-group">
          <h2 class="server-group__title">
            <el-icon><component :is="group.icon" /></el-icon>{{ group.title }}
          </h2>
          <dl class="server-facts">
            <template v-for="fact in group.facts" :key="fact.label">
              <dt>{{ fact.label }}</dt>
              <dd :title="fact.title || undefined">{{ fact.value || '-' }}</dd>
            </template>
          </dl>
        </section>
      </div>

      <!-- 细节入口：点按钮开弹层，主体信息不再被长列表挤走 -->
      <div class="server-actions">
        <el-button v-for="action in detailActions" :key="action.key" @click="openDetail(action)">
          {{ action.label }}<span class="server-actions__count">（{{ action.count }}）</span>
        </el-button>
      </div>

      <el-dialog
        v-model="detailVisible"
        :title="activeDetail?.label ?? ''"
        width="900px"
        destroy-on-close
        append-to-body
      >
        <el-empty v-if="!activeDetail?.rows.length" :description="t('serverInfo.empty')" />
        <el-table v-else :data="activeDetail.rows" size="small" max-height="60vh" border>
          <el-table-column
            v-for="column in activeDetail.columns"
            :key="column.prop"
            :prop="column.prop"
            :label="column.label"
            :min-width="column.minWidth ?? 120"
            show-overflow-tooltip
          />
        </el-table>
      </el-dialog>
    </template>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import {
  Calendar,
  Connection,
  Cpu,
  DataBoard,
  Monitor,
  Odometer,
} from '@element-plus/icons-vue';
import { loadServerPage, readHttpStatus, type ServerPageModel } from './serverInfo.logic';
import CardRow from '@newlifex/cube-vue/core/views/components/CardRow.vue';
import ChartBoard from '@newlifex/cube-vue/core/views/components/ChartBoard.vue';
import ListChartButton from '@newlifex/cube-vue/core/views/components/ListChartButton.vue';

const { t } = useI18n();
const loading = ref(false);
const error = ref('');
const denied = ref(false);
const model = ref<ServerPageModel | null>(null);

interface Fact {
  label: string;
  value: string;
  /** 悬停提示，如完整路径 */
  title?: string;
}

interface FactGroup {
  key: string;
  title: string;
  icon: unknown;
  facts: Fact[];
}

interface DetailAction {
  key: string;
  label: string;
  count: number;
  columns: { prop: string; label: string; minWidth?: number }[];
  rows: Record<string, string>[];
}

/** 内存按 MB 千分位展示 */
const mb = (value: unknown): string => `${Number(value ?? 0).toLocaleString()} MB`;

/** 后端 cpuRate 是 0~1 的小数 */
const formatPercent = (value: unknown): string => {
  const rate = Number(value ?? 0);
  return Number.isFinite(rate) ? `${(rate * 100).toFixed(1)}%` : '';
};

const overviewGroups = computed<FactGroup[]>(() => {
  const system = model.value?.system ?? {};

  return [
    {
      key: 'system',
      title: t('serverInfo.groupSystem'),
      icon: Monitor,
      facts: [
        { label: t('serverInfo.system'), value: system.system ?? '', title: system.system },
        { label: t('serverInfo.path'), value: system.path ?? '', title: system.path },
        { label: t('serverInfo.application'), value: system.application ?? '' },
        { label: t('serverInfo.version'), value: system.version ?? '' },
        { label: t('serverInfo.dotnetVersion'), value: system.runtimeVersion ?? '' },
      ],
    },
    {
      key: 'host',
      title: t('serverInfo.groupHost'),
      icon: Connection,
      facts: [
        { label: t('serverInfo.host'), value: system.host ?? '' },
        { label: t('serverInfo.local'), value: system.local ?? '' },
        { label: t('serverInfo.remote'), value: system.remote ?? '' },
        { label: t('serverInfo.real'), value: system.real ?? '' },
        { label: t('serverInfo.machineUser'), value: system.machineUser ?? '' },
      ],
    },
    {
      key: 'os',
      title: t('serverInfo.groupOs'),
      icon: Odometer,
      facts: [
        { label: t('serverInfo.os'), value: system.os ?? '' },
        { label: t('serverInfo.osVersion'), value: system.osVersion ?? '' },
        { label: t('serverInfo.machineProduct'), value: system.machineProduct ?? '' },
        { label: t('serverInfo.machineId'), value: system.machineId ?? '' },
      ],
    },
    {
      key: 'cpu',
      title: t('serverInfo.groupCpu'),
      icon: Cpu,
      facts: [
        { label: t('serverInfo.processor'), value: system.processor ?? '' },
        { label: t('serverInfo.processorCount'), value: system.processorCount ?? '' },
        { label: t('serverInfo.cpuRate'), value: formatPercent(system.cpuRate) },
        { label: t('serverInfo.temperature'), value: Number(system.temperature ?? 0) > 0 ? `${system.temperature} ℃` : '-' },
      ],
    },
    {
      key: 'memory',
      title: t('serverInfo.groupMemory'),
      icon: DataBoard,
      facts: [
        { label: t('serverInfo.totalMemory'), value: mb(system.totalMemory) },
        { label: t('serverInfo.availableMemory'), value: mb(system.availableMemory) },
        { label: t('serverInfo.workingSet'), value: mb(system.workingSet) },
        { label: t('serverInfo.privateMemory'), value: mb(system.privateMemory) },
        { label: t('serverInfo.gcMemory'), value: mb(system.gcMemory) },
      ],
    },
    {
      key: 'time',
      title: t('serverInfo.groupTime'),
      icon: Calendar,
      facts: [
        { label: t('serverInfo.serverTime'), value: system.serverTime ?? '' },
        { label: t('serverInfo.openTime'), value: system.openTime ?? '' },
        { label: t('serverInfo.processSeconds'), value: system.processSeconds ? `${system.processSeconds} s` : '' },
        { label: t('serverInfo.startedAt'), value: system.startedAt ?? '' },
        { label: t('serverInfo.gc'), value: system.gc ?? '', title: system.gc },
      ],
    },
  ];
});

const detailActions = computed<DetailAction[]>(() => {
  const m = model.value;
  if (!m) return [];
  return [
    {
      key: 'variables',
      label: t('serverInfo.variables'),
      count: m.headers.length + m.requestInfo.length,
      columns: [
        { prop: 'name', label: t('serverInfo.name') },
        { prop: 'value', label: t('serverInfo.value'), minWidth: 240 },
      ],
      rows: [...m.headers, ...m.requestInfo],
    },
    {
      key: 'sessions',
      label: t('serverInfo.session'),
      count: m.sessions.length,
      columns: [
        { prop: 'name', label: t('serverInfo.name') },
        { prop: 'value', label: t('serverInfo.value'), minWidth: 240 },
      ],
      rows: m.sessions,
    },
    {
      key: 'modules',
      label: t('serverInfo.modules'),
      count: m.modules.length,
      columns: [
        { prop: 'name', label: t('serverInfo.fileName') },
        { prop: 'companyName', label: t('serverInfo.companyName'), minWidth: 180 },
        { prop: 'fileName', label: t('serverInfo.fullPath'), minWidth: 280 },
      ],
      rows: m.modules,
    },
    {
      key: 'assemblies',
      label: t('serverInfo.assemblies'),
      count: m.assemblies.length,
      columns: [
        { prop: 'name', label: t('serverInfo.assemblyName') },
        { prop: 'title', label: t('serverInfo.title'), minWidth: 160 },
        { prop: 'fileVersion', label: t('serverInfo.fileVersion') },
        { prop: 'version', label: t('serverInfo.assemblyVersion'), minWidth: 160 },
        { prop: 'compileTime', label: t('serverInfo.compileTime'), minWidth: 170 },
      ],
      rows: m.assemblies,
    },
  ];
});

const detailVisible = ref(false);
const activeDetail = ref<DetailAction | null>(null);

function openDetail(action: DetailAction): void {
  activeDetail.value = action;
  detailVisible.value = true;
}

async function load(): Promise<void> {
  loading.value = true;
  error.value = '';
  denied.value = false;
  try {
    model.value = await loadServerPage();
  } catch (err) {
    model.value = null;
    if (readHttpStatus(err) === 403) denied.value = true;
    else error.value = t('serverInfo.loadFailed');
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void load();
});
</script>

<style scoped>
.server-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 16px;
}

.page-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.page-header h1 {
  margin: 0;
  font-size: 22px;
  color: var(--el-text-color-primary);
}

.page-header__actions {
  display: flex;
  align-items: center;
  gap: 8px;
}

/* 概览分块：宽屏多列、手机单列，保证一屏看完主要信息 */
.server-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(min(320px, 100%), 1fr));
  gap: 12px;
}

.server-group {
  padding: 12px 16px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-bg-color);
}

.server-group__title {
  display: flex;
  align-items: center;
  gap: 6px;
  margin: 0 0 10px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.server-facts {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  gap: 6px 12px;
  margin: 0;
  font-size: 13px;
}

.server-facts dt {
  color: var(--el-text-color-secondary);
  white-space: nowrap;
}

.server-facts dd {
  margin: 0;
  min-width: 0;
  color: var(--el-text-color-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.server-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.server-actions__count {
  margin-left: 2px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
</style>
