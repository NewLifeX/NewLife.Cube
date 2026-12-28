<script setup lang="ts">
/**
 * 数字卡片行
 *
 * 按 `meta.cards` 渲染 4~6 个指标卡：值由后端格式化，环比颜色由后端给出语义（哪边算好）。
 * 同一 `url` 的卡片合并为一次 `stats` 请求；`refresh` 秒轮询。
 * 卡片声明了 `chart` 时点击打开对应图表弹窗，优先于跳转链接；
 * 跳转链接在新浏览器标签打开，保留当前列表和已打开的应用内页签。
 */
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { TrendCharts } from '@element-plus/icons-vue';
import request from '../../utils/request';
import { useCardCharts } from '../../composables/useCardCharts';
import { openLink } from '../../utils/navigation';
import CardIcon from './CardIcon';
import type { CubeCardItem, CubeCardValue, CubeChartItem } from '../../engine/types';
import { cardUrl, layoutStyle, mergeQuery, resolveCardLink, stripQuery, unwrapData } from '../../utils/visual';

const ChartDialog = defineAsyncComponent(() => import('./ListChartDialog.vue'));

const props = withDefaults(
  defineProps<{
    items?: CubeCardItem[];
    /** 实体前缀 */
    api?: string;
    /** 页面查询条件 */
    query?: Record<string, unknown>;
    /** 页面图表声明。卡片声明了 `chart` 时点卡片打开对应图表 */
    charts?: CubeChartItem[];
    /** 紧凑模式：放在工具栏一行内的小卡片 */
    compact?: boolean;
  }>(),
  { items: () => [], api: '', query: undefined, charts: () => [], compact: false },
);

const { t } = useI18n();
const values = ref<Record<string, CubeCardValue>>({});
const loading = ref(false);
const initial = ref(Boolean(props.api));
const failed = ref<boolean | null>(null);

let timer: number | undefined;
let failures = 0;
let inflight = false;
let pending = false;
let latest = 0;

const visibleCards = computed(() => props.items ?? []);
/** 卡片点开的图表。`card.chart` 指向 `meta.charts` 里的图表标识 */
const cardCharts = useCardCharts(
  () => props.api,
  () => props.charts,
  () => props.query,
);
/** 卡片按 url 分组：同一组只发一次请求 */
const groups = computed(() => {
  const map = new Map<string, CubeCardItem[]>();
  for (const item of visibleCards.value) {
    if (!props.api || item.value != null) continue;
    const url = cardUrl(props.api, item);
    map.set(url, [...(map.get(url) ?? []), item]);
  }
  return [...map.keys()];
});
const refreshSeconds = computed(() => {
  const list = visibleCards.value.filter((item) => (item.refresh ?? 0) > 0).map((item) => item.refresh!);
  return list.length ? Math.min(...list) : 0;
});

function stopTimer() {
  if (timer !== undefined) {
    window.clearTimeout(timer);
    timer = undefined;
  }
}

function scheduleNext() {
  stopTimer();
  if (refreshSeconds.value <= 0 || document.hidden) return;
  const delay = failures > 0 ? Math.min(20000, 5000 * 2 ** (failures - 1)) : refreshSeconds.value * 1000;
  timer = window.setTimeout(() => void load(), delay);
}

async function load(): Promise<void> {
  if (groups.value.length === 0) return;
  if (inflight) {
    pending = true;
    return;
  }
  inflight = true;
  initial.value = true;
  loading.value = true;
  const requestId = ++latest;
  try {
    const urls = groups.value;
    const query = JSON.parse(JSON.stringify(props.query ?? {})) as Record<string, unknown>;
    const results = await Promise.allSettled(
      urls.map((url) => request.get(stripQuery(url), { params: mergeQuery(query, url) })),
    );
    if (requestId !== latest) return;
    const merged: Record<string, CubeCardValue> = {};
    let ok = false;
    for (const res of results) {
      if (res.status !== 'fulfilled') continue;
      ok = true;
      const row = unwrapData<Record<string, CubeCardValue>>(res.value);
      if (row && typeof row === 'object' && !Array.isArray(row)) Object.assign(merged, row);
    }
    if (ok) {
      values.value = merged;
      failed.value = null;
      failures = 0;
    } else {
      failed.value = true;
      failures++;
    }
  } finally {
    loading.value = false;
    initial.value = false;
    inflight = false;
    if (pending) {
      pending = false;
      void load();
    } else {
      scheduleNext();
    }
  }
}

function display(item: CubeCardItem): CubeCardValue {
  if (item.value != null) return { value: item.value };
  return values.value[item.key] ?? {};
}

function onClick(item: CubeCardItem) {
  // 卡片绑定了图表：点开图表弹层看趋势，不跳页面
  if (cardCharts.hasChart(item)) {
    void cardCharts.open(item);
    return;
  }
  const link = resolveCardLink(item.link ?? display(item).url, values.value);
  if (link) openLink(link, { newTab: true });
}

function onVisibilityChange() {
  if (document.hidden) {
    stopTimer();
  } else {
    void load();
  }
}

onMounted(() => {
  void load();
  document.addEventListener('visibilitychange', onVisibilityChange);
});

onBeforeUnmount(() => {
  document.removeEventListener('visibilitychange', onVisibilityChange);
  stopTimer();
});

watch(
  () => groups.value.join('|'),
  () => void load(),
);
const queryText = computed(() => JSON.stringify(props.query ?? {}));
watch(queryText, () => {
  values.value = {};
  failed.value = null;
  initial.value = Boolean(props.api);
  void load();
}, { flush: 'post' });
</script>

<template>
  <div v-if="visibleCards.length" class="cv-cards" :class="{ 'cv-cards--compact': compact }">
    <div
      v-for="item in visibleCards"
      :key="item.key"
      class="cv-cards__item"
      :class="{ 'is-link': cardCharts.hasChart(item) || Boolean(item.link || display(item).url) }"
      :style="layoutStyle(item.layout)"
      :role="cardCharts.hasChart(item) || Boolean(item.link || display(item).url) ? 'button' : undefined"
      :tabindex="cardCharts.hasChart(item) || Boolean(item.link || display(item).url) ? 0 : undefined"
      :title="failed ? t('chart.loadFailed') : item.title"
      @click="onClick(item)"
      @keydown.enter.self="onClick(item)"
    >
      <div class="cv-cards__icon" :style="{ backgroundColor: item.color || 'var(--el-color-primary)' }">
        <el-icon v-if="item.icon" :size="compact ? 11 : 18"><CardIcon :name="item.icon" /></el-icon>
      </div>
      <div class="cv-cards__main">
        <div class="cv-cards__title" :title="failed ? t('chart.loadFailed') : (item.title || item.key)">
          {{ item.title || item.key }}
        </div>
        <div class="cv-cards__value">
          <template v-if="display(item).value != null">{{ display(item).value }}</template>
          <span v-else-if="failed" class="cv-cards__value--error" role="alert">
            <el-button link type="primary" :title="t('chart.loadFailed')" :loading="loading" @click.stop="load">{{ t('grid.retryList') }}</el-button>
          </span>
          <el-skeleton v-else-if="(loading || initial) && item.value == null" :rows="0" animated class="cv-cards__skeleton" />
          <template v-else>0</template>
          <span v-if="display(item).change" class="cv-cards__change" :class="display(item).changeType">
            {{ display(item).change }}
          </span>
        </div>
      </div>
      <!-- 绑定了图表的卡片给出「点开看图表」提示，避免用户不知道卡片可点 -->
      <el-icon
        v-if="cardCharts.hasChart(item)"
        class="cv-cards__chevron"
        :class="{ 'is-loading': cardCharts.loadingKey.value === item.key }"
      >
        <TrendCharts />
      </el-icon>
    </div>
  </div>

  <ChartDialog
    v-model:visible="cardCharts.visible.value"
    :charts="cardCharts.entries.value"
    :failed="cardCharts.failed.value === true"
  />
</template>

<style scoped>
.cv-cards {
  display: grid;
  grid-template-columns: repeat(24, minmax(0, 1fr));
  gap: 12px;
  margin-bottom: 16px;
}
.cv-cards--compact {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
  overflow: visible;
  flex: 0 1 auto;
  min-width: 0;
  max-width: 100%;
  margin-bottom: 0;
}
.cv-cards--compact > * {
  grid-column: auto !important;
  grid-row: auto !important;
}
.cv-cards--compact .cv-cards__item {
  flex: 0 0 auto;
  min-width: 0;
  height: 28px;
  padding: 0 8px;
  gap: 5px;
  border-radius: 999px;
  box-sizing: border-box;
}
.cv-cards--compact .cv-cards__icon {
  width: 18px;
  height: 18px;
  border-radius: 50%;
}
.cv-cards--compact .cv-cards__main {
  display: flex;
  flex-direction: row;
  align-items: baseline;
  gap: 5px;
  flex: 0 1 auto;
  min-width: 0;
}
.cv-cards--compact .cv-cards__title {
  flex: 0 1 auto;
  min-width: 0;
  max-width: 8em;
  font-size: 11px;
  line-height: 16px;
}
.cv-cards--compact .cv-cards__value {
  flex: none;
  display: inline-flex;
  align-items: baseline;
  gap: 3px;
  margin-top: 0;
  font-size: 13px;
  line-height: 18px;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}
.cv-cards--compact .cv-cards__change {
  margin-left: 0;
  font-size: 10px;
}
.cv-cards--compact .cv-cards__chevron {
  font-size: 12px;
}
.cv-cards--compact .cv-cards__skeleton {
  width: 32px;
}
.cv-cards__item {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: var(--el-bg-color);
}
.cv-cards__item.is-link {
  cursor: pointer;
  transition: border-color 0.2s;
}
.cv-cards__item.is-link:hover {
  border-color: var(--el-color-primary);
}
.cv-cards__icon {
  width: 38px;
  height: 38px;
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  color: var(--el-color-white);
}
.cv-cards__main {
  min-width: 0;
  flex: 1;
}
.cv-cards__chevron {
  flex-shrink: 0;
  color: var(--el-text-color-placeholder);
  transition: color 0.2s;
}
.cv-cards__item.is-link:hover .cv-cards__chevron {
  color: var(--el-color-primary);
}
.cv-cards__chevron.is-loading {
  animation: cv-spin 0.8s linear infinite;
}
@keyframes cv-spin {
  to {
    transform: rotate(360deg);
  }
}
.cv-cards__title {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.cv-cards__value {
  margin-top: 4px;
  font-size: 20px;
  font-weight: 600;
  line-height: 24px;
  color: var(--el-text-color-primary);
}
.cv-cards__value--error {
  font-size: 12px;
  font-weight: 400;
}
.cv-cards__skeleton {
  width: 60px;
}
.cv-cards__change {
  margin-left: 6px;
  font-size: 12px;
  font-weight: 400;
}
.cv-cards__change.up {
  color: var(--el-color-success);
}
.cv-cards__change.down {
  color: var(--el-color-danger);
}
.cv-cards__change.warning {
  color: var(--el-color-warning);
}
@media (max-width: 768px) {
  .cv-cards {
    grid-template-columns: 1fr;
  }
  .cv-cards > * {
    grid-column: 1 / -1 !important;
    grid-row: auto !important;
  }
}
@media (max-width: 760px) {
  .cv-cards--compact {
    flex: 1 1 0;
  }
  .cv-cards--compact .cv-cards__item {
    flex: 0 1 auto;
    max-width: 100%;
  }
}
</style>
