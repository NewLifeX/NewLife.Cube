<script setup lang="ts">
/**
 * CubeTable 搜索区（独立筛选卡内）
 *
 * 栅格（`.cts-grid`）：关键字带标签固定第一格，日期区间默认紧随其后，其余条件收起进「更多」；
 * 动作格（查询 + 重置 + 更多/收起）固定在右侧；展开态条件铺进后续行。
 * 条件由 `meta` 元数据生成（业务页也可用 `#advanced` 整块替换成自己的表单）。
 * 状态与动作全部落在引擎上：`ctx.keyword` / `ctx.searchModel` / `ctx.search()` / `ctx.resetSearch()`。
 */
import { computed, ref, useSlots, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { ArrowDown, ArrowUp, QuestionFilled, Search } from '@element-plus/icons-vue';
import LovSelect from '../LovSelect/index.vue';
import AreaSelect from '../AreaSelect/index.vue';
import UserSearchSelect from '../UserSearchSelect.vue';
import MapSelect from '../MapSelect.vue';
import { areaLevel } from '../../utils/fieldControl';
import { buildSearchControls, countActiveHiddenSearch, showSearchToggle } from './cubeTable.logic';
import { resolveFieldRenderer } from '../../engine/fieldRenderers';
import type { CubeEngineContext } from '../../engine/types';
import type { FieldMeta } from '../../types/field';
import type { CubeSearchControl } from './types';

const props = withDefaults(
  defineProps<{
    ctx: CubeEngineContext;
    /** 关键字占位文案 */
    placeholder?: string;
    /** 展示形态：默认网格，或嵌入列表工具栏的紧凑单行 */
    variant?: 'default' | 'toolbar';
  }>(),
  { placeholder: '', variant: 'default' },
);

const { t } = useI18n();

const slots = useSlots();
const keyword = props.ctx.keyword;
const expanded = ref(false);
let userToggled = false;
const controls = computed(() => buildSearchControls(props.ctx.searchFields.value).filter((c) => c.kind !== 'hidden'));
/** 主时间区间：`dtStart/dtEnd` 统一按自然日展示，收起态也固定露出。 */
const isDateControl = (control: CubeSearchControl) =>
  control.key.toLowerCase() === 'dtstart' && ['range', 'dateRange', 'datetimeRange'].includes(control.kind);
const dateControl = computed(() => controls.value.find(isDateControl) ?? null);
const extraControls = computed(() => controls.value.filter((control) => !isDateControl(control)));
const orderedControls = computed(() =>
  dateControl.value ? [dateControl.value, ...extraControls.value] : controls.value,
);
/** 收起态：有自然日区间时固定显示关键字与日期；没有时保持旧口径露出前两个条件。 */
const visibleControls = computed(() => {
  if (expanded.value) return orderedControls.value;
  return dateControl.value ? [dateControl.value] : controls.value.slice(0, 2);
});
const hiddenControls = computed(() => {
  if (expanded.value) return [];
  return dateControl.value ? extraControls.value : controls.value.slice(2);
});
/** 有未展开条件或业务自带面板才给展开入口 */
const showSearchControls = computed(() => {
  if (slots.advanced) return true;
  return dateControl.value ? extraControls.value.length > 0 : showSearchToggle(controls.value.length);
});
/** 收起态被折叠但已经生效的条件数，用于“更多”上的提示 */
const hiddenActiveCount = computed(() =>
  countActiveHiddenSearch(hiddenControls.value, props.ctx.searchModel, 0),
);

// 页面初次加载 / 深链恢复带入了被折叠的条件时自动展开；用户主动收起后不再抢回。
watch(
  hiddenActiveCount,
  (count) => {
    if (!userToggled && count > 0) expanded.value = true;
  },
  { immediate: true },
);

function toggle(): void {
  userToggled = true;
  expanded.value = !expanded.value;
}

/** 只有主日期区间使用单个范围选择器；其他数值/时间范围仍由元数据决定控件形态。 */
const usesDateRangePicker = (control: CubeSearchControl) =>
  isDateControl(control) || (control.kind === 'range' && control.rangeType === 'date');

function dateOnly(value: unknown): string {
  if (value === undefined || value === null) return '';
  const text = String(value);
  return text.length >= 10 ? text.slice(0, 10) : text;
}

/** 日期范围只显示到天；选择后把结束日补到当天 23:59:59，确保后端包含结束日全天。 */
function dateRangeValue(control: CubeSearchControl): [string, string] | null {
  const start = dateOnly(props.ctx.searchModel[control.key]);
  const end = dateOnly(props.ctx.searchModel[endKeyOf(control)]);
  return start || end ? [start, end] : null;
}

function setDateRange(control: CubeSearchControl, value: unknown): void {
  const pair = Array.isArray(value) ? value : [];
  const start = dateOnly(pair[0]);
  const end = dateOnly(pair[1]);
  Object.assign(props.ctx.searchModel, {
    [control.key]: start || undefined,
    [endKeyOf(control)]: end ? `${end} 23:59:59` : undefined,
  });
}

/** 后端下发 view 名时优先交给已注册的字段渲染器，未注册则回退内置控件 */
const fieldRendererOf = (control: CubeSearchControl) => resolveFieldRenderer(control.field);

/** 渲染器回写值：只改搜索模型，是否立即查询仍由用户点「搜索」决定 */
function onRendererValue(control: CubeSearchControl, value: unknown): void {
  // 用 Object.assign 而不是直接下标赋值：后者会被 vue/no-mutating-props 判为改 prop
  Object.assign(props.ctx.searchModel, { [control.key]: value });
}

/** 字段说明（与 FormContent label Tooltip 同口径：FieldMeta.description） */
function fieldDescription(field: FieldMeta): string {
  return (field.description ?? '').trim();
}

/** 区间控件的结束键。后端缺 `end` 时按主时间字段的约定兜底，避免写进名为 `undefined` 的键 */
function endKeyOf(control: CubeSearchControl): string {
  if (control.maxKey) return control.maxKey;
  return control.field.name.toLowerCase() === 'dtstart' ? 'dtEnd' : `${control.field.name}_max`;
}

/** 读区间起点（模板里用，避免直接下标 undefined） */
function startValue(control: CubeSearchControl): string {
  return (props.ctx.searchModel[control.key] as string | undefined) ?? '';
}

/** 读区间终点（模板里用） */
function endValue(control: CubeSearchControl): string {
  return (props.ctx.searchModel[endKeyOf(control)] as string | undefined) ?? '';
}

/** 读数值区间终点（避免模板里的类型断言被 Vue 当成过滤器） */
function endNumberValue(control: CubeSearchControl): number | undefined {
  return props.ctx.searchModel[endKeyOf(control)] as number | undefined;
}

/** 读时间区间终点 */
function endTimeValue(control: CubeSearchControl): string | undefined {
  return props.ctx.searchModel[endKeyOf(control)] as string | undefined;
}

/** 写区间起点 */
function setStart(control: CubeSearchControl, value: unknown): void {
  Object.assign(props.ctx.searchModel, { [control.key]: value ?? undefined });
}

/** 写区间终点 */
function setEnd(control: CubeSearchControl, value: unknown): void {
  Object.assign(props.ctx.searchModel, { [endKeyOf(control)]: value ?? undefined });
}

const fixedEntries = computed(() => Object.entries(props.ctx.fixedQuery?.value ?? {}));
const isFixed = (key: string) => fixedEntries.value.some(([name]) => name.toLowerCase() === key.toLowerCase());
const title = (key: string) => fixedEntries.value.find(([name]) => name.toLowerCase() === key.toLowerCase())?.[1];

// 固定范围显示 URL 原值；该分支不展示允许改写参数的快捷工具栏。
</script>

<template>
  <div class="cts-wrap" :class="{ expanded, 'cts-wrap--toolbar': variant === 'toolbar' }">
    <!-- 整行接管：业务页把搜索条换成自己的布局时用这个 -->
    <slot v-if="!fixedEntries.length" name="bar" :advanced="expanded" :toggle="toggle" :ctx="ctx">
      <!-- 四列栅格：关键字固定最前，条件按元数据铺格，动作格固定在右侧 -->
      <div
        class="cts-grid"
        :class="{
          'cts-grid--solo': !controls.length,
          'cts-grid--expanded': expanded,
          'cts-grid--lead': !expanded && !!dateControl && ctx.hasKeyword,
        }"
      >
        <div v-if="ctx.hasKeyword" class="cts-keyword-cell">
          <span class="cts-label">{{ t('search.keyword') }}</span>
          <el-input
            v-model="keyword"
            class="cts-keyword"
            clearable
            :placeholder="placeholder || t('search.keyword')"
            :aria-label="t('search.keyword')"
            :prefix-icon="Search"
            :disabled="ctx.sharing.value"
            @keyup.enter="ctx.search()"
            @clear="ctx.search()"
          />
        </div>

        <div v-for="c in visibleControls" :key="c.key" class="cts-item cts-cell">
          <span class="cts-label" :title="c.field.displayName || c.field.name">
            <span class="cts-label-text">{{ c.field.displayName || c.field.name }}</span>
            <el-tooltip
              v-if="fieldDescription(c.field)"
              :content="fieldDescription(c.field)"
              placement="top"
              :show-after="200"
            >
              <el-icon class="cts-help" :aria-label="fieldDescription(c.field)" tabindex="0">
                <QuestionFilled />
              </el-icon>
            </el-tooltip>
          </span>

          <div v-if="!isFixed(c.key)" class="cts-item-body">
          <!-- 字段级渲染器：后端声明 view，前端按名注册；未注册时回退内置控件 -->
          <component
            v-if="fieldRendererOf(c)"
            :is="fieldRendererOf(c)?.component"
            v-bind="fieldRendererOf(c)?.props"
            :field="c.field"
            :value="ctx.searchModel[c.key]"
            :model="ctx.searchModel"
            :ctx="ctx"
            @update:value="(v: unknown) => onRendererValue(c, v)"
          />

          <el-date-picker
            v-else-if="usesDateRangePicker(c)"
            :model-value="dateRangeValue(c)"
            class="cts-ctl cts-date-range"
            type="daterange"
            value-format="YYYY-MM-DD"
            unlink-panels
            range-separator="–"
            :start-placeholder="t('search.startDate')"
            :end-placeholder="t('search.endDate')"
            :disabled="ctx.sharing.value"
            @update:model-value="(v: unknown) => setDateRange(c, v)"
          />

          <UserSearchSelect
            v-else-if="c.kind === 'user'"
            v-model="ctx.searchModel[c.key] as number | undefined"
            class="cts-ctl"
          />

          <MapSelect
            v-else-if="c.kind === 'map'"
            v-model="ctx.searchModel[c.key] as number | string | undefined"
            class="cts-ctl"
            :provider="c.field.mapProvider ?? {}"
            :placeholder="String(c.field.displayName ?? c.field.name)"
          />

          <AreaSelect
            v-else-if="c.kind === 'area'"
            v-model="ctx.searchModel[c.key] as number | undefined"
            class="cts-ctl"
            :level="areaLevel(c.field)"
          />

          <el-input
            v-else-if="c.kind === 'text'"
            v-model="ctx.searchModel[c.key] as string"
            class="cts-ctl"
            clearable
            :disabled="ctx.sharing.value"
            @keyup.enter="ctx.search()"
          />

          <el-select
            v-else-if="c.kind === 'dict'"
            v-model="ctx.searchModel[c.key] as string | number | undefined"
            class="cts-ctl"
            clearable
            :disabled="ctx.sharing.value"
            :placeholder="t('search.all')"
          >
            <el-option v-for="o in c.options" :key="String(o.value)" :label="o.label" :value="o.value" />
          </el-select>

          <el-select
            v-else-if="c.kind === 'dictMulti'"
            v-model="ctx.searchModel[c.key] as Array<string | number> | undefined"
            class="cts-ctl"
            multiple
            collapse-tags
            collapse-tags-tooltip
            clearable
            :disabled="ctx.sharing.value"
            :placeholder="t('search.all')"
          >
            <el-option v-for="o in c.options" :key="String(o.value)" :label="o.label" :value="o.value" />
          </el-select>

          <div v-else-if="c.kind === 'numberRange'" class="cts-range">
            <el-input-number
              v-model="ctx.searchModel[c.key] as number"
              :controls="false"
              :placeholder="t('search.minValue')"
              :disabled="ctx.sharing.value"
            />
            <span class="cts-sep">–</span>
            <el-input-number
              :model-value="endNumberValue(c)"
              :controls="false"
              :placeholder="t('search.maxValue')"
              :disabled="ctx.sharing.value"
              @update:model-value="(value: number | undefined) => setEnd(c, value)"
            />
          </div>

          <div v-else-if="c.kind === 'timeRange'" class="cts-range">
            <el-time-picker
              v-model="ctx.searchModel[c.key] as string"
              value-format="HH:mm:ss"
              :placeholder="t('search.from')"
              :disabled="ctx.sharing.value"
            />
            <span class="cts-sep">–</span>
            <el-time-picker
              :model-value="endTimeValue(c)"
              value-format="HH:mm:ss"
              :placeholder="t('search.to')"
              :disabled="ctx.sharing.value"
              @update:model-value="(value: string | undefined) => setEnd(c, value)"
            />
          </div>

          <div v-else-if="c.kind === 'range'" class="cts-range">
            <el-date-picker
              :model-value="startValue(c)"
              :type="c.rangeType === 'date' ? 'date' : 'datetime'"
              :value-format="c.rangeType === 'date' ? 'YYYY-MM-DD' : 'YYYY-MM-DDTHH:mm:ss'"
              :placeholder="t('search.start')"
              :disabled="ctx.sharing.value"
              @update:model-value="(value: unknown) => setStart(c, value)"
            />
            <span class="cts-sep">–</span>
            <el-date-picker
              :model-value="endValue(c)"
              :type="c.rangeType === 'date' ? 'date' : 'datetime'"
              :value-format="c.rangeType === 'date' ? 'YYYY-MM-DD' : 'YYYY-MM-DDTHH:mm:ss'"
              :placeholder="t('search.end')"
              :disabled="ctx.sharing.value"
              @update:model-value="(value: unknown) => setEnd(c, value)"
            />
          </div>

          <el-date-picker
            v-else-if="c.kind === 'dateRange'"
            v-model="ctx.searchModel[c.key] as [string, string] | null"
            class="cts-ctl"
            type="daterange"
            value-format="YYYY-MM-DD"
            :start-placeholder="t('search.startDate')"
            :end-placeholder="t('search.endDate')"
          />

          <el-date-picker
            v-else-if="c.kind === 'datetimeRange'"
            v-model="ctx.searchModel[c.key] as [string, string] | null"
            class="cts-ctl"
            type="datetimerange"
            value-format="YYYY-MM-DDTHH:mm:ss"
            :start-placeholder="t('search.startTime')"
            :end-placeholder="t('search.endTime')"
          />

          <LovSelect
            v-else-if="c.kind === 'lov' || c.kind === 'lovMulti'"
            v-model="ctx.searchModel[c.key] as string | number | string[] | undefined"
            class="cts-ctl"
            :code="c.field.lovCode"
            :options="c.field.dataSource"
            :multiple="c.kind === 'lovMulti'"
          />

          <el-select v-else v-model="ctx.searchModel[c.key] as string" class="cts-ctl" clearable :placeholder="t('search.all')">
            <el-option v-for="o in c.options" :key="o.value" :label="o.label" :value="o.value" />
          </el-select>
          </div>
          <div v-if="isFixed(c.key) && !ctx.sharing.value" class="cts-ctl">
            <el-input :aria-label="c.field.displayName || c.field.name" :model-value="String(title(c.key) ?? '')" disabled />
          </div>
        </div>

        <!-- 动作格固定在栅格末尾；关键字已提到最前并带标签 -->
        <div v-if="!fixedEntries.length" class="cts-cell cts-cell--end">
          <div class="cts-actions">
            <el-button
              v-if="expanded"
              text
              class="cts-toggle cts-toggle--collapse"
              data-role="search-collapse"
              @click="toggle"
            >
              <span>{{ t('search.less') }}</span>
              <el-icon class="el-icon--right"><ArrowUp /></el-icon>
            </el-button>
            <div class="cts-actions__end">
              <el-button
                v-if="showSearchControls && !expanded"
                text
                class="cts-toggle"
                data-role="search-more"
                @click="toggle"
              >
                <span>{{ t('search.more') }}</span>
                <span v-if="hiddenActiveCount" class="cts-count" :title="String(hiddenActiveCount)">
                  {{ hiddenActiveCount }}
                </span>
                <el-icon class="el-icon--right"><ArrowDown /></el-icon>
              </el-button>
              <el-button text :disabled="ctx.sharing.value" @click="ctx.resetSearch()">{{ t('button.reset') }}</el-button>
              <el-button type="primary" :icon="Search" @click="ctx.search()">{{ t('search.query') }}</el-button>
            </div>
          </div>
        </div>
      </div>
    </slot>

    <!-- 业务自带条件面板：默认条件已内联到搜索条，面板区域只在给了 #advanced 时存在 -->
    <div v-if="expanded && slots.advanced && !fixedEntries.length" class="cts-panel">
      <slot name="advanced" :ctx="ctx" :controls="controls" />
    </div>
  </div>
</template>

<style scoped>
/* 外层 `.ct-panel > .ct-search-strip` 提供工作区边线；搜索区自身只负责排版。
   用容器查询决定换行：侧栏展开 / 浏览器缩放时按筛选卡自己的宽度算，不再被视口宽度误伤。 */
.cts-wrap {
  flex-shrink: 0;
  background: transparent;
  overflow: hidden;
  container-type: inline-size;
  container-name: cts;
}
/* 关键字固定第一格，条件按元数据铺格，动作格固定右侧；容器真正变窄时才逐级降列。
   筛选用 32px 控件（与工具栏按钮同高），标签与控件同行，减少一整行标签高度。 */
.cts-grid {
  --el-component-size: 32px;
  --cube-select-height: 32px;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr)) auto;
  grid-auto-flow: row;
  align-items: center;
  gap: 8px 10px;
  padding: 6px 12px;
}
/* 只有关键字、没有其它条件时：关键字吃满，动作格贴右 */
.cts-grid--solo {
  grid-template-columns: minmax(0, 1fr) auto;
}
/* 收起态固定关键字 + 主日期区间：两格吃满，动作格贴右 */
.cts-grid--lead {
  grid-template-columns: minmax(0, 1.15fr) minmax(0, 1fr) auto;
}
.cts-grid :deep(.el-input__wrapper),
.cts-grid :deep(.el-select__wrapper) {
  background: var(--el-fill-color-light);
}
.cts-grid :deep(.el-input__wrapper.is-focus),
.cts-grid :deep(.el-select__wrapper.is-focused) {
  background: var(--el-bg-color);
}
.cts-cell {
  min-width: 0;
}
/* 条件格：标签在左、控件在右，横向排布保持筛选卡单行高度 */
.cts-item,
.cts-keyword-cell {
  display: flex;
  flex-direction: row;
  align-items: center;
  gap: 6px;
  min-width: 0;
}
.cts-keyword {
  flex: 1 1 auto;
  min-width: 0;
  width: auto;
}
.cts-item-body {
  display: flex;
  align-items: center;
  flex: 1 1 auto;
  min-width: 0;
}
.cts-keyword :deep(.el-input__inner) {
  font-size: 13px;
}
/* 展开/收起：与同排重置/搜索共用 el-button 默认尺寸与圆角；类名供测试定位 */
.cts-toggle {
  flex-shrink: 0;
}
.cts-panel {
  padding: 14px 14px 4px;
  background: transparent;
  border-top: 1px solid var(--el-border-color-lighter);
}
.cts-ctl {
  flex: 1 1 auto;
  min-width: 0;
  width: 100%;
}
/* 与审计日志一致的单日期区间；Element Plus 默认宽度在窄格内偏大 */
.cts-date-range {
  width: 100%;
  min-width: 0;
}
.cts-date-range :deep(.el-range-input) {
  font-size: 12px;
}
.cts-date-range :deep(.el-range-separator) {
  padding: 0 4px;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}
.cts-label {
  flex: none;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  max-width: 96px;
  font-size: 11.5px;
  font-weight: 500;
  line-height: 1.4;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
.cts-label-text {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.cts-help {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 14px;
  cursor: help;
  outline: none;
}
.cts-help:hover,
.cts-help:focus-visible {
  color: var(--el-color-primary);
}
.cts-range {
  display: flex;
  align-items: center;
  gap: 4px;
  flex: 1;
  min-width: 0;
}
.cts-range > * {
  flex: 1;
  min-width: 0;
}
.cts-sep {
  flex: 0 0 auto;
  color: var(--el-text-color-secondary);
}
/* 动作格：固定在栅格最右列，按钮与输入框底边对齐 */
.cts-cell--end {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  min-width: 0;
}
.cts-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  flex-wrap: nowrap;
  width: 100%;
  gap: 4px;
}
.cts-actions__end {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  flex-wrap: nowrap;
  gap: 4px;
  margin-left: auto;
}
.cts-grid--expanded .cts-cell--end {
  grid-column: 1 / -1;
  padding-top: 8px;
  border-top: 1px solid var(--el-border-color-lighter);
}
.cts-toggle--collapse {
  margin-right: auto;
}
.cts-count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-width: 16px;
  height: 16px;
  margin-left: 4px;
  padding: 0 5px;
  border-radius: 999px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 10.5px;
  font-weight: 600;
  line-height: 1;
  font-variant-numeric: tabular-nums;
}
/* 查询主按钮 32px 高、圆角 8px；重置/更多为文字按钮（设计稿的轻量动作） */
.cts-actions :deep(.el-button) {
  height: 32px;
  padding: 0 11px;
  margin-left: 0;
}
.cts-actions :deep(.el-button.is-text) {
  padding: 0 7px;
}
/* 按筛选卡自身宽度降列：桌面缩小 / 侧栏展开时，常见宽度仍保持一行「关键字+条件+查询」。 */
@container cts (max-width: 640px) {
  .cts-grid:not(.cts-grid--solo) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .cts-grid:not(.cts-grid--solo) .cts-cell--end {
    grid-column: 1 / -1;
  }
}
@container cts (max-width: 520px) {
  .cts-grid:not(.cts-grid--solo),
  .cts-grid--solo {
    grid-template-columns: minmax(0, 1fr);
    gap: 8px;
    padding: 8px 10px 9px;
  }
  .cts-grid:not(.cts-grid--solo) .cts-cell--end,
  .cts-grid--solo .cts-cell--end {
    grid-column: auto;
  }
  .cts-actions {
    flex-wrap: wrap;
  }
}

/* 嵌进列表工具栏的紧凑形态：收起态保持关键字、日期区间、动作同一行；
   展开的附加条件按两列铺开，窄容器再降为单列。 */
.cts-wrap--toolbar {
  width: 100%;
  min-width: 0;
  flex: 1 1 auto;
  overflow: visible;
}
.cts-wrap--toolbar .cts-grid {
  grid-template-columns: minmax(140px, 420px) minmax(220px, 260px) max-content;
  gap: 6px;
  padding: 0;
}
.cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) {
  justify-content: flex-end;
}
.cts-wrap--toolbar .cts-grid--expanded {
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px 10px;
  padding: 2px 0 0;
}
.cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) .cts-label {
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
.cts-wrap--toolbar .cts-grid--expanded .cts-cell--end {
  grid-column: 1 / -1;
  padding-top: 6px;
}
.cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) .cts-cell--end {
  grid-column: auto;
}
.cts-wrap--toolbar .cts-keyword-cell,
.cts-wrap--toolbar .cts-item-body {
  min-width: 0;
}
.cts-wrap--toolbar .cts-keyword,
.cts-wrap--toolbar .cts-date-range {
  width: 100%;
  min-width: 0;
  box-sizing: border-box;
}
.cts-wrap--toolbar .cts-actions {
  flex-wrap: nowrap;
  gap: 4px;
}
@container cts (max-width: 560px) {
  .cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) {
    grid-template-columns: minmax(0, 1fr) minmax(200px, 230px);
  }
  .cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) .cts-cell--end {
    grid-column: 1 / -1;
  }
}
@container cts (max-width: 600px) {
  .cts-wrap--toolbar .cts-grid--expanded {
    grid-template-columns: minmax(0, 1fr);
  }
}
@container cts (max-width: 480px) {
  .cts-wrap--toolbar .cts-grid:not(.cts-grid--expanded) {
    grid-template-columns: minmax(0, 1fr);
    gap: 6px;
  }
}
</style>
