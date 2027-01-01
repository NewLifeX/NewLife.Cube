<script setup lang="ts">
/** 数据表字段配置抽屉：字段四组编辑、脏状态、表设置与删除确认 */
import { computed, ref, watch } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  ArrowLeft,
  CircleCheck,
  Close,
  Delete,
  Document,
  Grid,
  Lock,
  Plus,
  Search,
  View,
  WarningFilled,
} from '@element-plus/icons-vue';
import {
  createEntity,
  dataStudioApi,
  deleteEntity,
  errorMessage,
  fetchCollection,
  updateEntity,
  type StudioColumn,
  type StudioDatabase,
  type StudioTable,
} from '../api';
import { formatDateTime } from '../datastudio.logic';
import {
  buildFieldCreatePayload,
  buildFieldDrafts,
  cloneFieldDrafts,
  countDirtyFields,
  createNewFieldDraft,
  dataTypeOptionsWith,
  diffFieldDraft,
  dirtyFieldKeys,
  fieldTypeLabel,
  filterFieldDrafts,
  itemTypeOptionsWith,
  sortFieldDrafts,
  validateAllFieldDrafts,
  type FieldDraft,
  type FieldErrorMap,
} from '../tables/fieldDraft.logic';
import {
  buildTableSettingsPayload,
  cloneTableSettingsDraft,
  createTableSettingsDraft,
  isTableSettingsDirty,
  validateTableSettings,
  type TableSettingsDraft,
} from '../tables/tableSettings.logic';
import { connectionName, connectionOptionLabel, findConnection } from '../tables/tables.logic';
import TableSettingsPanel from './TableSettingsPanel.vue';

defineOptions({ name: 'TableFieldDrawer' });

const props = defineProps<{
  modelValue: boolean;
  table: StudioTable | null;
  databases: StudioDatabase[];
}>();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  changed: [];
  deleted: [id: number];
}>();

function createEmptyTableSettings(): TableSettingsDraft {
  return {
    displayName: '',
    name: '',
    tableName: '',
    databaseId: 0,
    sort: 0,
    enable: false,
    description: '',
    rowFilter: '',
    systemRoles: '',
  };
}

const activeTab = ref<'fields' | 'table'>('fields');
const loadingFields = ref(false);
const fieldsError = ref('');
const workFields = ref<FieldDraft[]>([]);
const origFields = ref<FieldDraft[]>([]);
const selectedKey = ref<string | null>(null);
const fieldSearch = ref('');
const fieldErrors = ref<Record<string, FieldErrorMap>>({});
const savingFields = ref(false);
const deletingField = ref(false);
const newFieldSeq = ref(0);

const workTable = ref<TableSettingsDraft>(createEmptyTableSettings());
const origTable = ref<TableSettingsDraft>(createEmptyTableSettings());
const settingsErrors = ref<Record<string, string>>({});
const savingTable = ref(false);

const deleteVisible = ref(false);
const deleteAck = ref(false);
const deletingTable = ref(false);
const deleteError = ref('');

const drawerTableId = computed(() => (props.table?.id == null ? null : Number(props.table.id)));
const drawerTitle = computed(
  () => workTable.value.displayName.trim() || props.table?.name || '数据表',
);
const tableCode = computed(() => props.table?.name || workTable.value.name);
const relatedConnection = computed(() => findConnection(props.databases, props.table?.databaseId));
const connectionNameText = computed(() => connectionName(relatedConnection.value));
const databaseLabel = computed(() =>
  relatedConnection.value ? connectionOptionLabel(relatedConnection.value) : '未关联',
);
const rowPermissionConfigured = computed(() => workTable.value.rowFilter.trim().length > 0);

const enabledFieldCount = computed(() => workFields.value.filter((draft) => draft.enable).length);
const sensitiveCount = computed(() => workFields.value.filter((draft) => draft.sensitive).length);
const disabledCount = computed(() => workFields.value.filter((draft) => !draft.enable).length);
const dirtyKeys = computed(() => dirtyFieldKeys(workFields.value, origFields.value));
const dirtyFieldCount = computed(() => countDirtyFields(workFields.value, origFields.value));
const tableDirty = computed(() => isTableSettingsDirty(workTable.value, origTable.value));
const anyDirty = computed(() => dirtyFieldCount.value > 0 || tableDirty.value);
const saving = computed(() => savingFields.value || savingTable.value);

const selectedField = computed(
  () => workFields.value.find((draft) => draft.key === selectedKey.value) ?? null,
);
const selectedErrors = computed<FieldErrorMap>(() =>
  selectedKey.value ? (fieldErrors.value[selectedKey.value] ?? {}) : {},
);
const visibleFields = computed(() =>
  filterFieldDrafts(sortFieldDrafts(workFields.value), fieldSearch.value),
);
const itemTypeOptions = computed(() => itemTypeOptionsWith(selectedField.value?.itemType ?? ''));
const dataTypeOptions = computed(() => dataTypeOptionsWith(selectedField.value?.dataType ?? ''));

const currentDirtyCount = computed(() => {
  if (activeTab.value === 'fields') return dirtyFieldCount.value;
  return tableDirty.value ? 1 : 0;
});

const saveLabel = computed(() => (activeTab.value === 'fields' ? '保存字段配置' : '保存表设置'));
const dirtyPillText = computed(() => {
  if (saving.value) return '正在保存…';
  const parts: string[] = [];
  if (activeTab.value === 'fields') {
    if (dirtyFieldCount.value > 0) parts.push(`${dirtyFieldCount.value} 个字段有未保存更改`);
    if (tableDirty.value) parts.push('表设置也有未保存更改');
  } else {
    if (tableDirty.value) parts.push('表设置与行级权限有未保存更改');
    if (dirtyFieldCount.value > 0) parts.push(`字段配置也有 ${dirtyFieldCount.value} 个未保存`);
  }
  return parts.length > 0 ? parts.join(' · ') : '所有更改已保存';
});

function isDirtyDraft(draft: FieldDraft): boolean {
  return dirtyKeys.value.has(draft.key);
}

function errorOf(prop: string): string {
  return selectedErrors.value[prop] ?? '';
}

async function fetchAllColumns(tableId: number): Promise<StudioColumn[]> {
  const rows: StudioColumn[] = [];
  const pageSize = 500;
  for (let pageIndex = 1; pageIndex <= 20; pageIndex++) {
    const result = await fetchCollection<StudioColumn>(dataStudioApi.columns, {
      pageIndex,
      pageSize,
      TableId: tableId,
    });
    const chunk = result.data;
    rows.push(...chunk);
    if (chunk.length < pageSize) break;
    if (result.total > 0 && rows.length >= result.total) break;
  }
  return rows;
}

async function reloadFields(tableId: number, preferredName?: string | null): Promise<boolean> {
  loadingFields.value = true;
  fieldsError.value = '';
  try {
    const columns = await fetchAllColumns(tableId);
    const drafts = buildFieldDrafts(columns, tableId);
    workFields.value = drafts;
    origFields.value = cloneFieldDrafts(drafts);
    fieldErrors.value = {};
    const preferred = preferredName
      ? drafts.find(
          (draft) => draft.name.trim().toLowerCase() === preferredName.trim().toLowerCase(),
        )
      : undefined;
    const selected = preferred ?? drafts[0] ?? null;
    selectedKey.value = selected ? selected.key : null;
    return true;
  } catch (err) {
    fieldsError.value = errorMessage(err);
    workFields.value = [];
    origFields.value = [];
    selectedKey.value = null;
    return false;
  } finally {
    loadingFields.value = false;
  }
}

async function initDrawer(): Promise<void> {
  if (!props.table || props.table.id == null) return;
  activeTab.value = 'fields';
  fieldSearch.value = '';
  fieldErrors.value = {};
  settingsErrors.value = {};
  deleteVisible.value = false;
  deleteAck.value = false;
  deleteError.value = '';
  newFieldSeq.value = 0;
  const draft = createTableSettingsDraft(props.table);
  workTable.value = draft;
  origTable.value = cloneTableSettingsDraft(draft);
  workFields.value = [];
  origFields.value = [];
  selectedKey.value = null;
  await reloadFields(Number(props.table.id));
}

watch(
  () => [props.modelValue, props.table?.id] as const,
  ([visible, id], oldValue) => {
    if (!visible) return;
    const wasVisible = oldValue?.[0] === true;
    const oldId = oldValue?.[1];
    if (!wasVisible || String(id) !== String(oldId)) void initDrawer();
  },
  { immediate: true },
);

function retryLoadFields(): void {
  const tableId = drawerTableId.value;
  if (tableId != null) void reloadFields(tableId);
}

function dirtySummary(): string {
  const parts: string[] = [];
  if (dirtyFieldCount.value > 0) parts.push(`${dirtyFieldCount.value} 个字段的更改`);
  if (tableDirty.value) parts.push('表设置与行级权限的更改');
  return parts.join('、');
}

async function confirmCloseDirty(): Promise<boolean> {
  if (!anyDirty.value) return true;
  try {
    await ElMessageBox.confirm(
      `以下更改尚未保存：${dirtySummary()}。关闭后这些更改将丢失；点击「继续编辑」可返回抽屉并保存。`,
      '放弃未保存的更改？',
      { type: 'warning', confirmButtonText: '放弃并关闭', cancelButtonText: '继续编辑' },
    );
    return true;
  } catch {
    return false;
  }
}

async function attemptClose(): Promise<void> {
  if (saving.value) {
    ElMessage.info('正在保存，请稍候');
    return;
  }
  if (await confirmCloseDirty()) emit('update:modelValue', false);
}

function handleBeforeClose(done: () => void): void {
  if (saving.value) {
    ElMessage.info('正在保存，请稍候');
    return;
  }
  void (async () => {
    if (await confirmCloseDirty()) done();
  })();
}

function handleVisibleChange(value: boolean): void {
  emit('update:modelValue', value);
}

function selectField(key: string): void {
  selectedKey.value = key;
}

function addField(): void {
  if (drawerTableId.value == null) return;
  newFieldSeq.value += 1;
  const draft = createNewFieldDraft(workFields.value, `new-${newFieldSeq.value}`);
  workFields.value = [...workFields.value, draft];
  selectedKey.value = draft.key;
  fieldSearch.value = '';
  activeTab.value = 'fields';
}

function removeDraftLocally(key: string): void {
  const index = workFields.value.findIndex((draft) => draft.key === key);
  const next = workFields.value.filter((draft) => draft.key !== key);
  workFields.value = next;
  origFields.value = origFields.value.filter((draft) => draft.key !== key);
  if (fieldErrors.value[key]) {
    const nextErrors = { ...fieldErrors.value };
    delete nextErrors[key];
    fieldErrors.value = nextErrors;
  }
  if (selectedKey.value === key) {
    const fallbackIndex = Math.min(index, next.length - 1);
    selectedKey.value = fallbackIndex >= 0 ? next[fallbackIndex].key : null;
  }
}

async function removeSelectedField(): Promise<void> {
  const draft = selectedField.value;
  if (!draft || deletingField.value) return;
  const label = draft.displayName.trim() || draft.name.trim() || '新字段';
  try {
    await ElMessageBox.confirm(
      draft.id == null
        ? `删除新字段「${label}」后，其尚未保存的配置也会一并丢弃。`
        : `删除字段「${label}」后将同时移除它的展示、表单、校验与权限配置，且不可撤销；物理表中的列不会被删除。`,
      `删除字段「${label}」？`,
      { type: 'warning', confirmButtonText: '确认删除', cancelButtonText: '取消' },
    );
  } catch {
    return;
  }
  if (draft.id == null) {
    removeDraftLocally(draft.key);
    return;
  }
  deletingField.value = true;
  try {
    await deleteEntity(dataStudioApi.columns, draft.id);
    removeDraftLocally(draft.key);
    ElMessage.success(`已删除字段「${label}」`);
    emit('changed');
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    deletingField.value = false;
  }
}

function setSelectedNumber(prop: 'sort' | 'length', value: number | undefined): void {
  const draft = selectedField.value;
  if (!draft) return;
  const n = Math.floor(Number(value));
  draft[prop] = Number.isFinite(n) && n > 0 ? n : 0;
}

function discardCurrent(): void {
  if (saving.value) return;
  if (activeTab.value === 'fields') {
    if (dirtyFieldCount.value === 0) return;
    const currentName = selectedField.value?.name ?? null;
    workFields.value = cloneFieldDrafts(origFields.value);
    fieldErrors.value = {};
    const preferred = currentName
      ? workFields.value.find(
          (draft) => draft.name.trim().toLowerCase() === currentName.trim().toLowerCase(),
        )
      : undefined;
    selectedKey.value = (preferred ?? workFields.value[0])?.key ?? null;
    ElMessage.info('已放弃未保存的字段更改');
  } else {
    if (!tableDirty.value) return;
    workTable.value = cloneTableSettingsDraft(origTable.value);
    settingsErrors.value = {};
    ElMessage.info('已放弃未保存的表设置更改');
  }
}

async function saveFields(): Promise<void> {
  const tableId = drawerTableId.value;
  if (tableId == null || savingFields.value) return;
  const validation = validateAllFieldDrafts(workFields.value);
  fieldErrors.value = validation.errors;
  if (!validation.valid) {
    activeTab.value = 'fields';
    if (validation.firstInvalidKey) selectedKey.value = validation.firstInvalidKey;
    ElMessage.error('保存失败：请先修正字段配置中的错误');
    return;
  }
  const dirty = dirtyFieldKeys(workFields.value, origFields.value);
  if (dirty.size === 0) return;
  const preferredName = selectedField.value?.name ?? null;
  savingFields.value = true;
  let succeeded = 0;
  try {
    for (const draft of workFields.value) {
      if (!dirty.has(draft.key)) continue;
      if (draft.id == null) {
        await createEntity<StudioColumn>(
          dataStudioApi.columns,
          buildFieldCreatePayload(draft, tableId),
        );
      } else {
        const original = origFields.value.find((item) => item.key === draft.key);
        const payload = original ? diffFieldDraft(draft, original) : null;
        if (!payload || Object.keys(payload).length === 0) continue;
        await updateEntity<StudioColumn>(dataStudioApi.columns, draft.id, payload);
      }
      succeeded += 1;
    }
  } catch (err) {
    ElMessage.error(errorMessage(err));
    if (succeeded > 0) {
      await reloadFields(tableId);
      emit('changed');
    }
    savingFields.value = false;
    return;
  }
  const reloaded = await reloadFields(tableId, preferredName);
  savingFields.value = false;
  if (reloaded) {
    ElMessage.success(
      `已保存「${workTable.value.displayName.trim() || props.table?.name || ''}」的字段配置`,
    );
  } else {
    ElMessage.error('字段已保存，但重新加载字段失败，请稍后重试或刷新页面');
  }
  emit('changed');
}

async function saveTable(): Promise<void> {
  const tableId = drawerTableId.value;
  if (tableId == null || savingTable.value) return;
  const errors = validateTableSettings(workTable.value);
  settingsErrors.value = errors;
  if (Object.keys(errors).length > 0) {
    activeTab.value = 'table';
    ElMessage.error('保存失败：请先修正表设置中的错误');
    return;
  }
  savingTable.value = true;
  try {
    await updateEntity<StudioTable>(
      dataStudioApi.tables,
      tableId,
      buildTableSettingsPayload(workTable.value),
    );
    const normalized: TableSettingsDraft = {
      ...workTable.value,
      displayName: workTable.value.displayName.trim(),
      tableName: workTable.value.tableName.trim(),
      description: workTable.value.description.trim(),
      rowFilter: workTable.value.rowFilter.trim(),
      systemRoles: workTable.value.systemRoles.trim(),
    };
    workTable.value = normalized;
    origTable.value = cloneTableSettingsDraft(normalized);
    settingsErrors.value = {};
    ElMessage.success('已保存表设置与行级权限');
    emit('changed');
  } catch (err) {
    ElMessage.error(errorMessage(err));
  } finally {
    savingTable.value = false;
  }
}

async function saveCurrent(): Promise<void> {
  if (saving.value) return;
  if (activeTab.value === 'fields') await saveFields();
  else await saveTable();
}

function applySettings(value: TableSettingsDraft): void {
  workTable.value = value;
  if (Object.keys(settingsErrors.value).length > 0) settingsErrors.value = {};
}

function goToRowPermission(): void {
  activeTab.value = 'table';
}

function openDeleteConfirm(): void {
  deleteAck.value = false;
  deleteError.value = '';
  deleteVisible.value = true;
}

async function confirmDeleteTable(): Promise<void> {
  const tableId = drawerTableId.value;
  if (tableId == null || deletingTable.value) return;
  if (!deleteAck.value) {
    ElMessage.warning('请先勾选已知悉');
    return;
  }
  deletingTable.value = true;
  deleteError.value = '';
  try {
    await deleteEntity(dataStudioApi.tables, tableId);
    deleteVisible.value = false;
    ElMessage.success(`已删除数据表「${drawerTitle.value}」`);
    emit('deleted', tableId);
    emit('update:modelValue', false);
  } catch (err) {
    deleteError.value = errorMessage(err);
    ElMessage.error(deleteError.value);
  } finally {
    deletingTable.value = false;
  }
}
</script>

<template>
  <el-drawer
    :model-value="modelValue"
    size="min(880px, 100vw)"
    :with-header="false"
    :before-close="handleBeforeClose"
    body-class="ds-field-drawer-body"
    class="ds-field-drawer"
    @update:model-value="handleVisibleChange"
  >
    <div v-if="props.table" class="ds-drawer-root">
      <div class="ds-drawer-top">
        <button type="button" class="ds-back-link" @click="attemptClose">
          <el-icon><ArrowLeft /></el-icon>
          返回数据表
        </button>
        <el-button circle text :icon="Close" aria-label="关闭抽屉" @click="attemptClose" />
      </div>

      <div class="ds-drawer-head">
        <div class="ds-drawer-title-row">
          <h2 class="ds-drawer-title">{{ drawerTitle }}</h2>
          <code class="ds-drawer-code">{{ tableCode }}</code>
          <span class="ds-pill ds-pill-primary"
            ><el-icon><Grid /></el-icon>数据表</span
          >
          <span v-if="rowPermissionConfigured" class="ds-pill ds-pill-success"
            ><el-icon><Lock /></el-icon>行级权限</span
          >
          <span class="ds-drawer-enable">
            <span class="ds-muted">{{ workTable.enable ? '已启用' : '已停用' }}</span>
            <el-switch v-model="workTable.enable" :disabled="saving" aria-label="启用数据表" />
          </span>
        </div>
        <div class="ds-drawer-meta">
          <span class="ds-drawer-meta-item"
            >所属连接 <b>{{ connectionNameText }}</b></span
          >
          <span class="ds-drawer-meta-item"
            >物理表
            <b
              ><code>{{ workTable.tableName || '—' }}</code></b
            ></span
          >
          <span class="ds-drawer-meta-item"
            ><b>{{ workFields.length }}</b> 个字段 · {{ enabledFieldCount }} 个启用</span
          >
          <span class="ds-drawer-meta-item"
            >最近更新 {{ formatDateTime(props.table?.updateTime) }}</span
          >
        </div>
      </div>

      <el-tabs v-model="activeTab" class="ds-drawer-tabs">
        <el-tab-pane name="fields">
          <template #label>
            <span class="ds-tab-label">
              字段配置
              <span class="ds-tab-count">{{ workFields.length }}</span>
              <span v-if="dirtyFieldCount > 0" class="ds-tab-dot" />
            </span>
          </template>

          <div class="ds-field-layout ds-two-col">
            <aside class="ds-field-aside" aria-label="字段列表">
              <div class="ds-field-aside-head">
                <div class="ds-field-aside-title">
                  字段列表
                  <span class="ds-muted"
                    >{{ enabledFieldCount }} 启用 / {{ workFields.length }} 个</span
                  >
                </div>
                <el-input
                  v-model="fieldSearch"
                  size="small"
                  placeholder="搜索字段名或编码"
                  clearable
                  :prefix-icon="Search"
                />
                <el-button class="ds-add-field" size="small" :icon="Plus" @click="addField"
                  >新增字段</el-button
                >
              </div>
              <div class="ds-side-list ds-field-list">
                <template v-if="loadingFields && workFields.length === 0">
                  <el-skeleton :rows="4" animated />
                </template>
                <template v-else-if="visibleFields.length === 0">
                  <div class="ds-field-list-empty ds-muted">
                    {{
                      fieldSearch.trim()
                        ? `没有匹配「${fieldSearch.trim()}」的字段`
                        : '还没有字段，点击「新增字段」开始配置'
                    }}
                  </div>
                </template>
                <template v-else>
                  <button
                    v-for="draft in visibleFields"
                    :key="draft.key"
                    type="button"
                    class="ds-side-item ds-field-item"
                    :class="{
                      'ds-side-item-active': draft.key === selectedKey,
                      'is-disabled': !draft.enable,
                    }"
                    @click="selectField(draft.key)"
                  >
                    <span class="ds-field-item-main">
                      <span class="ds-field-item-name">{{
                        draft.displayName.trim() || draft.name.trim() || '新字段'
                      }}</span>
                      <span class="ds-field-item-code">{{
                        draft.name.trim() || '未命名字段'
                      }}</span>
                    </span>
                    <span class="ds-field-item-tags">
                      <span v-if="draft.primaryKey" class="ds-field-mark ds-field-mark-primary"
                        >PK</span
                      >
                      <span v-if="draft.sensitive" class="ds-field-mark ds-field-mark-danger"
                        >敏感</span
                      >
                      <span v-if="!draft.enable" class="ds-field-mark">停用</span>
                      <span v-if="isDirtyDraft(draft)" class="ds-field-dot" title="有未保存更改" />
                    </span>
                  </button>
                </template>
              </div>
              <div class="ds-field-aside-foot ds-muted">
                <span>{{ sensitiveCount }} 个敏感字段</span>
                <span>{{ disabledCount }} 个停用</span>
              </div>
            </aside>

            <section class="ds-field-editor" aria-label="字段编辑器">
              <el-alert
                v-if="fieldsError"
                type="error"
                :closable="false"
                show-icon
                :title="fieldsError"
              >
                <el-button
                  size="small"
                  type="primary"
                  :loading="loadingFields"
                  @click="retryLoadFields"
                >
                  重新加载字段
                </el-button>
              </el-alert>
              <div
                v-else-if="loadingFields && workFields.length === 0"
                class="ds-field-editor-loading"
              >
                <el-skeleton :rows="9" animated />
              </div>
              <el-empty
                v-else-if="workFields.length === 0"
                description="这个数据表还没有字段"
                :image-size="72"
              >
                <el-button type="primary" :icon="Plus" @click="addField">新增字段</el-button>
              </el-empty>
              <template v-else-if="selectedField">
                <div class="ds-field-editor-head">
                  <div class="ds-field-editor-title">
                    <div class="ds-field-editor-name">
                      {{
                        selectedField.displayName.trim() || selectedField.name.trim() || '新字段'
                      }}
                      <code>{{ selectedField.name.trim() || '未命名字段' }}</code>
                    </div>
                    <div class="ds-muted ds-field-editor-sub">
                      {{ fieldTypeLabel(selectedField) }} · 排序 {{ selectedField.sort }}
                      <span v-if="isDirtyDraft(selectedField)" class="ds-unsaved-flag"
                        >· 未保存</span
                      >
                    </div>
                  </div>
                  <div class="ds-field-editor-actions">
                    <span v-if="selectedField.primaryKey" class="ds-pill ds-pill-primary"
                      >主键</span
                    >
                    <span v-if="selectedField.sensitive" class="ds-pill ds-pill-danger">敏感</span>
                    <span v-if="!selectedField.enable" class="ds-pill">已停用</span>
                    <el-button
                      link
                      type="danger"
                      :icon="Delete"
                      :loading="deletingField"
                      @click="removeSelectedField"
                    >
                      删除字段
                    </el-button>
                  </div>
                </div>

                <div v-if="selectedField.id == null" class="ds-field-group">
                  <div class="ds-group-head">
                    <span class="ds-group-title"
                      ><el-icon><Plus /></el-icon>新建字段</span
                    >
                    <span class="ds-group-hint"
                      >保存前可修改字段名与数据类型；字段名保存后不可在界面修改</span
                    >
                  </div>
                  <div class="ds-form-grid">
                    <div class="ds-fctl">
                      <label class="ds-fctl-label"
                        >字段名（Name） <span class="ds-required">*</span></label
                      >
                      <el-input
                        v-model="selectedField.name"
                        placeholder="例如 OrderNo"
                        maxlength="100"
                      />
                      <div v-if="errorOf('name')" class="ds-fctl-error">{{ errorOf('name') }}</div>
                    </div>
                    <div class="ds-fctl">
                      <label class="ds-fctl-label"
                        >数据类型（DataType） <span class="ds-required">*</span></label
                      >
                      <el-select
                        v-model="selectedField.dataType"
                        filterable
                        allow-create
                        default-first-option
                        placeholder="选择或输入数据类型"
                        style="width: 100%"
                      >
                        <el-option
                          v-for="type in dataTypeOptions"
                          :key="type"
                          :label="type"
                          :value="type"
                        />
                      </el-select>
                      <div v-if="errorOf('dataType')" class="ds-fctl-error">
                        {{ errorOf('dataType') }}
                      </div>
                    </div>
                  </div>
                </div>

                <div class="ds-field-group">
                  <div class="ds-group-head">
                    <span class="ds-group-title"
                      ><el-icon><View /></el-icon>展示</span
                    >
                    <span class="ds-group-hint">列表与详情如何呈现这个字段</span>
                  </div>
                  <div class="ds-form-grid">
                    <div class="ds-fctl ds-span-2">
                      <label class="ds-fctl-label">显示名 <span class="ds-required">*</span></label>
                      <el-input
                        v-model="selectedField.displayName"
                        placeholder="面向业务人员的字段名称"
                        maxlength="100"
                      />
                      <div v-if="errorOf('displayName')" class="ds-fctl-error">
                        {{ errorOf('displayName') }}
                      </div>
                    </div>
                    <div class="ds-fctl">
                      <label class="ds-fctl-label">列宽</label>
                      <el-input v-model="selectedField.width" placeholder="120" maxlength="50">
                        <template #append>px</template>
                      </el-input>
                      <div v-if="errorOf('width')" class="ds-fctl-error">
                        {{ errorOf('width') }}
                      </div>
                    </div>
                    <div class="ds-fctl">
                      <label class="ds-fctl-label">排序</label>
                      <el-input-number
                        :model-value="selectedField.sort"
                        :min="0"
                        :step="1"
                        :precision="0"
                        controls-position="right"
                        style="width: 100%"
                        @update:model-value="
                          (value: number | undefined) => setSelectedNumber('sort', value)
                        "
                      />
                      <div v-if="errorOf('sort')" class="ds-fctl-error">{{ errorOf('sort') }}</div>
                    </div>
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">列表显示</div>
                        <div class="ds-toggle-hint">出现在查询页表格中</div>
                      </div>
                      <el-switch v-model="selectedField.showInList" />
                    </div>
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">搜索显示</div>
                        <div class="ds-toggle-hint">作为查询条件展示给用户</div>
                      </div>
                      <el-switch v-model="selectedField.showInSearch" />
                    </div>
                  </div>
                </div>

                <div class="ds-field-group">
                  <div class="ds-group-head">
                    <span class="ds-group-title"
                      ><el-icon><Document /></el-icon>表单</span
                    >
                    <span class="ds-group-hint">添加 / 编辑 / 详情表单的控件与位置</span>
                  </div>
                  <div class="ds-form-grid">
                    <div class="ds-fctl">
                      <label class="ds-fctl-label">控件类型</label>
                      <el-select
                        v-model="selectedField.itemType"
                        placeholder="选择控件类型"
                        style="width: 100%"
                      >
                        <el-option
                          v-for="item in itemTypeOptions"
                          :key="item.value"
                          :label="item.label"
                          :value="item.value"
                        />
                      </el-select>
                      <div v-if="errorOf('itemType')" class="ds-fctl-error">
                        {{ errorOf('itemType') }}
                      </div>
                    </div>
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">只读</div>
                        <div class="ds-toggle-hint">表单中只展示，不允许修改</div>
                      </div>
                      <el-switch v-model="selectedField.isReadOnly" />
                    </div>
                    <div class="ds-fctl ds-span-2">
                      <label class="ds-fctl-label">表单位置</label>
                      <div class="ds-picks-tile">
                        <div class="ds-toggle-text">
                          <div class="ds-toggle-title">控制字段出现在哪些表单中</div>
                          <div class="ds-toggle-hint">勾选的表单类型会展示该字段</div>
                        </div>
                        <div class="ds-form-picks">
                          <el-checkbox v-model="selectedField.showInAddForm">新增表单</el-checkbox>
                          <el-checkbox v-model="selectedField.showInEditForm">编辑表单</el-checkbox>
                          <el-checkbox v-model="selectedField.showInDetailForm"
                            >详情表单</el-checkbox
                          >
                        </div>
                      </div>
                    </div>
                  </div>
                </div>

                <div class="ds-field-group">
                  <div class="ds-group-head">
                    <span class="ds-group-title"
                      ><el-icon><CircleCheck /></el-icon>校验</span
                    >
                    <span class="ds-group-hint">保存数据前的输入约束</span>
                  </div>
                  <div class="ds-form-grid">
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">必填</div>
                        <div class="ds-toggle-hint">提交时不允许为空</div>
                      </div>
                      <el-switch v-model="selectedField.isRequired" />
                    </div>
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">允许空</div>
                        <div class="ds-toggle-hint">与数据库可空属性保持一致</div>
                      </div>
                      <el-switch v-model="selectedField.nullable" />
                    </div>
                    <div class="ds-fctl">
                      <label class="ds-fctl-label">长度上限</label>
                      <el-input-number
                        :model-value="selectedField.length"
                        :min="0"
                        :step="1"
                        :precision="0"
                        controls-position="right"
                        style="width: 100%"
                        @update:model-value="
                          (value: number | undefined) => setSelectedNumber('length', value)
                        "
                      />
                      <div class="ds-fctl-hint">0 表示不限制长度。</div>
                      <div v-if="errorOf('length')" class="ds-fctl-error">
                        {{ errorOf('length') }}
                      </div>
                    </div>
                    <div class="ds-toggle-tile is-disabled">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">主键</div>
                        <div class="ds-toggle-hint">由物理表决定，不能在字段配置中修改</div>
                      </div>
                      <el-switch :model-value="selectedField.primaryKey" disabled />
                    </div>
                  </div>
                </div>

                <div class="ds-field-group">
                  <div class="ds-group-head">
                    <span class="ds-group-title"
                      ><el-icon><Lock /></el-icon>权限</span
                    >
                    <span class="ds-group-hint">字段级脱敏、停用与行级权限提示</span>
                  </div>
                  <div class="ds-form-grid">
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">敏感字段</div>
                        <div class="ds-toggle-hint">列表、详情与导出默认脱敏</div>
                      </div>
                      <el-switch v-model="selectedField.sensitive" />
                    </div>
                    <div class="ds-toggle-tile">
                      <div class="ds-toggle-text">
                        <div class="ds-toggle-title">启用字段</div>
                        <div class="ds-toggle-hint">停用后不参与列表、表单与查询</div>
                      </div>
                      <el-switch v-model="selectedField.enable" />
                    </div>
                    <div class="ds-fctl ds-span-2">
                      <div class="ds-perm-note">
                        <el-icon><Lock /></el-icon>
                        <span>
                          敏感字段（如手机号、邮箱）在列表与详情中脱敏展示，导出接口默认不返回明文。行级权限属于<b>数据表</b>级别，请到「表设置与行级权限」配置；当前表：
                          <code>{{ workTable.rowFilter.trim() || '未配置' }}</code
                          >。
                          <el-button link type="primary" @click="goToRowPermission"
                            >去设置行级权限 →</el-button
                          >
                        </span>
                      </div>
                    </div>
                  </div>
                </div>
              </template>
              <el-empty v-else description="请选择左侧字段" :image-size="72" />
            </section>
          </div>
        </el-tab-pane>

        <el-tab-pane name="table">
          <template #label>
            <span class="ds-tab-label">
              表设置与行级权限
              <span v-if="tableDirty" class="ds-tab-dot" />
            </span>
          </template>
          <TableSettingsPanel
            :model-value="workTable"
            :database-label="databaseLabel"
            :errors="settingsErrors"
            :field-count="workFields.length"
            @update:model-value="applySettings"
            @delete="openDeleteConfirm"
          />
        </el-tab-pane>
      </el-tabs>

      <div class="ds-drawer-foot">
        <span class="ds-dirty-pill" :class="{ 'is-dirty': anyDirty && !saving }">
          <span class="ds-dirty-dot" />
          {{ dirtyPillText }}
        </span>
        <div class="ds-foot-actions">
          <el-button :disabled="currentDirtyCount === 0 || saving" @click="discardCurrent"
            >放弃更改</el-button
          >
          <el-button
            type="primary"
            :loading="activeTab === 'fields' ? savingFields : savingTable"
            :disabled="currentDirtyCount === 0 || saving"
            @click="saveCurrent"
          >
            {{ saveLabel }}
          </el-button>
        </div>
      </div>
    </div>

    <el-dialog
      v-model="deleteVisible"
      :title="`删除数据表「${drawerTitle}」？`"
      width="520px"
      append-to-body
      :close-on-click-modal="false"
      :close-on-press-escape="!deletingTable"
      :show-close="!deletingTable"
    >
      <div class="ds-delete-dialog">
        <p class="ds-delete-sub">此操作不可撤销，请确认影响范围</p>
        <p>
          删除后将同时移除该数据表的
          <b>{{ workFields.length }} 个字段配置</b>，并影响引用它的页面与查询。
        </p>
        <ul class="ds-delete-list">
          <li>物理库中的表与数据 <b>不会被删除</b>，只是数据工坊不再读取它。</li>
          <li>该表的行级权限、字段展示、表单与校验配置将全部丢失。</li>
          <li>如果只是暂时不用，建议先在「表设置与行级权限」中关闭启用开关。</li>
        </ul>
        <el-alert type="warning" :closable="false" show-icon title="关联影响">
          后端会同时删除该数据表的字段配置并隐藏资源菜单；已引用该表的页面与查询可能失效。
        </el-alert>
        <div v-if="deleteError" class="ds-delete-error">
          <el-icon><WarningFilled /></el-icon>
          <span>{{ deleteError }}</span>
        </div>
        <el-checkbox v-model="deleteAck">
          我已知悉：删除「{{ drawerTitle }}」后不可恢复，关联查询会失效
        </el-checkbox>
      </div>
      <template #footer>
        <el-button :disabled="deletingTable" @click="deleteVisible = false">取消</el-button>
        <el-button
          type="danger"
          :disabled="!deleteAck"
          :loading="deletingTable"
          @click="confirmDeleteTable"
        >
          确认删除
        </el-button>
      </template>
    </el-dialog>
  </el-drawer>
</template>

<style scoped>
:global(.ds-field-drawer-body) {
  display: flex;
  flex-direction: column;
  padding: 0 !important;
  overflow: hidden;
}

.ds-drawer-root {
  display: flex;
  flex-direction: column;
  flex: 1;
  width: 100%;
  min-height: 0;
  height: 100%;
}

.ds-drawer-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 10px 16px 0;
}

.ds-back-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 0;
  font-size: 13px;
  background: transparent;
  border: none;
  cursor: pointer;
  color: var(--el-text-color-regular);
}

.ds-back-link:hover {
  color: var(--el-color-primary);
}

.ds-drawer-head {
  padding: 0 16px 10px;
}

.ds-drawer-title-row {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
  padding-top: 2px;
}

.ds-drawer-title {
  margin: 0;
  font-size: 20px;
  line-height: 1.4;
  font-weight: 700;
  color: var(--el-text-color-primary);
}

.ds-drawer-code {
  padding: 1px 6px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-drawer-enable {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-left: auto;
}

.ds-drawer-meta {
  display: flex;
  align-items: center;
  gap: 4px 16px;
  flex-wrap: wrap;
  margin-top: 6px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.ds-drawer-meta-item b {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.ds-drawer-meta-item code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
}

.ds-drawer-tabs {
  display: flex;
  flex: 1;
  flex-direction: column;
  min-height: 0;
}

.ds-drawer-tabs :deep(.el-tabs__header) {
  margin: 0;
  padding: 0 16px;
}

.ds-drawer-tabs :deep(.el-tabs__content) {
  flex: 1;
  min-height: 0;
  padding: 12px 16px;
  overflow: auto;
}

.ds-tab-label {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.ds-tab-count {
  padding: 0 6px;
  font-size: 12px;
  line-height: 18px;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
  border-radius: 999px;
}

.ds-tab-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--el-color-warning);
}

.ds-field-aside {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-width: 0;
  padding: 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}

.ds-field-aside-head {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.ds-field-aside-title {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.ds-add-field {
  width: 100%;
}

.ds-field-list {
  max-height: 46vh;
  overflow: auto;
}

.ds-field-item {
  flex-direction: row;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  width: 100%;
  font: inherit;
}

.ds-field-item.is-disabled .ds-field-item-name,
.ds-field-item.is-disabled .ds-field-item-code {
  opacity: 0.6;
}

.ds-field-item-main {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
}

.ds-field-item-name {
  overflow: hidden;
  font-size: 13px;
  line-height: 1.5;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--el-text-color-primary);
}

.ds-field-item-code {
  overflow: hidden;
  font-size: 11px;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--el-text-color-secondary);
}

.ds-field-item-tags {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex: none;
}

.ds-field-mark {
  padding: 0 4px;
  font-size: 10px;
  line-height: 16px;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-field-mark-primary {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.ds-field-mark-danger {
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
}

.ds-field-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--el-color-warning);
}

.ds-field-list-empty {
  padding: 16px 6px;
  line-height: 1.6;
  text-align: center;
}

.ds-field-aside-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-top: 6px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.ds-field-editor {
  min-width: 0;
}

.ds-field-editor-loading {
  padding: 8px;
}

.ds-field-editor-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  padding: 10px 12px;
  margin-bottom: 10px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.ds-field-editor-title {
  min-width: 0;
}

.ds-field-editor-name {
  font-size: 15px;
  font-weight: 600;
  line-height: 1.5;
  color: var(--el-text-color-primary);
}

.ds-field-editor-name code {
  margin-left: 6px;
  padding: 1px 5px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  font-weight: 500;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-field-editor-sub {
  margin-top: 2px;
}

.ds-field-editor-actions {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}

.ds-unsaved-flag {
  font-weight: 600;
  color: var(--el-color-warning);
}

.ds-field-group {
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}

.ds-field-group + .ds-field-group {
  margin-top: 10px;
}

.ds-group-head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
  margin-bottom: 10px;
}

.ds-group-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.ds-group-hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.ds-fctl {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.ds-fctl-label {
  font-size: 13px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
}

.ds-required {
  color: var(--el-color-danger);
}

.ds-fctl-hint {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}

.ds-fctl-error {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-color-danger);
}

.ds-toggle-tile {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 8px 10px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.ds-toggle-tile.is-disabled {
  opacity: 0.75;
}

.ds-toggle-text {
  min-width: 0;
}

.ds-toggle-title {
  font-size: 12px;
  font-weight: 600;
  line-height: 1.5;
  color: var(--el-text-color-primary);
}

.ds-toggle-hint {
  font-size: 11px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}

.ds-picks-tile {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 8px 10px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.ds-form-picks {
  display: flex;
  align-items: center;
  gap: 4px 12px;
  flex-wrap: wrap;
}

.ds-perm-note {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  padding: 10px 12px;
  font-size: 12px;
  line-height: 1.7;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.ds-perm-note code {
  padding: 1px 4px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-drawer-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  flex: none;
  padding: 12px 16px;
  border-top: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color);
}

.ds-dirty-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 4px 10px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-light);
  border-radius: 999px;
}

.ds-dirty-pill.is-dirty {
  color: var(--el-color-warning);
  background: var(--el-color-warning-light-9);
}

.ds-dirty-dot {
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: currentColor;
}

.ds-foot-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.ds-delete-dialog {
  display: flex;
  flex-direction: column;
  gap: 10px;
  font-size: 13px;
  line-height: 1.7;
  color: var(--el-text-color-regular);
}

.ds-delete-dialog p {
  margin: 0;
}

.ds-delete-sub {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.ds-delete-list {
  margin: 0;
  padding-left: 18px;
}

.ds-delete-error {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  padding: 8px 10px;
  font-size: 12px;
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 8px;
}

@media (max-width: 900px) {
  .ds-field-list {
    max-height: none;
  }

  .ds-drawer-enable {
    margin-left: 0;
  }
}
</style>
