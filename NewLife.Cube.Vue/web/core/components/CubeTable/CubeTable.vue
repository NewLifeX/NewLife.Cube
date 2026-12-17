<script setup lang="ts">
/**
 * CubeTable —— 一个组件就是一个列表页
 *
 * 从上到下固定四段（同属一张主面板卡片）：搜索条件 → 工具栏（操作 + 指标 + 视图控制）→ 表格 → 分页。
 * 页面不滚动，只有表格数据区滚动（`.ct-panel` + `el-table height=100%`）。
 *
 * 上下文三级解析：`:context` 外部指定 → `inject(CubeEngineKey)` 父级已建 → 按当前路由自建。
 * props / 插槽命名沿用 MES ListPage，业务页两边平移时不用改称呼。
 */
import { computed, inject, useSlots, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { RouterLink, useRoute } from 'vue-router';
import type { PagePreset } from '../../engine/pagePreset';
import { resolveRelation } from '../../engine/relationNavigation';
import { CubeEngineKey, useCubeEngine } from '../../engine/useCubeEngine';
import { readDraft, draftPayload, formDraftScope, type FormDraft } from '../../utils/formDraft';
import { useCubeTableActions } from './useCubeTableActions';
import { useCubeTableColumns } from './useCubeTableColumns';
import type { CubeEngineContext } from '../../engine/types';
import type { CubeTableProps } from './types';
import CubeTableToolbar from './CubeTableToolbar.vue';
import CubeTableSearch from './CubeTableSearch.vue';
import CubeTableColumnSetting from './CubeTableColumnSetting.vue';
import CubeTableGrid from './CubeTableGrid.vue';
import CubeTablePagination from './CubeTablePagination.vue';
import CubeTableFormDialog from './CubeTableFormDialog.vue';
import { density } from './useCubeDisplayDensity';

/** 本组件自己消费的插槽；其余（default / append 等）原样转给表格区 */
const RESERVED_SLOTS = [
  'header',
  'header-extra',
  'actions',
  'actions-extra',
  'inline-cards',
  'search',
  'search-bar',
  'search-advanced',
  'metrics',
  'metrics-extra',
  'toolbar-extra',
  'table',
  'row-actions',
  'footer',
  'footer-extra',
  'below-table',
  'form',
];

const props = withDefaults(defineProps<CubeTableProps>(), {
  context: null,
  autoEngine: true,
  pageSize: undefined,
  searchPlaceholder: undefined,
  showSearch: true,
  showRefresh: true,
  metrics: () => [],
  pageSizes: () => [10, 20, 50],
  totalUnit: undefined,
  sizeUnit: undefined,
  columnsSetting: true,
  showAdd: undefined,
  showBatchDelete: undefined,
  showImport: undefined,
  showExport: undefined,
  showAdvanced: undefined,
  exportFormat: 'xlsx',
  confirmDelete: undefined,
  extraRowActions: () => [],
});

const emit = defineEmits<{ draftRestored: [draft: FormDraft]; draftDiscarded: []; draftSaved: []; }>();
const injected = inject(CubeEngineKey, null);
const { t } = useI18n();
const ctx: CubeEngineContext =
  props.context ??
  injected ??
  useCubeEngine({
    routePath: props.routePath,
    apiPrefix: props.apiPrefix,
    pageSize: props.pageSize,
    extraQuery: props.queryParams,
  });

const slots = useSlots();
const actions = useCubeTableActions(ctx, {
  confirmDelete: props.confirmDelete === undefined ? undefined : () => props.confirmDelete === true,
  exportFormat: () => props.exportFormat,
  importAccept: () => props.importAccept,
});
actions.bindBlobDownload();

let route: ReturnType<typeof useRoute> | undefined;
try { route = useRoute(); } catch { /* 隔离宿主可复用组件，不强求 Router。 */ }
const pendingRelations = computed(() => ctx.preset?.value?.relations ?? []);
const relationLink = (relation: NonNullable<PagePreset['relations']>[number], row: Record<string, unknown>) => resolveRelation(relation, row)?.to ?? '';
const returnTo = computed(() => route?.fullPath?.startsWith('/') && !route.fullPath.startsWith('//') ? route.fullPath : '');

const columns = useCubeTableColumns(() => ctx.listFields.value, {
  prefix: () => ctx.apiPrefix.value,
  enabled: props.columnsSetting,
  storageKey: props.columnsStorageKey ?? ctx.preset?.value?.columns?.storageKey,
  recommendation: () => ctx.preset?.value?.columns?.recommendation,
  resetToRecommended: true,
});
const formKey = computed(() => formDraftScope({ namespace: globalThis.location?.origin || 'local', collection: ctx.apiPrefix.value, key: ctx.formId.value, mode: ctx.formMode.value }));
watch(() => ctx.dialogVisible.value, open => {
  if (!open || ctx.formMode.value === 'view' || ctx.formLoading.value) return;
  let draft: FormDraft | null;
  try { draft = readDraft(sessionStorage, formKey.value); } catch { return; }
  if (!draft) return;
  const restored = draftPayload(draft, ctx.formFields.value);
  if (!Object.keys(restored).length) return;
  Object.assign(ctx.formModel, restored);
  emit('draftRestored', draft);
}, { flush: 'sync' });
const columnsChanged = computed(() => props.columnsSetting && Boolean(ctx.preset?.value?.columns?.recommendation) && !columns.recommended());

/** 转发给表格区的插槽名（业务自写列即 `#default`，与 MES 同一机制） */
const gridSlotNames = computed(() => Object.keys(slots).filter((name) => !RESERVED_SLOTS.includes(name)));

/** 列显隐结果同时给自写列用（业务列 `v-if="visibleColumns.Xxx"`） */
const visibleColumns = computed(() => (props.columnsSetting ? columns.visibility.value : {}));

/** preset 追加的行操作排在页面显式 extraRowActions 之前 */
const mergedRowActions = computed(() => [
  ...(ctx.preset?.value?.list?.actions ?? []),
  ...(props.extraRowActions ?? []),
]);

/**
 * 控制器没有实体元数据（接口型控制器，`GET /meta` 404）。
 * 此时不渲染工具栏/表格/分页——否则是一张空表加一排点了就报错的按钮，与 MVC 侧「没有这个页面」等价。
 */
const metaMissing = computed(() => ctx.metaMissing?.value === true);
const listState = computed<'loading' | 'error' | 'ready' | 'empty'>(() => ctx.loading.value ? 'loading' : (ctx.listFailed?.value ?? Boolean(ctx.error.value)) ? 'error' : ctx.list.value.length ? 'ready' : 'empty');
function retryList(): void { void (ctx.retryList ?? ctx.retry)(); }
</script>

<template>
  <div v-if="metaMissing" class="cube-table">
    <slot name="header" :ctx="ctx" />
    <div class="ct-unsupported">
      <el-empty :description="t('autoPage.noEntityPage')" />
    </div>
  </div>

  <div v-else class="cube-table">
    <!-- ⓪ 页头：框架默认页传标题，业务自绘页面一般不用 -->
    <slot name="header" :ctx="ctx" />
    <slot name="header-extra" :ctx="ctx" />

    <div v-if="ctx.listFailed?.value" class="ct-load-state" role="alert">
      <span>{{ t('grid.listLoadRetry', { reason: ctx.error.value ?? t('engine.requestFailed') }) }}</span>
      <el-button link type="primary" data-role="retry-list" @click.stop="retryList">{{ t('grid.retryList') }}</el-button>
    </div>
    <el-alert
      v-if="ctx.sharing.value"
      class="ct-share-banner"
      :title="t('grid.shareReadonly')"
      type="info"
      show-icon
      :closable="false"
    />

    <!-- ①②③④ 主面板：搜索 + 工具栏 + 表格 + 分页合为一张卡
         （筛选与操作栏不再各套一层卡片边框） -->
    <div class="ct-panel">
      <!-- 搜索条件：关键字行 + 可展开条件。#search-bar / #search-advanced 换内容，#search 换整块 -->
      <template v-if="showSearch || slots.search || slots['search-bar']">
        <slot name="search" :ctx="ctx">
          <CubeTableSearch :ctx="ctx" :placeholder="searchPlaceholder ?? t('userSearch.keyword')">
            <template v-if="slots['search-bar']" #bar="scope">
              <slot name="search-bar" v-bind="scope" />
            </template>
            <template v-if="slots['search-advanced']" #advanced="scope">
              <slot name="search-advanced" v-bind="scope" />
            </template>
          </CubeTableSearch>
        </slot>
      </template>

      <CubeTableToolbar
        :ctx="ctx"
        :actions="actions"
        :flags="{
          add: showAdd,
          batchDelete: showBatchDelete,
          importFile: showImport,
          exportFile: showExport,
          advanced: showAdvanced,
        }"
        :metrics="metrics"
        :density="density"
        :rows="ctx.list.value"
        :show-refresh="showRefresh"
        :show-column-setting="columnsSetting"
      >
        <template v-if="slots.actions" #actions="scope">
          <slot name="actions" v-bind="scope" />
        </template>
        <template v-if="slots['inline-cards']" #inline-cards="scope">
          <slot name="inline-cards" v-bind="scope" />
        </template>
        <template v-if="slots.metrics" #metrics="scope">
          <slot name="metrics" v-bind="scope" />
        </template>
        <template v-if="columnsChanged" #actions-extra>
          <span class="cte-view-recommendation" role="status">{{ t('grid.personalColumns') }}</span>
          <slot v-if="slots['actions-extra']" name="actions-extra" :ctx="ctx" />
        </template>
        <template v-else #actions-extra="scope">
          <slot v-if="slots['actions-extra']" name="actions-extra" v-bind="scope" />
        </template>
        <template v-if="slots['toolbar-extra']" #toolbar-extra="scope">
          <slot name="toolbar-extra" v-bind="scope" />
        </template>
        <template v-if="columnsSetting" #column-setting>
          <CubeTableColumnSetting
            :items="columns.items.value"
            :visibility="columns.visibility.value"
            :fixed="columns.fixed.value"
            @set="(key: string, visible: boolean) => columns.setVisible(key, visible)"
            @order="columns.setOrder"
            @pin="(key: string, pin: 'left' | 'right' | '') => columns.setFixed(key, pin)"
            @reset="columns.reset()"
          />
        </template>
      </CubeTableToolbar>

      <div v-if="slots['metrics-extra']" class="ctm-context">
        <slot name="metrics-extra" :ctx="ctx" />
      </div>

      <div class="ct-table-wrap">
        <slot name="table" :ctx="ctx" :data="ctx.list.value" :loading="ctx.loading.value">
          <CubeTableGrid
            :ctx="ctx"
            :actions="actions"
            :visibility="visibleColumns"
            :column-order="columns.order.value"
            :column-fixed="columns.fixed.value"
            :reset-visibility="columns.reset"
            :extra-row-actions="mergedRowActions"
            v-bind="grid"
          >
            <template v-for="name in gridSlotNames" #[name]="scope">
              <slot
                :name="name"
                v-bind="scope ?? {}"
                :visible-columns="visibleColumns"
                :reset-column-visibility="columns.reset"
              />
            </template>
            <template v-if="listState === 'error' && ctx.list.value.length === 0" #empty>
              <span class="ctg-empty">{{ t('grid.listLoadRetry', { reason: ctx.error.value ?? t('engine.requestFailed') }) }}</span>
            </template>
            <template v-if="!ctx.loading.value && !ctx.error.value" #empty><span class="ctg-empty">{{ t('grid.empty') }}</span></template>
            <template v-if="slots['row-actions'] || pendingRelations.length > 0" #row-actions="scope">
              <slot name="row-actions" v-bind="scope" :ctx="ctx" :return-to="returnTo" />
              <template v-if="!slots['row-actions']">
                <span v-for="relation in pendingRelations" :key="relation.id">
                  <RouterLink v-if="relationLink(relation, scope.row)" :to="relationLink(relation, scope.row)" data-role="relation-link">{{ relation.title }}</RouterLink>
                </span>
              </template>
            </template>
          </CubeTableGrid>
        </slot>
      </div>

      <slot name="footer" :ctx="ctx" :total="ctx.total.value" :page="ctx.page.value" :page-size="ctx.pageSize.value">
        <CubeTablePagination
          :ctx="ctx"
          :page-sizes="pageSizes"
          :unit="totalUnit ?? t('grid.unit')"
          :size-unit="sizeUnit"
        >
          <template v-if="slots['footer-extra']" #extra>
            <slot name="footer-extra" :ctx="ctx" />
          </template>
        </CubeTablePagination>
      </slot>
    </div>

    <!-- 表格下方的补充区：承接次级指标卡、说明与辅助图表，不占用表格内部空间 -->
    <div v-if="slots['below-table']" class="ct-below">
      <slot name="below-table" :ctx="ctx" />
    </div>

    <slot name="form" :ctx="ctx">
      <CubeTableFormDialog :ctx="ctx" :draft-scope="formKey" @discarded="emit('draftDiscarded')" @approved-saved="emit('draftSaved')">
      <template v-if="slots['form-footer']" #form-footer="scope"><slot name="form-footer" v-bind="scope" /></template>
    </CubeTableFormDialog>
    </slot>
  </div>
</template>

<style scoped>
/* 列表页骨架：页高 100%、内边距 12px；搜索+工具栏+表格+分页同属一张 `.ct-panel` 卡。
   滚动模型契约：`.cube-table` 靠 `height:100%` 撑满，要求宿主内容区给确定高度
   （如 `height:100vh; overflow:hidden`，框架 TopMenu 即如此）；宿主未给定时百分比高度
   不生效，整页会随内容撑高。overflow:hidden 在定高下兜住组件自身不外溢滚动条。 */
.cube-table {
  height: 100%;
  box-sizing: border-box;
  /* 表格下方可能挂补充区，纵向内容超出时整体滚动而不是被裁掉 */
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  padding: 12px;
}

.ct-share-banner {
  margin-bottom: 12px;
}

/* 表格下方的补充区：与表格区之间留白，自身不参与表格的 flex 收缩 */
.ct-below {
  flex-shrink: 0;
  margin-top: 16px;
}

.cte-view-recommendation { color: var(--el-text-color-secondary); white-space: nowrap; }
.ct-panel {
  flex: 1;
  min-height: 0;
  display: flex;
  flex-direction: column;
  background: var(--el-bg-color-overlay);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  box-shadow: var(--el-box-shadow-light);
  overflow: hidden;
}

/* 表格容器：横向溢出滚动，纵向交给 el-table 内部（表头固定、数据区滚动） */
.ct-table-wrap {
  flex: 1;
  min-height: 0;
  overflow-x: auto;
  overflow-y: hidden;
}
.ct-table-wrap :deep(.el-table) {
  --el-table-border-color: var(--el-border-color-extra-light);
  --el-table-header-bg-color: var(--el-fill-color-light);
  --el-table-row-hover-bg-color: var(--el-color-primary-light-9);
}
/* 表头高 / 行高由 --cube-table-* 契约变量控制（见 cube-density.css），
   宿主按密度重写变量即可整体缩放，无需再写覆盖样式。
   两个变量都带本组件的历史值做 fallback：变量缺失时退回原样而不是塌成 auto。 */
.ct-table-wrap :deep(th.el-table__cell) {
  height: var(--cube-table-header-height, 48px);
  color: var(--el-text-color-primary);
  font-weight: 500;
}
.ct-table-wrap :deep(td.el-table__cell) {
  height: var(--cube-table-row-height, 58px);
}
</style>
