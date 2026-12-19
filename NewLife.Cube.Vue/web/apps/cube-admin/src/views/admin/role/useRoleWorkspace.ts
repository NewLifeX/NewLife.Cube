/**
 * 角色权限工作区的状态与副作用：当前角色、权限树加载、草稿勾选、保存、数据范围展示。
 *
 * 列表仍由 CubeTable 引擎驱动（`ctx.list` / 搜索 / 分页 / 增删改弹窗），
 * 这里只补充「当前角色」选择与 `/Admin/Role/PermissionTree`、`/Admin/Role/SavePermission` 两个既有接口。
 */
import { computed, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
import request from '@newlifex/cube-vue/core/utils/request';
import { getValueByKey } from '@newlifex/cube-vue/core/utils/url';
import { usePagePermissions } from '@newlifex/cube-vue/core/composables/usePagePermissions';
import { useCubeTableActions } from '@newlifex/cube-vue/core/components/CubeTable/useCubeTableActions';
import type { CubeEngineContext } from '@newlifex/cube-vue/core/engine/types';
import {
  applyGrantToAll,
  applyGrantToBranch,
  buildInitialChecked,
  buildPermissionMatrix,
  buildPermissionPayload,
  branchRowIds,
  clonePermissionChecked,
  countGrantedFlags,
  extractDataScopeOptions,
  isPermissionCheckedDirty,
  resolveDataScopeValue,
  roleIdOf,
  setPermissionFlag,
  toRoleSummary,
  visiblePermissionRows,
  type RoleGrantKind,
  type RolePermissionChecked,
  type RolePermissionNode,
} from './role.logic';

export function useRoleWorkspace(ctx: CubeEngineContext) {
  const { t } = useI18n();
  const permissions = usePagePermissions(ctx);
  const tableActions = useCubeTableActions(ctx);

  const rows = computed(() => ctx.list.value);
  const selectedId = ref<number | null>(null);
  const selectedRow = computed(() => rows.value.find((row) => roleIdOf(row) === selectedId.value) ?? null);
  const summary = computed(() => toRoleSummary(selectedRow.value));

  const tree = ref<RolePermissionNode[]>([]);
  const matrix = computed(() => buildPermissionMatrix(tree.value));
  const restricted = ref(false);
  const checked = ref<RolePermissionChecked>({});
  const initialChecked = ref<RolePermissionChecked>({});
  const collapsedIds = ref<Set<number>>(new Set());
  const loadingTree = ref(false);
  const loadError = ref(false);
  const saving = ref(false);
  let loadVersion = 0;

  const dirty = computed(() => isPermissionCheckedDirty(checked.value, initialChecked.value));
  const grantedCount = computed(() => countGrantedFlags(checked.value));
  const visibleRows = computed(() => visiblePermissionRows(matrix.value.rows, collapsedIds.value));

  const readOnly = computed(
    () => ctx.sharing.value || ctx.pageSetting.value?.isReadOnly === true,
  );
  const canAdd = computed(
    () => !readOnly.value && ctx.pageSetting.value?.enableAdd !== false && permissions.canAdd.value,
  );
  const canEdit = computed(() => !readOnly.value && permissions.canUpdate.value);
  const canDelete = computed(() => !readOnly.value && permissions.canDelete.value);

  // 数据范围：优先用后端 /meta 下发的 DataScope 选项标签，缺省再退回本页词条
  const dataScopeOptions = computed(() => {
    const remote = extractDataScopeOptions(ctx.searchFields.value);
    const byValue = new Map(remote.map((item) => [item.value, item.label]));
    return [0, 1, 2, 3, 4].map((value) => ({
      value,
      label: byValue.get(value) ?? t(`rolePage.scope.${value}`),
    }));
  });
  const dataScopeValue = computed(() =>
    resolveDataScopeValue(
      selectedRow.value ? getValueByKey(selectedRow.value, 'DataScope') : undefined,
      dataScopeOptions.value,
    ),
  );

  function resetTree(): void {
    loadVersion += 1;
    tree.value = [];
    restricted.value = false;
    checked.value = {};
    initialChecked.value = {};
    collapsedIds.value = new Set();
    loadError.value = false;
    loadingTree.value = false;
  }

  async function loadTree(id: number): Promise<void> {
    const version = ++loadVersion;
    loadingTree.value = true;
    loadError.value = false;
    // 切换角色时先清空上一个角色的矩阵，避免加载期间把旧权限误显示成新角色的
    tree.value = [];
    checked.value = {};
    initialChecked.value = {};
    collapsedIds.value = new Set();
    try {
      const res: any = await request({
        url: '/api/Admin/Role/PermissionTree',
        method: 'get',
        params: { roleId: id },
      });
      if (version !== loadVersion) return;
      const data = res?.data ?? res ?? {};
      const nextTree: RolePermissionNode[] = Array.isArray(data?.tree) ? data.tree : [];
      tree.value = nextTree;
      restricted.value = data?.restricted === true;
      const initial = buildInitialChecked(nextTree);
      initialChecked.value = initial;
      checked.value = clonePermissionChecked(initial);
      collapsedIds.value = new Set();
    } catch {
      if (version !== loadVersion) return;
      tree.value = [];
      checked.value = {};
      initialChecked.value = {};
      loadError.value = true;
      ElMessage.error(t('common.loadFailed'));
    } finally {
      if (version === loadVersion) loadingTree.value = false;
    }
  }

  function retryTree(): void {
    if (selectedId.value !== null) void loadTree(selectedId.value);
  }

  // 列表刷新后保持当前角色；角色被删除或换页时回退到本页第一个角色
  watch(
    () => rows.value.map((row) => roleIdOf(row)).join(','),
    () => {
      const ids = rows.value.map((row) => roleIdOf(row)).filter((id) => id > 0);
      if (selectedId.value !== null && ids.includes(selectedId.value)) return;
      selectedId.value = ids[0] ?? null;
    },
    { immediate: true },
  );

  watch(selectedId, (id) => {
    if (id === null) resetTree();
    else void loadTree(id);
  });

  // selectedId 可能在 watch 注册前就被 immediate 监听赋值（列表已有缓存行），补一次首次加载
  if (selectedId.value !== null) void loadTree(selectedId.value);

  /** 选择角色；有未保存权限修改时先确认是否放弃 */
  async function selectRole(id: number): Promise<void> {
    if (id === selectedId.value) return;
    if (dirty.value) {
      try {
        await ElMessageBox.confirm(t('form.unsavedConfirm'), t('form.unsavedTitle'), {
          type: 'warning',
        });
      } catch {
        return;
      }
    }
    selectedId.value = id;
  }

  function toggleFlag(rowId: number, flagValue: number, on: boolean): void {
    checked.value = setPermissionFlag(checked.value, rowId, flagValue, on);
  }

  function grantAll(kind: RoleGrantKind): void {
    checked.value = applyGrantToAll(checked.value, matrix.value.rows, kind, restricted.value);
  }

  function grantBranch(rowId: number, kind: RoleGrantKind): void {
    checked.value = applyGrantToBranch(checked.value, matrix.value.rows, rowId, kind, restricted.value);
  }

  function restoreDraft(): void {
    checked.value = clonePermissionChecked(initialChecked.value);
  }

  function toggleCollapse(rowId: number): void {
    const next = new Set(collapsedIds.value);
    if (next.has(rowId)) next.delete(rowId);
    else next.add(rowId);
    collapsedIds.value = next;
  }

  function expandAll(): void {
    collapsedIds.value = new Set();
  }

  function collapseAll(): void {
    collapsedIds.value = new Set(branchRowIds(matrix.value.rows));
  }

  function isFlagDisabled(flagValue: number): boolean {
    return restricted.value && flagValue !== 1;
  }

  function isChecked(rowId: number, flagValue: number): boolean {
    return checked.value[rowId]?.[flagValue] === true;
  }

  /** 保存权限：沿用既有 SavePermission 权限串格式；失败时保留草稿 */
  async function save(): Promise<boolean> {
    if (saving.value || selectedId.value === null || !dirty.value) return false;
    saving.value = true;
    try {
      await request({
        url: '/api/Admin/Role/SavePermission',
        method: 'post',
        data: {
          roleId: selectedId.value,
          permission: buildPermissionPayload(checked.value),
        },
      });
      initialChecked.value = clonePermissionChecked(checked.value);
      ElMessage.success(t('common.saveSuccess'));
      void ctx.refresh();
      return true;
    } catch {
      return false;
    } finally {
      saving.value = false;
    }
  }

  function createRole(): void {
    if (canAdd.value) ctx.openCreate();
  }

  function editSelected(): void {
    const row = selectedRow.value;
    if (!row) return;
    if (canEdit.value) void ctx.openEdit(row);
    else void ctx.openView(row);
  }

  async function deleteSelected(): Promise<void> {
    const row = selectedRow.value;
    if (!row || !canDelete.value) return;
    await tableActions.removeRow(row);
  }

  return {
    rows,
    selectedId,
    selectedRow,
    summary,
    matrix,
    visibleRows,
    collapsedIds,
    restricted,
    checked,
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
  };
}
