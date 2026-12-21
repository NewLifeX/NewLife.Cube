<script setup lang="ts">
/**
 * 列表页「高级」菜单
 *
 * 导入导出的唯一入口，同时收纳删除、分享、开发工具等低频/危险操作，按「导出 → 导入 → 删除 → 开发工具」分组：
 * 导出最常用（Excel 优先），导入次之，删除与开发工具属于危险操作放在后面。
 * 业务自定义工具栏按钮不进入本菜单，仍平铺在操作区。
 */
import { computed, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
import { ArrowDown, Delete, DocumentCopy, Download, FolderOpened, RefreshLeft, Share, Upload } from '@element-plus/icons-vue';
import { hasActiveSearch } from '../../engine/logic';
import { buildPagePresetSnippet } from '../../engine/pagePreset';
import { usePagePermissions } from '../../composables/usePagePermissions';
import type { CubeEngineContext, DevelopAction, ListShareResult } from '../../engine/types';
import type { CubeTableActions } from './types';
import type { ToolbarFlags } from './cubeTable.logic';
import CubeFileTypeIcon from './CubeFileTypeIcon.vue';

const props = defineProps<{
  ctx: CubeEngineContext;
  actions: CubeTableActions;
  flags: ToolbarFlags;
  /** 首选导出格式，排在导出项第一位；缺省 xlsx。五种格式始终都可用 */
  exportFormat?: string;
  /** 导入可选文件类型 */
  importAccept?: string;
}>();

const { t } = useI18n();
const permissions = usePagePermissions(props.ctx);
const fileInputRef = ref<HTMLInputElement | null>(null);

const EXPORT_OPTIONS = [
  { format: 'xlsx', labelKey: 'grid.exportExcel' },
  { format: 'csv', labelKey: 'grid.exportCsv' },
  { format: 'json', labelKey: 'grid.exportJson' },
  { format: 'xml', labelKey: 'grid.exportXml' },
  { format: 'zip', labelKey: 'grid.exportZip' },
] as const;

/** 导出项：exportFormat 指定的格式排第一，其余按固定顺序补齐，保证每种格式只有一个入口 */
const exportOptions = computed(() => {
  const raw = (props.exportFormat ?? 'xlsx').trim().toLowerCase();
  const preferred = raw === 'excel' || raw === '' ? 'xlsx' : raw;
  const options = [...EXPORT_OPTIONS].sort((a, b) => Number(b.format === preferred) - Number(a.format === preferred));
  return options.map((item) => ({ ...item, label: t(item.labelKey) }));
});

const hasQuery = computed(() => hasActiveSearch(props.ctx.keyword.value, props.ctx.searchModel));
const canImport = computed(
  () => props.flags.importFile && !props.flags.readOnly && permissions.canAdd.value,
);
/** 删除选中：勾选后出现，与批量条同一判定 */
const canDeleteSelected = computed(
  () =>
    props.flags.batchDelete &&
    !props.flags.readOnly &&
    permissions.canDelete.value &&
    props.ctx.selected.value.length > 0,
);
/** 删除全部：有数据且有删除权限即显示；无查询条件时置灰（引擎与后端都会拒绝无条件删除） */
const canDeleteAll = computed(
  () =>
    props.flags.batchDelete &&
    !props.flags.readOnly &&
    permissions.canDelete.value &&
    props.ctx.total.value > 0,
);
const showDevelop = computed(
  () => props.ctx.pageSetting.value.develop === true && props.ctx.pageSetting.value.isSystem === true,
);
/** 分享当前查询。已经打开的分享页不再生成新链接 */
const canShare = computed(() => !props.ctx.sharing.value);
const shareVisible = ref(false);
const shareLoading = ref(false);
const shareError = ref('');
const shareResult = ref<ListShareResult | null>(null);
const canClearTable = computed(
  () => showDevelop.value && !hasQuery.value && props.ctx.total.value > 0,
);

const visible = computed(
  () =>
    props.flags.advanced &&
    Boolean(
      props.flags.exportFile ||
        canImport.value ||
        canDeleteSelected.value ||
        canDeleteAll.value ||
        canShare.value ||
        showDevelop.value,
    ),
);

/** 危险操作确认：统一「危险色 + 明确动词」，避免默认 OK/Cancel 英文按钮 */
async function confirmDanger(message: string, title: string): Promise<boolean> {
  try {
    await ElMessageBox.confirm(message, title, {
      type: 'warning',
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
      confirmButtonClass: 'el-button--danger',
    });
    return true;
  } catch {
    return false;
  }
}

function openFilePicker(): void {
  fileInputRef.value?.click();
}

async function onFileChange(event: Event): Promise<void> {
  await props.actions.onImportFileChange(event);
}

async function deleteSelected(): Promise<void> {
  await props.actions.removeSelectedRows();
}

async function deleteAll(): Promise<void> {
  if (!(await confirmDanger(t('grid.deleteAllConfirm', { count: props.ctx.total.value }), t('grid.deleteAll'))))
    return;
  await props.ctx.removeAll();
}

async function develop(act: DevelopAction): Promise<void> {
  if (act === 'Restore') {
    if (!(await confirmDanger(t('grid.restoreConfirm'), t('grid.restore')))) return;
  } else if (act === 'Clear') {
    if (
      !(await confirmDanger(
        t('grid.clearTableConfirm', { count: props.ctx.total.value }),
        t('grid.clearTable'),
      ))
    )
      return;
  }
  await props.ctx.developAction(act);
}

async function onCommand(command: string): Promise<void> {
  if (props.ctx.submitting.value) return;

  if (command === 'import') {
    openFilePicker();
    return;
  }
  if (command.startsWith('export:')) {
    await props.ctx.exportFile(command.slice('export:'.length));
    return;
  }
  if (command === 'delete-selected') {
    await deleteSelected();
    return;
  }
  if (command === 'delete-all') {
    await deleteAll();
    return;
  }
  if (command === 'backup') {
    await develop('Backup');
    return;
  }
  if (command === 'backup-export') {
    await develop('BackupAndExport');
    return;
  }
  if (command === 'restore') {
    await develop('Restore');
    return;
  }
  if (command === 'clear') {
    await develop('Clear');
    return;
  }
  if (command === 'share') {
    await openShare();
    return;
  }
  if (command === 'preset') {
    await copyPreset();
  }
}

async function openShare(): Promise<void> {
  shareVisible.value = true;
  shareLoading.value = true;
  shareError.value = '';
  shareResult.value = null;
  const result = await props.ctx.shareList();
  shareLoading.value = false;
  if (!result) {
    shareError.value = t('grid.shareFailed');
    return;
  }
  shareResult.value = result;
}

async function copyShare(): Promise<void> {
  const url = shareResult.value?.url;
  if (!url) {
    ElMessage.warning(t('grid.shareEmpty'));
    return;
  }
  try {
    await navigator.clipboard.writeText(url);
    ElMessage.success(t('grid.shareCopied'));
  } catch {
    shareError.value = t('grid.shareFailed');
  }
}

async function revokeShare(): Promise<void> {
  const token = shareResult.value?.token;
  if (!token) return;
  const ok = await props.ctx.revokeShare(token);
  if (ok) {
    shareResult.value = null;
    shareVisible.value = false;
  }
}

async function copyPreset(): Promise<void> {
  const prefix = props.ctx.apiPrefix.value || '';
  const routePath = prefix.replace(/^\/api/i, '') || '/';
  const snippet = buildPagePresetSnippet(routePath);
  try {
    await navigator.clipboard.writeText(snippet);
    ElMessage.success(t('grid.presetCopied'));
  } catch {
    ElMessage.error(t('grid.shareFailed'));
  }
}
</script>

<template>
  <el-dropdown v-if="visible" trigger="click" :disabled="ctx.submitting.value" @command="onCommand">
    <!-- 默认尺寸，与工具栏齿轮/刷新及搜索区按钮同高同圆角 -->
    <el-button data-role="advanced">
      <span class="ctam-label">{{ t('grid.advanced') }}</span>
      <el-icon class="el-icon--right"><ArrowDown /></el-icon>
    </el-button>

    <template #dropdown>
      <el-dropdown-menu class="ctam-menu">
        <!-- 第一组：导出。最常用的格式排第一，缺省为 Excel -->
        <template v-if="flags.exportFile">
          <el-dropdown-item
            v-for="item in exportOptions"
            :key="item.format"
            :command="`export:${item.format}`"
            :disabled="ctx.submitting.value"
          >
            <span class="ctam-item">
              <CubeFileTypeIcon :format="item.format" />
              <span>{{ item.label }}</span>
            </span>
          </el-dropdown-item>
        </template>

        <!-- 第二组：导入 -->
        <el-dropdown-item
          v-if="canImport"
          command="import"
          :icon="Upload"
          :divided="flags.exportFile"
          :disabled="ctx.submitting.value"
        >
          {{ t('grid.import') }}
        </el-dropdown-item>

        <!-- 第三组：删除。删除选中随勾选出现；删除全部无查询条件时置灰 -->
        <el-dropdown-item
          v-if="canDeleteSelected"
          command="delete-selected"
          :icon="Delete"
          :divided="flags.exportFile || canImport"
          class="ctam-danger"
          :disabled="ctx.submitting.value"
        >
          {{ t('grid.batchDeleteCount', { count: ctx.selected.value.length }) }}
        </el-dropdown-item>
        <el-dropdown-item
          v-if="canDeleteAll"
          command="delete-all"
          :icon="Delete"
          :divided="!canDeleteSelected && (flags.exportFile || canImport)"
          class="ctam-danger"
          :disabled="ctx.submitting.value || !hasQuery"
          :title="hasQuery ? undefined : t('engine.deleteAllNeedQuery')"
        >
          {{ t('grid.deleteAll') }}
        </el-dropdown-item>

        <el-dropdown-item
          v-if="canShare"
          command="share"
          :icon="Share"
          :divided="flags.exportFile || canImport || canDeleteSelected || canDeleteAll"
          :disabled="ctx.submitting.value"
        >
          {{ t('grid.share') }}
        </el-dropdown-item>

        <!-- 第四组：开发工具 -->
        <el-dropdown-item
          v-if="showDevelop"
          command="backup"
          :icon="FolderOpened"
          :divided="flags.exportFile || canImport || canDeleteSelected || canDeleteAll"
          :disabled="ctx.submitting.value"
        >
          {{ t('grid.backup') }}
        </el-dropdown-item>
        <el-dropdown-item v-if="showDevelop" command="backup-export" :icon="Download" :disabled="ctx.submitting.value">
          {{ t('grid.backupAndExport') }}
        </el-dropdown-item>
        <el-dropdown-item v-if="showDevelop" command="restore" :icon="RefreshLeft" :disabled="ctx.submitting.value">
          {{ t('grid.restore') }}
        </el-dropdown-item>
        <el-dropdown-item
          v-if="canClearTable"
          command="clear"
          :icon="Delete"
          class="ctam-danger"
          :disabled="ctx.submitting.value"
        >
          {{ t('grid.clearTable') }}
        </el-dropdown-item>
        <el-dropdown-item v-if="showDevelop" command="preset" :icon="DocumentCopy" :disabled="ctx.submitting.value">
          {{ t('grid.presetCopy') }}
        </el-dropdown-item>
      </el-dropdown-menu>
    </template>
  </el-dropdown>

  <el-dialog v-model="shareVisible" :title="t('grid.shareTitle')" width="520px" append-to-body>
    <div v-loading="shareLoading">
      <el-alert v-if="shareError" :title="shareError" type="error" show-icon :closable="false" />
      <template v-else-if="shareResult">
        <p class="ctam-share-expire">{{ t('grid.shareExpire', { time: shareResult.expire || '-' }) }}</p>
        <input class="ctam-share-url" data-role="share-url" :value="shareResult.url" readonly />
      </template>
      <el-empty v-else-if="!shareLoading" :description="t('grid.shareEmpty')" />
    </div>
    <template #footer>
      <el-button @click="shareVisible = false">{{ t('button.cancel') }}</el-button>
      <el-button v-if="shareResult" type="danger" plain @click="revokeShare">{{ t('grid.shareRevoke') }}</el-button>
      <el-button v-if="shareResult" type="primary" data-role="share-copy" @click="copyShare">
        {{ t('grid.shareCopy') }}
      </el-button>
    </template>
  </el-dialog>

  <input
    ref="fileInputRef"
    class="ctam-file"
    type="file"
    :accept="importAccept ?? '.xlsx,.xls,.csv,.json,.zip'"
    data-role="advanced-import-file"
    @change="onFileChange"
  />
</template>

<style scoped>
.ctam-file {
  display: none;
}
.ctam-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  line-height: 1;
}
.ctam-share-url {
  width: 100%;
  margin-top: 8px;
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-light);
  border: 1px solid var(--el-border-color);
  border-radius: var(--el-border-radius-base);
}
.ctam-menu :deep(.ctam-danger) {
  color: var(--el-color-danger);
}
.ctam-menu :deep(.ctam-danger .el-icon) {
  color: inherit;
}
@media (max-width: 760px) {
  .ctam-label {
    display: none;
  }
}
</style>
