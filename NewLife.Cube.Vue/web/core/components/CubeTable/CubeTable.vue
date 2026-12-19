<script setup lang="ts">
/**
 * CubeTable —— 一个组件就是一个列表页
 *
 * 从上到下：页头（标题/说明 + 导入/新增）→ 独立筛选卡 → 表格卡
 * （工具栏：操作 + 指标 + 视图控制 → 表格 → 分页）。
 * 页面不滚动，只有表格数据区滚动（`.ct-panel` + `el-table height=100%`）。
 *
 * 上下文三级解析：`:context` 外部指定 → `inject(CubeEngineKey)` 父级已建 → 按当前路由自建。
 * props / 插槽命名沿用 MES ListPage，业务页两边平移时不用改称呼。
 */
import { computed, inject, provide, ref, useSlots, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { RouterLink, useRoute } from 'vue-router';
import { Files, Plus, Upload } from '@element-plus/icons-vue';
import type { PagePreset } from '../../engine/pagePreset';
import { resolveRelation } from '../../engine/relationNavigation';
import { pickQueryParams } from '../../utils/url';
import { CubeEngineKey, useCubeEngine } from '../../engine/useCubeEngine';
import { readDraft, draftPayload, formDraftScope, type FormDraft } from '../../utils/formDraft';
import { usePagePermissions } from '../../composables/usePagePermissions';
import { useCubeTableActions } from './useCubeTableActions';
import { useCubeTableColumns } from './useCubeTableColumns';
import { resolveToolbarFlags } from './cubeTable.logic';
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

const props = withDefaults(
  defineProps<
    CubeTableProps & {
      /** 有 #header 时由页头右侧接管导入/新增；显式 false 退回工具栏（默认 true） */
      headerActions?: boolean;
    }
  >(),
  {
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
    headerActions: true,
  },
);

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
// 显式传入的 context 也向下提供，保证页头/插槽里的 `tryUseCubeContext()` 能读到同一份引擎
provide(CubeEngineKey, ctx);

const slots = useSlots();
const permissions = usePagePermissions(ctx);
/** 页头动作（导入 / 新增）：有 #header 即接管工具栏入口；显式 headerActions=false 可退回工具栏 */
const showHeaderActions = computed(() => props.headerActions !== false && Boolean(slots.header));
const headerFlags = computed(() =>
  resolveToolbarFlags(
    {
      add: props.showAdd,
      batchDelete: props.showBatchDelete,
      importFile: props.showImport,
      exportFile: props.showExport,
      advanced: props.showAdvanced,
    },
    ctx.pageSetting.value,
    {
      add: permissions.canAdd.value,
      delete: permissions.canDelete.value,
      export: permissions.canExport.value,
    },
  ),
);
const showHeaderAdd = computed(
  () => showHeaderActions.value && headerFlags.value.add && !headerFlags.value.readOnly,
);
const showHeaderImport = computed(
  () =>
    showHeaderActions.value &&
    headerFlags.value.importFile &&
    headerFlags.value.advanced &&
    !headerFlags.value.readOnly &&
    permissions.canAdd.value,
);
/** 新增已挪到页头时，工具栏不再重复摆一枚「新增」 */
const toolbarFlags = computed(() => ({
  add: showHeaderAdd.value ? false : props.showAdd,
  batchDelete: props.showBatchDelete,
  importFile: props.showImport,
  exportFile: props.showExport,
  advanced: props.showAdvanced,
}));
const headerImportRef = ref<HTMLInputElement | null>(null);
const actions = useCubeTableActions(ctx, {
  confirmDelete: props.confirmDelete === undefined ? undefined : () => props.confirmDelete === true,
  exportFormat: () => props.exportFormat,
  importAccept: () => props.importAccept,
});
actions.bindBlobDownload();

let route: ReturnType<typeof useRoute> | undefined;
try { route = useRoute(); } catch { /* 隔离宿主可复用组件，不强求 Router。 */ }
// 搜索区显示地址上的固定范围，不能从表单改掉或清掉；接受路由下钻时 URL 与状态一起更新。
watch(() => route?.query, (query) => {
  if (!route || props.context || route.path !== props.routePath) return;
  const next = pickQueryParams(query);
  ctx.setRouteQuery?.(next, true);
}, { deep: true });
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
/** 表格空态文案：列表加载失败给重试提示，带错误但未判定加载失败时沿用错误原因 */
const emptyMessage = computed(() => {
  if (listState.value === 'error' && ctx.list.value.length === 0) {
    return t('grid.listLoadRetry', { reason: ctx.error.value ?? t('engine.requestFailed') });
  }
  if (!ctx.loading.value && !ctx.error.value) return t('grid.empty');
  return ctx.error.value || t('grid.empty');
});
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
    <!-- ⓪ 页头：标题/说明在左，导入与新增在右（业务页提供 #header 时自动接管；headerActions=false 可退回工具栏） -->
    <div v-if="slots.header" class="ct-page-head">
      <div class="ct-page-heading">
        <slot name="header" :ctx="ctx" />
      </div>
      <div v-if="showHeaderAdd || showHeaderImport" class="ct-page-actions">
        <el-button
          v-if="showHeaderImport"
          :icon="Upload"
          data-role="header-import"
          @click="actions.openFilePicker(headerImportRef)"
        >
          {{ t('grid.import') }}
        </el-button>
        <el-button
          v-if="showHeaderAdd"
          type="primary"
          :icon="Plus"
          data-role="header-add"
          @click="ctx.openCreate()"
        >
          {{ t('button.add') }}
        </el-button>
        <input
          ref="headerImportRef"
          class="ct-file"
          type="file"
          data-role="header-import-file"
          :accept="importAccept ?? '.xlsx,.xls,.csv,.json,.zip'"
          @change="actions.onImportFileChange"
        />
      </div>
    </div>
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

    <!-- ① 筛选卡：与下面的表格卡分开，独立浅色描边卡片 -->
    <div v-if="showSearch || slots.search || slots['search-bar']" class="ct-filter">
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
    </div>

    <!-- ②③④ 表格卡：工具栏 + 表格 + 分页 -->
    <div class="ct-panel">
      <CubeTableToolbar
        :ctx="ctx"
        :actions="actions"
        :flags="toolbarFlags"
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
            <template #empty>
              <span class="ctg-empty-state">
                <span class="ctg-empty-mark" aria-hidden="true"><el-icon><Files /></el-icon></span>
                <span class="ctg-empty">{{ emptyMessage }}</span>
              </span>
            </template>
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
/* 列表页骨架：页头 → 独立筛选卡 → 表格卡（工具栏 / 表格 / 分页）。
   外层留白由布局内容区提供，本组件不再叠一层 padding。
   滚动模型契约：`.cube-table` 靠 `height:100%` 撑满，要求宿主内容区给确定高度
   （如 `height:100vh; overflow:hidden`，框架 TopMenu 即如此）；宿主未给定时百分比高度
   不生效，整页会随内容撑高。overflow:hidden 在定高下兜住组件自身不外溢滚动条。 */
.cube-table {
  height: 100%;
  width: 100%;
  max-width: var(--cube-layout-content-max-width, 1530px);
  margin: 0 auto;
  box-sizing: border-box;
  /* 表格下方可能挂补充区，纵向内容超出时整体滚动而不是被裁掉 */
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 0;
}

/* 页头一行：标题/说明在左，导入与新增在右；与设计稿的 24px 标题 / 36px 主按钮一致 */
.ct-page-head {
  flex-shrink: 0;
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 18px;
}
.ct-page-heading {
  flex: 1 1 auto;
  min-width: 0;
}
.ct-page-actions {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  gap: 8px;
}
.ct-page-actions :deep(.el-button) {
  height: 36px;
  padding: 0 14px;
  margin-left: 0;
  font-size: 13px;
}
.ct-file {
  display: none;
}

.ct-share-banner {
  margin-bottom: 0;
}
.ct-load-state {
  flex-shrink: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 8px 14px;
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 10px;
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
  font-size: 12px;
}

/* 表格下方的补充区：与表格区之间留白，自身不参与表格的 flex 收缩 */
.ct-below {
  flex-shrink: 0;
  margin-top: 4px;
}

.cte-view-recommendation { color: var(--el-text-color-secondary); white-space: nowrap; }

/* 筛选卡：独立浅色描边卡片，不再与表格共用外框 */
.ct-filter {
  flex-shrink: 0;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: var(--cube-density-panel-radius, 16px);
  box-shadow: var(--wb-shadow-card);
  overflow: hidden;
}

.ct-panel {
  flex: 1;
  min-height: 0;
  display: flex;
  flex-direction: column;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: var(--cube-density-panel-radius, 16px);
  box-shadow: var(--wb-shadow-card);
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
  --el-table-border-color: var(--el-border-color-lighter);
  --el-table-header-bg-color: var(--el-fill-color-light);
  --el-table-row-hover-bg-color: var(--wb-row-hover);
}
/* 表头高 / 行高由 --cube-table-* 契约变量控制（见 cube-density.css），
   宿主按密度重写变量即可整体缩放，无需再写覆盖样式。
   两个变量都带本组件的历史值做 fallback：变量缺失时退回原样而不是塌成 auto。 */
.ct-table-wrap :deep(th.el-table__cell) {
  height: var(--cube-table-header-height, 44px);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 500;
}
.ct-table-wrap :deep(td.el-table__cell) {
  height: var(--cube-table-row-height, 54px);
}

/* 空态：居中柔和图标 + 说明（失败态沿用同一壳，只换文案） */
.ctg-empty-state {
  display: inline-flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 10px;
  padding: 26px 0;
}
.ctg-empty-mark {
  display: grid;
  place-items: center;
  width: 42px;
  height: 42px;
  border-radius: 13px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
}
.ctg-empty-mark .el-icon {
  font-size: 18px;
}
.ctg-empty {
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

@media (max-width: 760px) {
  .ct-page-head {
    align-items: stretch;
    flex-direction: column;
    gap: 11px;
  }
  .ct-page-actions {
    width: 100%;
  }
  .ct-page-actions :deep(.el-button) {
    flex: 1 1 0;
  }
  .ct-filter,
  .ct-panel {
    border-radius: 14px;
  }
}
</style>
