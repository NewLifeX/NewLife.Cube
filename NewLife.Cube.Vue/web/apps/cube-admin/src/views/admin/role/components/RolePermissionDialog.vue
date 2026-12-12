<script setup lang="ts">
/**
 * 角色菜单权限弹窗（M2 自定义区块）。
 *
 * 数据来自后端 `/Admin/Role/PermissionTree`：菜单树 + 每菜单可用权限位 + 当前角色已授权位；
 * 保存走 `/Admin/Role/SavePermission`，权限串格式 `资源ID#权限位`，逗号分隔（与 MVC SetPermission 一致）。
 *
 * 批量授权按 ACE 的做法放到每个「父级菜单」上：父级节点右侧提供「全部 / 只读 / 清空」，
 * 一次授完该节点及其所有子菜单，不必再一层层点。工具栏的全局按钮仍然保留，作为整棵树的快捷开关。
 */
import { ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import request from '@newlifex/cube-vue/core/utils/request';

interface PermissionFlag {
  value: number;
  name: string;
}

interface MenuNode {
  id: number;
  name: string;
  displayName?: string;
  flags: PermissionFlag[];
  granted: number;
  children?: MenuNode[];
}

/** 只读位：只看 Detail，其余位一律清掉 */
const READ_FLAGS = [0x01];

type GrantKind = 'all' | 'read' | 'none';

const props = defineProps<{ modelValue: boolean; roleId: number; roleName: string }>();
const emit = defineEmits<{ 'update:modelValue': [value: boolean]; saved: [] }>();

const { t } = useI18n();

const visible = ref(props.modelValue);
const loading = ref(false);
const saving = ref(false);
const tree = ref<MenuNode[]>([]);
/** { 菜单ID: { 权限位: 是否勾选 } } */
const checked = ref<Record<number, Record<number, boolean>>>({});
/** 当前展开的节点 */
const expanded = ref<number[]>([]);
/** 受限模式（租户管理员）下只允许授予自己拥有的权限位 */
const restricted = ref(false);

watch(
  () => props.modelValue,
  (value) => {
    visible.value = value;
    if (value) void load();
  },
);
watch(visible, (value) => emit('update:modelValue', value));

function flatten(nodes: MenuNode[], output: MenuNode[] = []): MenuNode[] {
  for (const node of nodes) {
    output.push(node);
    if (node.children?.length) flatten(node.children, output);
  }
  return output;
}

/** 父级节点：有子菜单的节点才提供「全部/只读/清空」 */
function isBranch(node: MenuNode): boolean {
  return (node.children?.length ?? 0) > 0;
}

async function load() {
  loading.value = true;
  try {
    const res: any = await request({ url: '/api/Admin/Role/PermissionTree', method: 'get', params: { roleId: props.roleId } });
    const data = res?.data ?? res;
    tree.value = Array.isArray(data?.tree) ? data.tree : [];
    restricted.value = data?.restricted === true;

    const state: Record<number, Record<number, boolean>> = {};
    for (const node of flatten(tree.value)) {
      state[node.id] = {};
      for (const flag of node.flags ?? []) state[node.id][flag.value] = (node.granted & flag.value) !== 0;
    }
    checked.value = state;
    // 默认展开全部，与旧交互一致
    expanded.value = flatten(tree.value).filter(isBranch).map((node) => node.id);
  } catch {
    ElMessage.error(t('common.loadFailed'));
    tree.value = [];
  } finally {
    loading.value = false;
  }
}

/** 单个节点的勾选状态（键可能尚未初始化，按未勾选处理） */
function isChecked(nodeId: number, flag: number): boolean {
  return checked.value[nodeId]?.[flag] === true;
}

function setChecked(nodeId: number, flag: number, value: boolean): void {
  const flags = (checked.value[nodeId] ??= {});
  flags[flag] = value;
}

/**
 * 把某个节点的授权状态套到该节点及其全部子孙节点。
 * 受限模式（租户管理员）只改自己拥有的位，其它位保持原状。
 */
function applyToSubtree(node: MenuNode, kind: GrantKind): void {
  for (const current of [node, ...flatten(node.children ?? [])]) {
    for (const flag of current.flags ?? []) {
      const readonly = READ_FLAGS.includes(flag.value);
      if (restricted.value && !readonly) continue;
      setChecked(current.id, flag.value, kind === 'all' ? true : kind === 'read' ? readonly : false);
    }
  }
}

/** 工具栏：整棵树批量授权 */
function applyAll(kind: GrantKind) {
  for (const node of tree.value) applyToSubtree(node, kind);
}

/** 父级节点：只对本节点及其子菜单批量授权 */
function applyBranch(node: MenuNode, kind: GrantKind) {
  applyToSubtree(node, kind);
}

/** 父级批量按钮的禁用：受限模式下只能「只读」，其它两种需要全部权限位 */
function branchDisabled(kind: GrantKind): boolean {
  return restricted.value && kind !== 'read';
}

/** 子树上所有可授予的位总数，用于父级摘要「已授/总数」 */
function subtreeTotals(node: MenuNode): { granted: number; total: number } {
  let granted = 0;
  let total = 0;
  for (const current of [node, ...flatten(node.children ?? [])]) {
    for (const flag of current.flags ?? []) {
      total++;
      if (isChecked(current.id, flag.value)) granted++;
    }
  }
  return { granted, total };
}

async function save() {
  saving.value = true;
  try {
    const parts: string[] = [];
    for (const [menuId, flags] of Object.entries(checked.value)) {
      const value = Object.entries(flags)
        .filter(([, on]) => on)
        .reduce((sum, [flag]) => sum + Number(flag), 0);
      if (value > 0) parts.push(`${menuId}#${value}`);
    }

    await request({ url: '/api/Admin/Role/SavePermission', method: 'post', data: { roleId: props.roleId, permission: parts.join(',') } });
    ElMessage.success(t('common.saveSuccess'));
    emit('saved');
    visible.value = false;
  } catch {
    /* 错误已由 request 拦截器提示 */
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <el-dialog v-model="visible" :title="`${t('role.menuPermission')} - ${props.roleName}`" width="860px">
    <div class="permission-toolbar">
      <span class="permission-toolbar__label">{{ t('role.batchAllMenus') }}</span>
      <el-button size="small" :disabled="restricted" @click="applyAll('all')">{{ t('role.grantAll') }}</el-button>
      <el-button size="small" @click="applyAll('read')">{{ t('role.grantReadOnly') }}</el-button>
      <el-button size="small" @click="applyAll('none')">{{ t('role.revokeAll') }}</el-button>
      <span v-if="restricted" class="permission-hint">{{ t('role.restrictedHint') }}</span>
      <span class="permission-hint permission-hint--tip">{{ t('role.branchTip') }}</span>
    </div>

    <div v-loading="loading" class="permission-tree">
      <el-tree
        :data="tree"
        node-key="id"
        :default-expanded-keys="expanded"
        :expand-on-click-node="false"
        @node-expand="(node: MenuNode) => expanded.includes(node.id) || expanded.push(node.id)"
        @node-collapse="(node: MenuNode) => (expanded = expanded.filter((id) => id !== node.id))"
      >
        <template #default="{ data }">
          <span class="permission-node">
            <span class="permission-name" :title="data.name">{{ data.displayName || data.name }}</span>

            <!-- 父级菜单：对本节点及其子菜单批量授权（ACE 的「全部 / 只读」口径） -->
            <span v-if="isBranch(data)" class="permission-branch">
              <span class="permission-branch__summary">
                {{ subtreeTotals(data).granted }}/{{ subtreeTotals(data).total }}
              </span>
              <el-button
                link
                type="primary"
                size="small"
                :disabled="branchDisabled('all')"
                @click.stop="applyBranch(data, 'all')"
              >
                {{ t('role.grantAll') }}
              </el-button>
              <el-button link type="primary" size="small" @click.stop="applyBranch(data, 'read')">
                {{ t('role.grantReadOnly') }}
              </el-button>
              <el-button link type="info" size="small" @click.stop="applyBranch(data, 'none')">
                {{ t('role.revokeAll') }}
              </el-button>
            </span>

            <!-- 叶子菜单：逐个权限位勾选 -->
            <template v-else>
              <el-checkbox
                v-for="flag in data.flags"
                :key="flag.value"
                :model-value="isChecked(data.id, flag.value)"
                class="permission-flag"
                :disabled="restricted && !READ_FLAGS.includes(flag.value)"
                @update:model-value="(value: boolean | string | number) => setChecked(data.id, flag.value, value === true)"
              >
                {{ flag.name }}
              </el-checkbox>
            </template>

            <!-- 父级自身的权限位也用 checkbox 呈现，便于细调 -->
            <template v-if="isBranch(data) && (data.flags?.length ?? 0) > 0">
              <el-checkbox
                v-for="flag in data.flags"
                :key="`self-${flag.value}`"
                :model-value="isChecked(data.id, flag.value)"
                class="permission-flag permission-flag--self"
                :disabled="restricted && !READ_FLAGS.includes(flag.value)"
                @update:model-value="(value: boolean | string | number) => setChecked(data.id, flag.value, value === true)"
              >
                {{ flag.name }}
              </el-checkbox>
            </template>
          </span>
        </template>
      </el-tree>
    </div>

    <template #footer>
      <el-button @click="visible = false">{{ t('button.cancel') }}</el-button>
      <el-button type="primary" :loading="saving" @click="save">{{ t('button.save') }}</el-button>
    </template>
  </el-dialog>
</template>

<style lang="scss" scoped>
.permission-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-bottom: 12px;
}

.permission-toolbar__label {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.permission-hint {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.permission-hint--tip {
  margin-left: auto;
}

.permission-tree {
  max-height: 62vh;
  overflow-y: auto;
}

.permission-node {
  display: flex;
  align-items: center;
  gap: 10px;
  flex-wrap: wrap;
  width: 100%;
  min-width: 0;
  padding-right: 8px;
}

.permission-name {
  min-width: 140px;
  color: var(--el-text-color-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.permission-branch {
  display: inline-flex;
  align-items: center;
  gap: 2px;
  margin-left: auto;
  padding-left: 8px;
  border-left: 1px solid var(--el-border-color-lighter);
}

.permission-branch__summary {
  min-width: 44px;
  margin-right: 4px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  font-variant-numeric: tabular-nums;
  text-align: right;
}

.permission-flag {
  margin-right: 4px;
}

.permission-flag--self {
  opacity: 0.85;
}
</style>
