<script setup lang="ts">
/**
 * 角色权限工作区（CubeTable `#table` 插槽内容）。
 *
 * 左侧：由 CubeTable 引擎驱动的角色列表（复用 CubeTableSearch 的元数据搜索/筛选），
 * 右侧：当前角色的权限矩阵（从 PermissionTree 本地派生）、数据范围展示与保存反馈。
 * 增删改弹窗、分页、导入导出仍由外层 CubeTable 提供。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import {
  ArrowDown,
  ArrowRight,
  Delete,
  EditPen,
  InfoFilled,
  Lock,
  MoreFilled,
  Plus,
  Refresh,
  User,
  WarningFilled,
} from '@element-plus/icons-vue';
import CubeTableSearch from '@newlifex/cube-vue/core/components/CubeTable/CubeTableSearch.vue';
import type { CubeEngineContext } from '@newlifex/cube-vue/core/engine/types';
import { useRoleWorkspace } from '../useRoleWorkspace';
import { installRoleMessages } from '../role.messages';
import { isGrantKindDisabled, roleIdOf, toRoleSummary, type RolePermissionColumn, type RolePermissionRow } from '../role.logic';

defineOptions({ name: 'RoleWorkspace' });

installRoleMessages();

const props = defineProps<{ ctx: CubeEngineContext }>();
const { t } = useI18n();

const {
  rows,
  selectedId,
  selectedRow,
  summary,
  matrix,
  visibleRows,
  collapsedIds,
  restricted,
  loadingTree,
  loadError,
  saving,
  dirty,
  grantedCount,
  dataScopeOptions,
  dataScopeValue,
  canAdd,
  canEdit,
  canDelete,
  selectRole,
  toggleFlag,
  grantAll,
  grantBranch,
  restoreDraft,
  toggleCollapse,
  expandAll,
  collapseAll,
  retryTree,
  isFlagDisabled,
  isChecked,
  save,
  createRole,
  editSelected,
  deleteSelected,
} = useRoleWorkspace(props.ctx);

const roleItems = computed(() =>
  rows.value.map((row) => ({ id: roleIdOf(row), summary: toRoleSummary(row) })),
);
const hasBranches = computed(() => matrix.value.rows.some((row) => row.isBranch));

/** 当前角色标题旁的标签：系统角色优先；停用只在非系统角色上单独提示 */
const roleTag = computed(() => {
  if (!selectedRow.value) return '';
  if (summary.value.isSystem) return t('role.system');
  if (summary.value.type === 3) return t('rolePage.type.tenant');
  if (summary.value.type === 2) return t('rolePage.type.ordinary');
  return '';
});
const showDisabledTag = computed(() => !!selectedRow.value && !summary.value.isSystem && !summary.value.enabled);

function flagAria(row: RolePermissionRow, column: RolePermissionColumn): string {
  return `${row.displayName} · ${row.flagNames[column.value] ?? column.name}`;
}

function onMoreCommand(command: string): void {
  if (command === 'delete') void deleteSelected();
}
</script>

<template>
  <div class="role-workspace">
    <aside class="role-list-card" :aria-label="t('rolePage.roleListLabel')">
      <header class="role-list-head">
        <strong>{{ t('user.role') }}</strong>
        <span v-if="rows.length">{{ t('rolePage.roleCount', { count: ctx.total.value }) }}</span>
      </header>

      <div class="role-search-wrap">
        <CubeTableSearch :ctx="ctx" :placeholder="t('rolePage.searchPlaceholder')" />
      </div>

      <div v-if="ctx.loading.value && !rows.length" class="role-list-loading">
        <el-skeleton :rows="4" animated />
      </div>
      <div v-else-if="!rows.length" class="role-list-empty">
        <el-empty :image-size="48" :description="t('rolePage.empty')" />
      </div>
      <div v-else class="role-items" role="listbox" :aria-label="t('rolePage.roleListLabel')">
        <button
          v-for="item in roleItems"
          :key="item.id"
          type="button"
          class="role-item"
          :class="{ 'is-active': item.id === selectedId }"
          role="option"
          :aria-selected="item.id === selectedId"
          @click="selectRole(item.id)"
        >
          <span class="role-mark" aria-hidden="true">
            <el-icon><Lock v-if="item.summary.isSystem" /><User v-else /></el-icon>
          </span>
          <span class="role-main">
            <span class="role-name">
              <strong>{{ item.summary.name }}</strong>
              <small v-if="item.summary.isSystem">{{ t('role.system') }}</small>
              <small v-else-if="!item.summary.enabled">{{ t('rolePage.disabled') }}</small>
            </span>
            <small class="role-desc">{{ item.summary.remark || t('rolePage.noRemark') }}</small>
          </span>
          <span
            v-if="item.summary.permissionCount !== null"
            class="role-count"
            :title="t('rolePage.permissionSummary', { granted: item.summary.permissionCount, total: '…' })"
          >
            {{ item.summary.permissionCount }}
          </span>
        </button>
      </div>

      <footer class="role-list-foot">
        <button v-if="canAdd" type="button" class="role-link" data-testid="role-add" @click="createRole">
          <el-icon><Plus /></el-icon>{{ t('role.add') }}
        </button>
        <span>{{ t('rolePage.saveHint') }}</span>
      </footer>
    </aside>

    <section v-if="selectedRow" class="role-panel-card">
      <header class="perm-head">
        <div class="perm-title">
          <span class="perm-mark" aria-hidden="true">
            <el-icon><Lock v-if="summary.isSystem" /><User v-else /></el-icon>
          </span>
          <div class="perm-title-copy">
            <h2>
              {{ summary.name }}
              <span v-if="roleTag" class="role-tag">{{ roleTag }}</span>
              <span v-if="showDisabledTag" class="role-tag is-off">{{ t('rolePage.disabled') }}</span>
            </h2>
            <p>{{ summary.remark || t('rolePage.noRemark') }}</p>
          </div>
        </div>
        <div class="perm-head-actions">
          <el-button size="small" :icon="EditPen" data-testid="role-edit" @click="editSelected">
            {{ canEdit ? t('role.edit') : t('perm.detail') }}
          </el-button>
          <el-dropdown v-if="canDelete" trigger="click" @command="onMoreCommand">
            <el-button
              size="small"
              :icon="MoreFilled"
              :aria-label="t('rolePage.more')"
              data-testid="role-more"
            />
            <template #dropdown>
              <el-dropdown-menu>
                <el-dropdown-item command="delete" :icon="Delete">
                  {{ t('rolePage.deleteRole') }}
                </el-dropdown-item>
              </el-dropdown-menu>
            </template>
          </el-dropdown>
        </div>
      </header>

      <div class="perm-summary">
        <span>{{ t('rolePage.permissionSummary', { granted: grantedCount, total: matrix.totalFlags }) }}</span>
        <span class="perm-hint">
          <el-icon><InfoFilled /></el-icon>{{ t('rolePage.permissionHint') }}
        </span>
      </div>

      <div class="perm-toolbar">
        <span class="perm-toolbar-label">{{ t('role.batchAllMenus') }}</span>
        <div class="perm-toolbar-buttons">
          <el-button size="small" :disabled="isGrantKindDisabled(restricted, 'all')" @click="grantAll('all')">
            {{ t('role.grantAll') }}
          </el-button>
          <el-button size="small" @click="grantAll('read')">{{ t('role.grantReadOnly') }}</el-button>
          <el-button size="small" @click="grantAll('none')">{{ t('role.revokeAll') }}</el-button>
        </div>
        <div class="perm-toolbar-tail">
          <el-button link size="small" @click="expandAll">{{ t('role.expandAll') }}</el-button>
          <el-button link size="small" @click="collapseAll">{{ t('role.collapseAll') }}</el-button>
        </div>
      </div>
      <p v-if="restricted" class="perm-restricted">
        <el-icon><WarningFilled /></el-icon>{{ t('role.restrictedHint') }}
      </p>

      <div v-if="loadError" class="perm-state" role="alert">
        <span>{{ t('common.loadFailed') }}</span>
        <el-button link type="primary" :icon="Refresh" @click="retryTree">{{ t('home.retry') }}</el-button>
      </div>
      <div v-else-if="!matrix.rows.length && !loadingTree" class="perm-state">
        {{ t('rolePage.emptyMatrix') }}
      </div>
      <div v-else v-loading="loadingTree" class="perm-table-wrap" data-testid="role-permission-matrix">
        <table class="perm-table">
          <thead>
            <tr>
              <th class="perm-col-module">{{ t('rolePage.module') }}</th>
              <th v-for="column in matrix.columns" :key="column.value">{{ column.name }}</th>
              <th v-if="hasBranches" class="perm-col-branch">{{ t('rolePage.branchGrant') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="row in visibleRows" :key="row.id">
              <td>
                <div class="perm-module" :style="{ paddingInlineStart: `${row.depth * 16}px` }">
                  <button
                    v-if="row.isBranch"
                    type="button"
                    class="perm-toggle"
                    :aria-label="collapsedIds.has(row.id) ? t('rolePage.expand') : t('rolePage.collapse')"
                    :aria-expanded="!collapsedIds.has(row.id)"
                    @click="toggleCollapse(row.id)"
                  >
                    <el-icon>
                      <ArrowRight v-if="collapsedIds.has(row.id)" />
                      <ArrowDown v-else />
                    </el-icon>
                  </button>
                  <span v-else class="perm-toggle perm-toggle--leaf" aria-hidden="true" />
                  <span class="perm-module-copy">
                    <strong>{{ row.displayName }}</strong>
                    <small v-if="row.name !== row.displayName">{{ row.name }}</small>
                  </span>
                </div>
              </td>
              <td v-for="column in matrix.columns" :key="column.value" class="perm-cell">
                <el-checkbox
                  v-if="row.flagNames[column.value] !== undefined"
                  :model-value="isChecked(row.id, column.value)"
                  :disabled="isFlagDisabled(column.value)"
                  :aria-label="flagAria(row, column)"
                  @update:model-value="(value: boolean | string | number) => toggleFlag(row.id, column.value, value === true)"
                />
                <span v-else class="perm-blank" aria-hidden="true">–</span>
              </td>
              <td v-if="hasBranches" class="perm-branch">
                <template v-if="row.isBranch">
                  <el-button
                    link
                    type="primary"
                    size="small"
                    :disabled="isGrantKindDisabled(restricted, 'all')"
                    @click="grantBranch(row.id, 'all')"
                  >
                    {{ t('role.grantAll') }}
                  </el-button>
                  <el-button link type="primary" size="small" @click="grantBranch(row.id, 'read')">
                    {{ t('role.grantReadOnly') }}
                  </el-button>
                  <el-button
                    link
                    type="info"
                    size="small"
                    :disabled="isGrantKindDisabled(restricted, 'none')"
                    @click="grantBranch(row.id, 'none')"
                  >
                    {{ t('role.revokeAll') }}
                  </el-button>
                </template>
              </td>
            </tr>
          </tbody>
        </table>
      </div>

      <div class="data-scope">
        <div class="data-scope-head">
          <strong>{{ t('rolePage.dataScope') }}</strong>
          <span>{{ t('rolePage.dataScopeHint') }}</span>
        </div>
        <div class="scope-options" role="group" :aria-label="t('rolePage.dataScopeGroup')">
          <div
            v-for="option in dataScopeOptions"
            :key="option.value"
            class="scope-option"
            :class="{ 'is-active': option.value === dataScopeValue }"
            :aria-current="option.value === dataScopeValue ? 'true' : undefined"
          >
            <span class="scope-radio" aria-hidden="true"><i /></span>
            <span class="scope-option-copy"><strong>{{ option.label }}</strong></span>
          </div>
        </div>
        <p class="data-scope-note">
          {{ summary.isSystem ? t('role.systemTip') : t('rolePage.dataScopeReadonly') }}
        </p>
      </div>

      <footer class="perm-foot">
        <span class="perm-foot-note">
          <el-icon><Lock /></el-icon>{{ t('rolePage.footNote') }}
        </span>
        <div class="perm-foot-actions">
          <span class="perm-state" :class="{ 'is-dirty': dirty }" role="status" data-testid="role-permission-status">
            {{ dirty ? t('rolePage.dirty') : t('rolePage.saved') }}
          </span>
          <el-button link :disabled="!dirty || saving" @click="restoreDraft">
            {{ t('rolePage.restore') }}
          </el-button>
          <el-button
            type="primary"
            :loading="saving"
            :disabled="!dirty || loadingTree"
            data-testid="role-save-permission"
            @click="save"
          >
            {{ t('rolePage.savePermission') }}
          </el-button>
        </div>
      </footer>
    </section>

    <section v-else class="role-panel-card role-panel-empty">
      <el-skeleton v-if="ctx.loading.value" :rows="5" animated />
      <el-empty v-else :description="t('rolePage.selectHint')" />
    </section>
  </div>
</template>

<style lang="scss" scoped>
.role-workspace {
  height: 100%;
  box-sizing: border-box;
  display: grid;
  grid-template-columns: 260px minmax(0, 1fr);
  gap: 14px;
  align-items: start;
  overflow-y: auto;
  padding: 12px;
}

.role-list-card,
.role-panel-card {
  min-width: 0;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-shadow-card);
}

.role-list-card {
  position: sticky;
  top: 0;
  padding: 12px 10px 10px;
}

.role-list-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 0 6px 8px;
}

.role-list-head strong {
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
}

.role-list-head span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.role-search-wrap {
  margin-bottom: 8px;
}

/* 把 CubeTableSearch 的元数据搜索嵌进 260px 侧栏：默认单列，展开后纵向铺开筛选条件。
   收起态由共享搜索只保留关键字和主日期区间，不再额外隐藏条件项，否则日期区间也会被藏掉。 */
.role-search-wrap :deep(.cts-wrap) {
  overflow: visible;
  border-bottom: 0;
  background: transparent;
}

.role-search-wrap :deep(.cts-wrap .cts-grid) {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding: 0;
  background: transparent;
}

.role-search-wrap :deep(.cts-wrap .cts-cell--end) {
  width: 100%;
}

.role-search-wrap :deep(.cts-wrap .cts-actions) {
  flex-wrap: wrap;
  justify-content: flex-start;
  gap: 6px;
}

.role-search-wrap :deep(.cts-wrap .cts-keyword) {
  flex: 1 1 100%;
  width: 100%;
  min-width: 0;
}

/* 日期区间在 260px 侧栏内必须吃满可用宽度；Element Plus 的日期范围默认宽度会撑出侧栏 */
.role-search-wrap :deep(.cts-wrap .cts-date-range) {
  flex: 1 1 auto;
  width: 100%;
  min-width: 0;
  max-width: 100%;
  box-sizing: border-box;
}

.role-search-wrap :deep(.cts-wrap .cts-item-body) {
  width: 100%;
  min-width: 0;
}

.role-search-wrap :deep(.cts-wrap .cts-panel) {
  padding: 10px 0 0;
  border-top: 0;
  background: transparent;
}

.role-search-wrap :deep(.cts-wrap .cts-item) {
  flex-direction: column;
  align-items: stretch;
  gap: 4px;
}

.role-search-wrap :deep(.cts-wrap .cts-label) {
  min-width: 0;
  font-size: 12px;
}

.role-list-loading,
.role-list-empty {
  padding: 8px 4px;
}

.role-list-empty :deep(.el-empty) {
  padding: 20px 0;
}

.role-items {
  display: flex;
  flex-direction: column;
  gap: 2px;
}

.role-item {
  display: flex;
  align-items: center;
  gap: 8px;
  width: 100%;
  padding: 8px;
  border: 1px solid transparent;
  border-radius: 10px;
  background: transparent;
  color: var(--el-text-color-regular);
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.role-item:hover {
  background: var(--el-fill-color-light);
}

.role-item:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: -2px;
}

.role-item.is-active {
  border-color: color-mix(in srgb, var(--el-color-primary) 32%, transparent);
  background: var(--el-color-primary-light-9);
  box-shadow: 0 0 0 2px var(--wb-focus-ring);
}

.role-mark {
  display: grid;
  place-items: center;
  width: 29px;
  height: 29px;
  flex: none;
  border-radius: 9px;
  background: var(--el-fill-color);
  color: var(--el-text-color-secondary);
  font-size: 15px;
}

.role-item.is-active .role-mark {
  background: var(--el-bg-color-overlay);
  color: var(--el-color-primary);
}

.role-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
}

.role-name {
  display: flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
}

.role-name strong {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.role-name small {
  flex: none;
  padding: 1px 5px;
  border-radius: 4px;
  background: var(--el-fill-color-dark);
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  font-weight: 500;
}

.role-desc {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.role-count {
  flex: none;
  padding-right: 2px;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.role-item.is-active .role-count {
  color: var(--el-color-primary);
}

.role-list-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-top: 8px;
  padding: 9px 6px 0;
  border-top: 1px solid var(--el-border-color-lighter);
}

.role-list-foot > span {
  color: var(--el-text-color-placeholder);
  font-size: 11px;
}

.role-link {
  display: inline-flex;
  align-items: center;
  gap: 3px;
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--el-color-primary);
  font: inherit;
  font-size: 12px;
  font-weight: 550;
  cursor: pointer;
}

.role-link:hover {
  text-decoration: underline;
}

.role-panel-card {
  padding: 16px 18px 0;
  overflow: hidden;
}

.perm-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 10px;
}

.perm-title {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.perm-mark {
  display: grid;
  place-items: center;
  width: 38px;
  height: 38px;
  flex: none;
  border-radius: 12px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 19px;
}

.perm-title-copy {
  min-width: 0;
}

.perm-title-copy h2 {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  margin: 0 0 3px;
  color: var(--el-text-color-primary);
  font-size: 16px;
  font-weight: 600;
  line-height: 1.4;
}

.perm-title-copy p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
}

.role-tag {
  display: inline-flex;
  align-items: center;
  height: 21px;
  padding: 0 7px;
  border: 1px solid transparent;
  border-radius: 6px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 500;
  white-space: nowrap;
}

.role-tag.is-off {
  background: var(--el-fill-color-dark);
  color: var(--el-text-color-secondary);
}

.perm-head-actions {
  display: flex;
  align-items: center;
  gap: 4px;
  flex: none;
}

.perm-summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  margin-bottom: 10px;
  padding: 8px 10px;
  border-radius: 8px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.perm-hint {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: var(--el-text-color-placeholder);
}

.perm-toolbar {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 10px;
}

.perm-toolbar-label {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.perm-toolbar-buttons {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
}

.perm-toolbar-buttons :deep(.el-button + .el-button) {
  margin-left: 0;
}

.perm-toolbar-tail {
  display: flex;
  align-items: center;
  gap: 2px;
  margin-left: auto;
}

.perm-restricted {
  display: flex;
  align-items: flex-start;
  gap: 5px;
  margin: 0 0 8px;
  color: var(--el-color-warning);
  font-size: 12px;
  line-height: 1.6;
}

.perm-state {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  padding: 24px 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
}

.perm-table-wrap {
  overflow-x: auto;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.perm-table {
  width: 100%;
  min-width: 680px;
  border-collapse: collapse;
  table-layout: auto;
}

.perm-table th {
  height: 34px;
  padding: 0 6px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 550;
  text-align: center;
  white-space: nowrap;
}

.perm-col-module {
  width: 38%;
  padding-left: 12px !important;
  text-align: left !important;
}

.perm-col-branch {
  width: 1%;
  padding: 0 10px !important;
}

.perm-table td {
  height: 46px;
  padding: 0 6px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  text-align: center;
}

.perm-table tbody tr:last-child td {
  border-bottom: 0;
}

.perm-table tbody tr:hover td {
  background: var(--wb-row-hover);
}

.perm-module {
  display: flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
  text-align: left;
}

.perm-toggle {
  display: grid;
  place-items: center;
  width: 22px;
  height: 22px;
  flex: none;
  padding: 0;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  cursor: pointer;
}

.perm-toggle:hover {
  background: var(--el-fill-color);
}

.perm-toggle--leaf {
  cursor: default;
}

.perm-module-copy {
  display: flex;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
}

.perm-module-copy strong {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 12.5px;
  font-weight: 600;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.perm-module-copy small {
  overflow: hidden;
  color: var(--el-text-color-placeholder);
  font-size: 11px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.perm-cell :deep(.el-checkbox) {
  height: auto;
  margin: 0;
}

.perm-blank {
  color: var(--el-text-color-placeholder);
}

.perm-branch {
  white-space: nowrap;
}

.perm-branch :deep(.el-button) {
  margin-left: 0;
  padding: 0 3px;
  height: auto;
  font-size: 12px;
}

.data-scope {
  margin-top: 14px;
  padding-top: 12px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.data-scope-head {
  display: flex;
  align-items: baseline;
  gap: 8px;
  margin-bottom: 8px;
}

.data-scope-head strong {
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
}

.data-scope-head span {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.scope-options {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.scope-option {
  display: flex;
  align-items: center;
  gap: 7px;
  min-width: 0;
  padding: 8px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-bg-color-overlay);
}

.scope-option.is-active {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.scope-radio {
  display: grid;
  place-items: center;
  width: 15px;
  height: 15px;
  flex: none;
  border: 1.5px solid var(--el-border-color-darker);
  border-radius: 50%;
}

.scope-radio i {
  width: 7px;
  height: 7px;
  border-radius: 50%;
  background: transparent;
}

.scope-option.is-active .scope-radio {
  border-color: var(--el-color-primary);
}

.scope-option.is-active .scope-radio i {
  background: var(--el-color-primary);
}

.scope-option-copy {
  min-width: 0;
}

.scope-option-copy strong {
  color: var(--el-text-color-primary);
  font-size: 12px;
  font-weight: 550;
}

.data-scope-note {
  margin: 8px 0 0;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  line-height: 1.5;
}

.perm-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 10px;
  min-height: 52px;
  margin: 14px -18px 0;
  padding: 8px 18px;
  border-top: 1px solid var(--el-border-color-lighter);
  background: var(--el-bg-color-overlay);
}

.perm-foot-note {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
}

.perm-foot-actions {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.perm-foot-actions .perm-state {
  padding: 0;
  color: var(--el-color-success);
  font-size: 12px;
}

.perm-foot-actions .perm-state.is-dirty {
  color: var(--el-color-warning);
}

.role-panel-empty {
  display: grid;
  place-items: center;
  min-height: 300px;
  padding: 24px;
}

@media (max-width: 1100px) {
  .role-workspace {
    grid-template-columns: 236px minmax(0, 1fr);
  }
}

@media (max-width: 900px) {
  .role-workspace {
    grid-template-columns: minmax(0, 1fr);
    height: auto;
    overflow: visible;
  }

  .role-list-card {
    position: static;
  }
}

@media (max-width: 760px) {
  .scope-options {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .perm-title {
    align-items: flex-start;
  }
}
</style>
