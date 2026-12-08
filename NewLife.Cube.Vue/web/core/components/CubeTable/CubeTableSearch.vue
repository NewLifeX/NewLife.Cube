<script setup lang="ts">
/**
 * CubeTable 搜索区（一体式，对应 MES ListPage 的 `.search-wrap`）
 *
 * 常驻三列栅格（`.cts-grid`）：条件按元数据铺格、满行换行；
 * 关键字框固定在条件之后、紧邻「查询」按钮，作为最后一个查询项且不显示标签；
 * 动作格（关键字 + 查询 + 重置 + 更多/收起）跨两列靠右，展开态也保持在最后。
 * 条件由 `meta` 元数据生成（业务页也可用 `#advanced` 整块替换成自己的表单）。
 * 状态与动作全部落在引擎上：`ctx.keyword` / `ctx.searchModel` / `ctx.search()` / `ctx.resetSearch()`。
 */
import { computed, ref, useSlots } from 'vue';
import { useI18n } from 'vue-i18n';
import { ArrowDown, ArrowUp, QuestionFilled, Search } from '@element-plus/icons-vue';
import LovSelect from '../LovSelect/index.vue';
import AreaSelect from '../AreaSelect/index.vue';
import UserSearchSelect from '../UserSearchSelect.vue';
import MapSelect from '../MapSelect.vue';
import { areaLevel } from '../../utils/fieldControl';
import { buildSearchControls, showSearchToggle } from './cubeTable.logic';
import { resolveFieldRenderer } from '../../engine/fieldRenderers';
import type { CubeEngineContext } from '../../engine/types';
import type { FieldMeta } from '../../types/field';
import type { CubeSearchControl } from './types';

const props = withDefaults(
  defineProps<{
    ctx: CubeEngineContext;
    /** 关键字占位文案 */
    placeholder?: string;
  }>(),
  { placeholder: '' },
);

const { t } = useI18n();

const slots = useSlots();
const keyword = props.ctx.keyword;
const expanded = ref(false);
const controls = computed(() => buildSearchControls(props.ctx.searchFields.value).filter((c) => c.kind !== 'hidden'));
/** 有元数据条件或业务自带面板才给展开入口（收起态露首个条件也依赖它） */
const showSearchControls = computed(() => Boolean(slots.advanced) || showSearchToggle(controls.value.length));

function toggle(): void {
  expanded.value = !expanded.value;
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

/** 写区间起点 */
function setStart(control: CubeSearchControl, value: unknown): void {
  Object.assign(props.ctx.searchModel, { [control.key]: value ?? undefined });
}

/** 写区间终点 */
function setEnd(control: CubeSearchControl, value: unknown): void {
  Object.assign(props.ctx.searchModel, { [endKeyOf(control)]: value ?? undefined });
}
</script>

<template>
  <div class="cts-wrap" :class="{ expanded }">
    <!-- 整行接管：业务页把搜索条换成自己的布局时用这个 -->
    <slot name="bar" :advanced="expanded" :toggle="toggle" :ctx="ctx">
      <!-- 常驻三列栅格：条件在前，关键字 + 动作格固定在最后，关键字紧邻查询按钮 -->
      <div class="cts-grid" :class="{ 'cts-grid--solo': !controls.length }">
        <div v-for="c in expanded ? controls : controls.slice(0, 1)" :key="c.key" class="cts-item cts-cell">
          <span class="cts-label">
            {{ c.field.displayName || c.field.name }}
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
              :model-value="ctx.searchModel[endKeyOf(c)] as number | undefined"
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
              :model-value="ctx.searchModel[endKeyOf(c)] as string | undefined"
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

        <!-- 关键字是最后一个查询项：紧邻查询按钮、无标签；没有其它条件时动作格独占整行 -->
        <div class="cts-cell cts-cell--end">
          <div class="cts-actions">
            <el-input
              v-if="ctx.hasKeyword"
              v-model="keyword"
              class="cts-keyword"
              clearable
              :placeholder="placeholder || t('search.keyword')"
              :prefix-icon="Search"
              :disabled="ctx.sharing.value"
              @keyup.enter="ctx.search()"
              @clear="ctx.search()"
            />
            <el-button type="primary" @click="ctx.search()">{{ t('search.query') }}</el-button>
            <el-button :disabled="ctx.sharing.value" @click="ctx.resetSearch()">{{ t('button.reset') }}</el-button>
            <el-button v-if="showSearchControls" class="cts-toggle" @click="toggle">
              <span>{{ expanded ? t('search.less') : t('search.more') }}</span>
              <el-icon class="el-icon--right">
                <ArrowUp v-if="expanded" />
                <ArrowDown v-else />
              </el-icon>
            </el-button>
          </div>
        </div>
      </div>
    </slot>

    <!-- 业务自带条件面板：默认条件已内联到搜索条，面板区域只在给了 #advanced 时存在 -->
    <div v-if="expanded && slots.advanced" class="cts-panel">
      <slot name="advanced" :ctx="ctx" :controls="controls" />
    </div>
  </div>
</template>

<style scoped>
/* 嵌在 `.ct-panel` 内：不再自带卡片边框；底部分隔线与下方工具栏/表格分开 */
.cts-wrap {
  flex-shrink: 0;
  background: transparent;
  border-bottom: 1px solid var(--el-border-color-lighter);
  overflow: hidden;
}
/* 常驻三列栅格：条件按元数据铺格，关键字与动作格固定最后一行，关键字紧邻查询按钮；
   窄屏 ≤900px 降为两列 */
.cts-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  grid-auto-flow: row;
  gap: 10px 24px;
  padding: 10px 12px;
  background: var(--el-bg-color-overlay);
}
/* 只有关键字、没有其它条件时，动作格独占整行，避免关键字被挤在半列 */
.cts-grid--solo {
  grid-template-columns: minmax(0, 1fr);
}
@media (max-width: 900px) {
  .cts-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
  .cts-grid--solo {
    grid-template-columns: minmax(0, 1fr);
  }
}
.cts-cell {
  min-width: 0;
  min-height: 32px;
}
.cts-keyword {
  width: 220px;
  min-width: 140px;
}
.cts-keyword :deep(.el-input__wrapper) {
  height: 32px;
  border-radius: 6px;
  box-shadow: 0 0 0 1px var(--el-border-color) inset !important;
}
.cts-keyword :deep(.el-input__inner) {
  font-size: 13px;
}
/* 展开/收起：与同排重置/搜索共用 el-button 默认尺寸与圆角；类名供测试定位 */
.cts-toggle {
  flex-shrink: 0;
}
.cts-panel {
  padding: 16px 16px 4px;
  background: var(--el-bg-color-overlay);
  border-top: 1px solid var(--el-border-color-lighter);
}
/* 条件格：标签固定、控件吃满剩余宽度，同列宽度天然对齐 */
.cts-item {
  display: flex;
  align-items: center;
  gap: 6px;
}
.cts-ctl {
  flex: 1;
  min-width: 0;
  width: 100%;
}
.cts-label {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  min-width: 3em;
}
.cts-help {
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
/* 动作格：位于条件之后，跨两列容纳关键字 + 查询/重置/更多并整体靠右 */
.cts-cell--end {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 8px;
  grid-column: span 2;
}
.cts-grid--solo .cts-cell--end {
  grid-column: 1 / -1;
}
.cts-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  flex-wrap: wrap;
  gap: 8px;
}
@media (max-width: 900px) {
  .cts-keyword {
    width: 100%;
    flex: 1 1 100%;
  }
  .cts-cell--end {
    grid-column: 1 / -1;
  }
}
/* 取消 el-button 默认相邻 margin，间距统一走 flex gap */
.cts-actions :deep(.el-button + .el-button) {
  margin-left: 0;
}
</style>
