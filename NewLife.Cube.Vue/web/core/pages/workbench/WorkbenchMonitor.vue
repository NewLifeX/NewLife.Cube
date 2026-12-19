<script setup lang="ts">
/**
 * 工作台性能监控卡
 *
 * 消费 `Admin/Index/MonitorData` 的累计快照，用轻量 SVG 绘制 CPU / 内存两条曲线与面积填充。
 * 不引入 ECharts：工作台只需要两条 0-100 的百分比曲线，SVG 足够且不增加首屏体积。
 */
import { computed, ref, useId } from 'vue';
import { useI18n } from 'vue-i18n';
import { Refresh } from '@element-plus/icons-vue';
import type { MonitorPoint } from '../../types/workbench';
import {
  buildSparkArea,
  buildSparkPath,
  buildTimeTicks,
  formatMemory,
  formatPercent,
  nearestPointIndex,
} from './chart';

defineOptions({ name: 'WorkbenchMonitor' });

interface Props {
  /** 累计监控点，按时间升序 */
  points?: MonitorPoint[];
  /** 自动刷新间隔（秒） */
  seconds?: number;
}

const props = withDefaults(defineProps<Props>(), { points: () => [], seconds: 5 });

const emit = defineEmits<{
  refresh: [];
}>();

const { t } = useI18n();

const CHART_WIDTH = 600;
const CHART_HEIGHT = 160;
const GRID_LINES = [25, 50, 75];
const Y_TICKS = [100, 75, 50, 25, 0];

const chartId = useId();
const cpuGradientId = `${chartId}-cpu-fill`;
const memoryGradientId = `${chartId}-memory-fill`;

const latest = computed(() => props.points[props.points.length - 1] ?? null);
const cpuPath = computed(() =>
  buildSparkPath(
    props.points.map((item) => item.cpu),
    CHART_WIDTH,
    CHART_HEIGHT,
  ),
);
const memoryPath = computed(() =>
  buildSparkPath(
    props.points.map((item) => item.memory),
    CHART_WIDTH,
    CHART_HEIGHT,
  ),
);
const cpuArea = computed(() =>
  buildSparkArea(
    props.points.map((item) => item.cpu),
    CHART_WIDTH,
    CHART_HEIGHT,
  ),
);
const memoryArea = computed(() =>
  buildSparkArea(
    props.points.map((item) => item.memory),
    CHART_WIDTH,
    CHART_HEIGHT,
  ),
);
const timeTicks = computed(() => buildTimeTicks(props.points.map((item) => item.label)));

/** 悬停读数：指针所在的监控点下标 */
const hoverIndex = ref<number | null>(null);
const hovered = computed<MonitorPoint | null>(() => {
  if (hoverIndex.value === null) return null;
  return props.points[hoverIndex.value] ?? null;
});
const hoverPercent = computed(() => {
  if (hoverIndex.value === null || props.points.length <= 1) return 50;
  return (hoverIndex.value / (props.points.length - 1)) * 100;
});
const hoverTop = computed(() => {
  if (!hovered.value) return 0;
  return 100 - Math.max(hovered.value.cpu, hovered.value.memory);
});

function onPointerMove(event: PointerEvent): void {
  const host = event.currentTarget as HTMLElement | null;
  if (!host) return;

  const rect = host.getBoundingClientRect();
  const index = nearestPointIndex(event.clientX - rect.left, rect.width, props.points.length);
  hoverIndex.value = index >= 0 ? index : null;
}

function clearHover(): void {
  hoverIndex.value = null;
}
</script>

<template>
  <div class="wb-monitor" data-cy="workbench-monitor">
    <div class="wb-monitor-bar">
      <div class="wb-monitor-legend">
        <span class="wb-legend-item">
          <i class="wb-legend-dot wb-legend-dot--cpu" aria-hidden="true"></i>
          CPU
          <b>{{ latest ? formatPercent(latest.cpu) : '-' }}</b>
        </span>
        <span class="wb-legend-item">
          <i class="wb-legend-dot wb-legend-dot--mem" aria-hidden="true"></i>
          {{ t('workbench.memory') }}
          <b>{{ latest ? formatPercent(latest.memory) : '-' }}</b>
        </span>
        <span class="wb-monitor-memory">{{ formatMemory(latest?.memUsed, latest?.memTotal) }}</span>
      </div>

      <div class="wb-monitor-meta">
        <span class="wb-monitor-live">
          <i class="wb-live-dot" aria-hidden="true"></i>
          {{ t('workbench.monitorLive', { seconds }) }}
        </span>
        <el-button link type="primary" size="small" @click="emit('refresh')">
          <el-icon :size="12" aria-hidden="true"><Refresh /></el-icon>
          <span>{{ t('grid.refresh') }}</span>
        </el-button>
      </div>
    </div>

    <div v-if="points.length" class="wb-chart">
      <div class="wb-chart-y" aria-hidden="true">
        <span v-for="tick in Y_TICKS" :key="tick">{{ tick }}%</span>
      </div>

      <div class="wb-chart-plot">
        <svg
          class="wb-chart-svg"
          viewBox="0 0 600 160"
          preserveAspectRatio="none"
          role="img"
          :aria-label="t('workbench.monitorChartLabel')"
        >
          <defs>
            <linearGradient :id="cpuGradientId" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" class="wb-chart-stop wb-chart-stop--cpu" />
              <stop offset="100%" class="wb-chart-stop wb-chart-stop--fade" />
            </linearGradient>
            <linearGradient :id="memoryGradientId" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" class="wb-chart-stop wb-chart-stop--mem" />
              <stop offset="100%" class="wb-chart-stop wb-chart-stop--fade" />
            </linearGradient>
          </defs>

          <line
            v-for="ratio in GRID_LINES"
            :key="ratio"
            class="wb-chart-grid"
            x1="0"
            :y1="(CHART_HEIGHT * ratio) / 100"
            x2="600"
            :y2="(CHART_HEIGHT * ratio) / 100"
          />
          <line class="wb-chart-grid wb-chart-grid--base" x1="0" y1="160" x2="600" y2="160" />

          <path class="wb-chart-area" :d="memoryArea" :fill="`url(#${memoryGradientId})`" />
          <path class="wb-chart-area" :d="cpuArea" :fill="`url(#${cpuGradientId})`" />
          <path class="wb-chart-line wb-chart-line--mem" :d="memoryPath" />
          <path class="wb-chart-line wb-chart-line--cpu" :d="cpuPath" />
        </svg>

        <template v-if="latest">
          <span
            class="wb-chart-dot wb-chart-dot--mem"
            :style="{ top: `${100 - latest.memory}%` }"
            aria-hidden="true"
          ></span>
          <span
            class="wb-chart-dot wb-chart-dot--cpu"
            :style="{ top: `${100 - latest.cpu}%` }"
            aria-hidden="true"
          ></span>
        </template>

        <div
          class="wb-chart-hover"
          aria-hidden="true"
          @pointermove="onPointerMove"
          @pointerleave="clearHover"
        ></div>

        <template v-if="hovered">
          <span class="wb-chart-guide" :style="{ left: `${hoverPercent}%` }" aria-hidden="true"></span>
          <span
            class="wb-chart-hover-dot wb-chart-hover-dot--mem"
            :style="{ left: `${hoverPercent}%`, top: `${100 - hovered.memory}%` }"
            aria-hidden="true"
          ></span>
          <span
            class="wb-chart-hover-dot wb-chart-hover-dot--cpu"
            :style="{ left: `${hoverPercent}%`, top: `${100 - hovered.cpu}%` }"
            aria-hidden="true"
          ></span>
          <div
            class="wb-chart-tooltip"
            :style="{
              left: `clamp(62px, ${hoverPercent}%, calc(100% - 62px))`,
              top: `clamp(54px, ${hoverTop}%, 100%)`,
            }"
            aria-hidden="true"
          >
            <strong>{{ hovered.label }}</strong>
            <span>
              <span class="wb-chart-tooltip-key wb-chart-tooltip-key--cpu"><i></i>CPU</span>
              <b>{{ formatPercent(hovered.cpu) }}</b>
            </span>
            <span>
              <span class="wb-chart-tooltip-key wb-chart-tooltip-key--mem">
                <i></i>{{ t('workbench.memory') }}
              </span>
              <b>{{ formatPercent(hovered.memory) }}</b>
            </span>
          </div>
        </template>
      </div>

      <div class="wb-chart-x" aria-hidden="true">
        <span
          v-for="tick in timeTicks"
          :key="tick.index"
          class="wb-chart-tick"
          :style="{ left: `${tick.percent}%`, transform: `translateX(-${tick.percent}%)` }"
        >
          {{ tick.label }}
        </span>
      </div>
    </div>

    <el-empty v-else :image-size="48" :description="t('workbench.waitingMonitorData')" />
  </div>
</template>

<style lang="scss" scoped>
.wb-monitor {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
}

.wb-monitor-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 6px 16px;
  margin-bottom: 8px;
}

.wb-monitor-legend {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px 16px;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
}

.wb-legend-item {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  white-space: nowrap;
}

.wb-legend-item b {
  color: var(--el-text-color-primary);
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.wb-legend-dot {
  display: inline-block;
  width: 6px;
  height: 6px;
  border-radius: 50%;
}

.wb-legend-dot--cpu {
  background: var(--wb-chart-cpu);
}

.wb-legend-dot--mem {
  background: var(--wb-chart-mem);
}

.wb-monitor-memory {
  color: var(--el-text-color-placeholder);
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.wb-monitor-meta {
  display: inline-flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px 8px;
  color: var(--el-text-color-secondary);
  font-size: 11px;
}

.wb-monitor-live {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  white-space: nowrap;
}

.wb-live-dot {
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: var(--el-color-success);
  box-shadow: 0 0 0 2.5px color-mix(in srgb, var(--el-color-success) 16%, transparent);
}

.wb-chart {
  display: grid;
  flex: 1 1 auto;
  grid-template-columns: auto minmax(0, 1fr);
  grid-template-rows: minmax(0, 1fr) 18px;
  column-gap: 10px;
  row-gap: 2px;
  height: 196px;
  min-height: 150px;
}

.wb-chart-y {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  grid-column: 1;
  grid-row: 1;
  padding: 1px 0;
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  font-variant-numeric: tabular-nums;
  line-height: 1;
  text-align: right;
  white-space: nowrap;
}

.wb-chart-plot {
  position: relative;
  grid-column: 2;
  grid-row: 1;
  min-width: 0;
  min-height: 0;
}

.wb-chart-svg {
  display: block;
  width: 100%;
  height: 100%;
  overflow: visible;
}

.wb-chart-grid {
  stroke: var(--el-border-color-lighter);
  stroke-width: 1;
  stroke-dasharray: 3 4;
  vector-effect: non-scaling-stroke;
}

.wb-chart-grid--base {
  stroke: var(--el-border-color-light);
  stroke-dasharray: none;
}

.wb-chart-line {
  fill: none;
  stroke-width: 2;
  stroke-linecap: round;
  stroke-linejoin: round;
  vector-effect: non-scaling-stroke;
}

.wb-chart-line--cpu {
  stroke: var(--wb-chart-cpu);
}

.wb-chart-line--mem {
  stroke: var(--wb-chart-mem);
}

.wb-chart-area {
  stroke: none;
}

.wb-chart-stop--cpu {
  stop-color: var(--wb-chart-cpu-fill);
}

.wb-chart-stop--mem {
  stop-color: var(--wb-chart-mem-fill);
}

.wb-chart-stop--fade {
  stop-color: transparent;
}

.wb-chart-dot {
  position: absolute;
  right: -3px;
  width: 7px;
  height: 7px;
  border: 1px solid var(--el-bg-color);
  border-radius: 50%;
  box-sizing: border-box;
  transform: translateY(-50%);
}

.wb-chart-dot--cpu {
  background: var(--wb-chart-cpu);
}

.wb-chart-dot--mem {
  background: var(--wb-chart-mem);
}

.wb-chart-hover {
  position: absolute;
  z-index: 2;
  inset: 0;
  cursor: crosshair;
}

.wb-chart-guide {
  position: absolute;
  z-index: 3;
  top: 0;
  bottom: 0;
  border-left: 1px dashed var(--el-border-color-dark);
  pointer-events: none;
}

.wb-chart-hover-dot {
  position: absolute;
  z-index: 3;
  width: 8px;
  height: 8px;
  border: 2px solid var(--el-bg-color);
  border-radius: 50%;
  box-sizing: border-box;
  transform: translate(-50%, -50%);
  pointer-events: none;
}

.wb-chart-hover-dot--cpu {
  background: var(--wb-chart-cpu);
}

.wb-chart-hover-dot--mem {
  background: var(--wb-chart-mem);
}

.wb-chart-tooltip {
  position: absolute;
  z-index: 4;
  min-width: 112px;
  padding: 8px 10px;
  border-radius: 9px;
  background: var(--wb-tooltip-bg);
  box-shadow: var(--wb-shadow-pop);
  color: var(--wb-tooltip-text);
  font-size: 11px;
  line-height: 1.7;
  pointer-events: none;
  transform: translate(-50%, calc(-100% - 12px));
  white-space: nowrap;
}

.wb-chart-tooltip strong {
  display: block;
  margin-bottom: 2px;
  font-size: 10px;
  font-weight: 500;
  opacity: 0.68;
}

.wb-chart-tooltip > span {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.wb-chart-tooltip-key {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.wb-chart-tooltip-key i {
  display: inline-block;
  width: 5px;
  height: 5px;
  border-radius: 50%;
}

.wb-chart-tooltip-key--cpu i {
  background: var(--wb-chart-cpu);
}

.wb-chart-tooltip-key--mem i {
  background: var(--wb-chart-mem);
}

.wb-chart-tooltip b {
  font-variant-numeric: tabular-nums;
}

.wb-chart-x {
  position: relative;
  grid-column: 2;
  grid-row: 2;
  height: 18px;
}

.wb-chart-tick {
  position: absolute;
  top: 3px;
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  font-variant-numeric: tabular-nums;
  line-height: 1;
  white-space: nowrap;
}

.wb-monitor :deep(.el-empty) {
  padding: 18px 0;
}

@media (max-width: 760px) {
  .wb-chart {
    height: 190px;
  }

  .wb-monitor-bar {
    align-items: flex-start;
    flex-direction: column;
  }
}
</style>
