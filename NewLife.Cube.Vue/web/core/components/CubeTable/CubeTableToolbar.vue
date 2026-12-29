<script setup lang="ts">
/**
 * 合并后的表格工具栏
 *
 * 一行承载三块：左侧操作（新增/业务/批量条）、中间指标、右侧视图控制
 * （业务追加控件、图表等工具、刷新、设置列、高级菜单）。
 * 导入导出只收在高级菜单里；大卡片概览收起后仅在这里保留“展开概览”，
 * 页面说明入口与刷新/列设置同组。勾选行时批量条替换内联指标，不叠第二行。
 */
import { computed, onBeforeUnmount, onMounted, ref, useSlots } from 'vue';
import { useI18n } from 'vue-i18n';
import { ArrowDown, Refresh, Upload } from '@element-plus/icons-vue';
import CubeTableActions from './CubeTableActions.vue';
import CubeTableAdvancedMenu from './CubeTableAdvancedMenu.vue';
import CubeTableMetricList from './CubeTableMetricList.vue';
import { resolveToolbarFlags } from './cubeTable.logic';
import { usePagePermissions } from '../../composables/usePagePermissions';
import PageHelpButton from '../../views/components/PageHelpButton.vue';
import type { CubeEngineContext } from '../../engine/types';
import type { CubeTableActions as CubeTableActionsApi, CubeTableMetric, CubeToolbarFlags } from './types';

const props = withDefaults(
  defineProps<{
    ctx: CubeEngineContext;
    actions: CubeTableActionsApi;
    /** 宿主显式覆盖的按钮开关；不传跟随后端 pageSetting */
    flags?: CubeToolbarFlags;
    /** 统计指标（中间区域） */
    metrics?: CubeTableMetric[];
    density?: import('./useCubeDisplayDensity').CubeDisplayDensity;
    /** 无指标且无数据时不占位，保留整体工具栏。 */
    rows?: Record<string, unknown>[];
    /** 是否显示刷新按钮 */
    showRefresh?: boolean;
    /** 是否显示「设置列」入口（内容由宿主经 `#column-setting` 提供） */
    showColumnSetting?: boolean;
    /** 高级菜单内导出项的首选格式（缺省 xlsx） */
    exportFormat?: string;
    /** 高级菜单内导入文件框的文件类型 */
    importAccept?: string;
    /** 工具栏“页面说明”内容；空值时不渲染按钮 */
    pageHelp?: { title: string; description: string } | null;
    /** 当前页是否存在可折叠的大卡片概览 */
    hasOverview?: boolean;
    /** 大卡片概览是否已折叠；折叠时在工具栏提供唯一展开入口 */
    overviewCollapsed?: boolean;
  }>(),
  {
    flags: () => ({}),
    metrics: () => [],
    rows: () => [],
    showRefresh: true,
    showColumnSetting: false,
    exportFormat: undefined,
    importAccept: undefined,
    pageHelp: null,
    hasOverview: false,
    overviewCollapsed: false,
  },
);

const slots = useSlots();
const { t } = useI18n();
const permissions = usePagePermissions(props.ctx);
const emit = defineEmits<{ toggleOverview: [] }>();

/** 容器较窄时，把整组内联指标收进“指标”浮层，优先保住操作和视图控制各一行。 */
const rootEl = ref<HTMLElement | null>(null);
const fallbackImportRef = ref<HTMLInputElement | null>(null);
const compactMetrics = ref(false);
let resizeObserver: ResizeObserver | null = null;
const METRICS_INLINE_MIN_WIDTH = 1000;

function updateMetricsLayout(width: number): void {
  compactMetrics.value = width < METRICS_INLINE_MIN_WIDTH;
}

onMounted(() => {
  const el = rootEl.value;
  if (!el) return;
  if (el.clientWidth > 0) updateMetricsLayout(el.clientWidth);
  if (typeof ResizeObserver === 'undefined') return;
  resizeObserver = new ResizeObserver((entries) => {
    const width = entries[0]?.contentRect.width;
    if (typeof width === 'number' && width > 0) updateMetricsLayout(width);
  });
  resizeObserver.observe(el);
});

onBeforeUnmount(() => {
  resizeObserver?.disconnect();
  resizeObserver = null;
});

const resolvedFlags = computed(() =>
  resolveToolbarFlags(
    {
      add: props.flags.add,
      batchDelete: props.flags.batchDelete,
      importFile: props.flags.importFile,
      exportFile: props.flags.exportFile,
      refresh: props.flags.refresh,
      advanced: props.flags.advanced,
    },
    props.ctx.pageSetting.value,
    {
      add: permissions.canAdd.value,
      delete: permissions.canDelete.value,
      export: permissions.canExport.value,
    },
  ),
);

const hasMetrics = computed(() => Boolean(slots.metrics) || (props.metrics?.length ?? 0) > 0);
const hasPageHelp = computed(() => Boolean(props.pageHelp?.description?.trim()));
const hasInlineCards = computed(() => Boolean(slots['inline-cards']) && props.ctx.selected.value.length === 0);
const visible = computed(
  () =>
    hasMetrics.value ||
    hasInlineCards.value ||
    hasPageHelp.value ||
    (props.hasOverview && props.overviewCollapsed) ||
    (!resolvedFlags.value.advanced && Boolean(resolvedFlags.value.importFile)) ||
    props.showRefresh ||
    props.showColumnSetting ||
    Boolean(
      slots.actions ||
        slots['actions-extra'] ||
        slots['toolbar-extra'] ||
        slots['column-setting'],
    ) ||
    resolvedFlags.value.add ||
    resolvedFlags.value.advanced ||
    props.ctx.selected.value.length > 0,
  );
</script>

<template>
  <div v-if="visible" ref="rootEl" class="ctt">
    <div class="ctt-actions">
      <CubeTableActions :ctx="ctx" :actions="actions" :flags="resolvedFlags" inline>
        <template v-if="slots.actions" #default="scope">
          <slot name="actions" v-bind="scope" />
        </template>
      </CubeTableActions>
      <template v-if="hasInlineCards">
        <div v-if="!compactMetrics" class="ct-inline-overview">
          <slot name="inline-cards" :ctx="ctx" />
        </div>
        <el-popover v-else trigger="click" placement="bottom-start" :width="340" :show-after="0">
          <template #reference>
            <el-button class="ctt-metrics-btn" data-role="metrics-overview">
              {{ t('listPage.metrics') }}
            </el-button>
          </template>
          <div class="ctt-metrics-popover">
            <slot name="inline-cards" :ctx="ctx" />
          </div>
        </el-popover>
      </template>
    </div>

    <template v-if="hasMetrics">
      <CubeTableMetricList :ctx="ctx" :metrics="metrics" :density="density" :rows="rows">
        <template v-if="slots.metrics" #metrics="scope">
          <slot name="metrics" v-bind="scope" />
        </template>
      </CubeTableMetricList>
    </template>

    <div class="ctt-controls">
      <slot name="actions-extra" :ctx="ctx" />
      <slot name="toolbar-extra" :ctx="ctx" />
      <PageHelpButton
        v-if="hasPageHelp && pageHelp"
        :title="pageHelp.title"
        :description="pageHelp.description"
      />
      <el-button
        v-if="!resolvedFlags.advanced && resolvedFlags.importFile"
        :icon="Upload"
        data-role="toolbar-import"
        @click="actions.openFilePicker(fallbackImportRef)"
      >
        {{ t('grid.import') }}
      </el-button>
      <button
        v-if="hasOverview && overviewCollapsed"
        type="button"
        class="ctt-overview-btn"
        data-role="overview-toggle"
        data-overview-state="collapsed"
        aria-expanded="false"
        :title="t('focus.expandOverview')"
        @click="emit('toggleOverview')"
      >
        <el-icon :size="13" aria-hidden="true"><ArrowDown /></el-icon>
        <span>{{ t('focus.expandOverview') }}</span>
      </button>
      <!-- 顺序对齐设计稿：刷新 / 设置列 / 高级 -->
      <el-button
        v-if="showRefresh"
        :icon="Refresh"
        :title="t('grid.refresh')"
        data-role="refresh"
        @click="ctx.refresh()"
      />
      <slot name="column-setting" />
      <span v-if="resolvedFlags.advanced" class="ctt-divider" aria-hidden="true"></span>
      <CubeTableAdvancedMenu
        v-if="resolvedFlags.advanced"
        :ctx="ctx"
        :actions="actions"
        :flags="resolvedFlags"
        :export-format="exportFormat"
        :import-accept="importAccept"
      />
    </div>
    <input
      v-if="!resolvedFlags.advanced && resolvedFlags.importFile"
      ref="fallbackImportRef"
      type="file"
      hidden
      data-role="toolbar-import-file"
      :accept="importAccept ?? '.xlsx,.xls,.csv,.json,.zip'"
      @change="actions.onImportFileChange"
    />
  </div>
</template>

<style scoped>
.ctt {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  gap: 6px 10px;
  flex-wrap: nowrap;
  min-height: 44px;
  padding: 4px 14px;
  box-sizing: border-box;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: transparent;
}
.ctt-actions {
  display: flex;
  align-items: center;
  gap: 6px 8px;
  flex-wrap: nowrap;
  min-width: 0;
  flex: 1 1 auto;
}
.ct-inline-overview {
  display: flex;
  align-items: center;
  min-width: 0;
  flex: 0 1 auto;
}
.ctt-controls {
  display: flex;
  align-items: center;
  gap: 4px;
  margin-left: auto;
  flex-shrink: 0;
}
/* 间距只走 flex gap：清掉 EP「相邻按钮」默认 margin-left，避免工具按钮间隙一宽一窄 */
.ctt-controls :deep(.el-button) {
  margin-left: 0;
}
.ctt-overview-btn,
.ctt-metrics-btn {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  height: 32px;
  padding: 0 9px;
  border: 1px solid transparent;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: var(--el-font-family);
  font-size: 12px;
  line-height: 1.2;
  white-space: nowrap;
  cursor: pointer;
}
.ctt-overview-btn:hover,
.ctt-overview-btn:focus-visible,
.ctt-metrics-btn:hover,
.ctt-metrics-btn:focus-visible {
  background: var(--el-fill-color-light);
  color: var(--el-color-primary);
}
.ctt-overview-btn:focus-visible,
.ctt-metrics-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}
.ctt-metrics-popover {
  max-width: 100%;
  padding: 2px 0;
}
.cube-table .ctt-controls :deep(.el-button:not(.is-link):not(.is-text)) {
  height: 32px;
  padding: 0 9px;
  border-radius: 8px;
  font-size: 12px;
}
.ctt-divider {
  flex: none;
  width: 1px;
  height: 15px;
  margin: 0 4px;
  background: var(--el-border-color);
}
@media (max-width: 760px) {
  .ctt {
    align-items: flex-start;
    flex-wrap: wrap;
    padding: 6px 12px;
  }
  .ctt-actions {
    align-items: flex-start;
    flex-wrap: wrap;
    flex-basis: 100%;
  }
  .ctt-controls {
    margin-left: 0;
    flex-wrap: wrap;
  }
  .cube-table .ctt-controls :deep(.el-button:not(.is-link):not(.is-text)) {
    padding: 0 7px;
  }
}
</style>
