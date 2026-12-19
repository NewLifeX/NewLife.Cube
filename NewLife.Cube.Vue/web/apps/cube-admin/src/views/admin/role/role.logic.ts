/**
 * 角色权限页的纯逻辑：权限树 → 矩阵、勾选态 → 保存串、角色行摘要、数据范围选项。
 *
 * 不依赖 Vue / DOM，也不发请求；接口调用与状态编排在 useRoleWorkspace.ts。
 * 权限位、菜单名称都来自后端 `/Admin/Role/PermissionTree`，这里不伪造权限数据。
 */
import { getValueByKey } from '@newlifex/cube-vue/core/utils/url';
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';

/** 只读权限位（查看）的数值，与后端 PermissionFlags.Detail 一致 */
export const READONLY_FLAG = 0x01;

/** 批量授权方式：全部权限 / 只读权限 / 清空权限 */
export type RoleGrantKind = 'all' | 'read' | 'none';

/** 后端返回的权限位 */
export interface RolePermissionFlag {
  value: number;
  name: string;
}

/** 后端返回的权限树节点 */
export interface RolePermissionNode {
  id: number;
  name?: string;
  displayName?: string;
  flags?: RolePermissionFlag[];
  granted?: number;
  children?: RolePermissionNode[];
}

/** 矩阵列：所有菜单权限位的并集，按数值升序 */
export interface RolePermissionColumn {
  value: number;
  name: string;
}

/** 矩阵行：把树按先序铺平，保留层级深度与所在分支 */
export interface RolePermissionRow {
  id: number;
  name: string;
  displayName: string;
  depth: number;
  parentId: number | null;
  isBranch: boolean;
  /** 当前菜单实际拥有的权限位：数值 → 后端本地化名称 */
  flagNames: Record<number, string>;
  /** 本节点及其全部后代菜单 ID（用于父级批量授权） */
  subtreeIds: number[];
}

export interface RolePermissionMatrix {
  columns: RolePermissionColumn[];
  rows: RolePermissionRow[];
  /** 矩阵中可勾选单元格总数 */
  totalFlags: number;
}

/** 勾选态：菜单 ID → 权限位数值 → 是否勾选 */
export type RolePermissionChecked = Record<number, Record<number, boolean>>;

/**
 * 权限树 → 权限矩阵。
 * @param tree 后端 PermissionTree 返回的树
 */
export function buildPermissionMatrix(tree: RolePermissionNode[]): RolePermissionMatrix {
  const columns = new Map<number, RolePermissionColumn>();
  const rows: RolePermissionRow[] = [];

  function visit(nodes: RolePermissionNode[] | undefined, depth: number, parentId: number | null): void {
    if (!Array.isArray(nodes)) return;
    for (const node of nodes) {
      const id = Number(node.id);
      const flags = Array.isArray(node.flags) ? node.flags : [];
      const flagNames: Record<number, string> = {};
      for (const flag of flags) {
        const value = Number(flag.value);
        if (!Number.isFinite(value)) continue;
        const name = flag.name || String(value);
        flagNames[value] = name;
        if (!columns.has(value)) columns.set(value, { value, name });
      }
      const children = Array.isArray(node.children) ? node.children : [];
      rows.push({
        id,
        name: String(node.name ?? node.displayName ?? id),
        displayName: String(node.displayName || node.name || id),
        depth,
        parentId,
        isBranch: children.length > 0,
        flagNames,
        subtreeIds: [],
      });
      visit(children, depth + 1, id);
    }
  }

  visit(tree, 0, null);

  // 用先序结果构造父子索引，再自底向上求每个节点的后代集合，供父级批量授权使用
  const childrenById = new Map<number, number[]>();
  for (const row of rows) {
    if (row.parentId === null) continue;
    const list = childrenById.get(row.parentId) ?? [];
    list.push(row.id);
    childrenById.set(row.parentId, list);
  }
  const collect = (id: number, seen: Set<number>): number[] => {
    if (seen.has(id)) return [];
    seen.add(id);
    const out = [id];
    for (const child of childrenById.get(id) ?? []) out.push(...collect(child, seen));
    return out;
  };
  for (const row of rows) row.subtreeIds = collect(row.id, new Set<number>());

  return {
    columns: [...columns.values()].sort((a, b) => a.value - b.value),
    rows,
    totalFlags: rows.reduce((sum, row) => sum + Object.keys(row.flagNames).length, 0),
  };
}

/** 从权限树初始化勾选态（granted 位与权限位按位与） */
export function buildInitialChecked(tree: RolePermissionNode[]): RolePermissionChecked {
  const checked: RolePermissionChecked = {};
  function visit(nodes: RolePermissionNode[] | undefined): void {
    if (!Array.isArray(nodes)) return;
    for (const node of nodes) {
      const id = Number(node.id);
      const granted = Number(node.granted) || 0;
      const row: Record<number, boolean> = {};
      for (const flag of node.flags ?? []) {
        const value = Number(flag.value);
        if (!Number.isFinite(value)) continue;
        row[value] = (granted & value) !== 0;
      }
      checked[id] = row;
      visit(node.children);
    }
  }
  visit(tree);
  return checked;
}

/** 深拷贝勾选态，避免初始快照被后续修改污染 */
export function clonePermissionChecked(checked: RolePermissionChecked): RolePermissionChecked {
  const copy: RolePermissionChecked = {};
  for (const [id, flags] of Object.entries(checked)) copy[Number(id)] = { ...flags };
  return copy;
}

/** 已勾选的权限位数量（界面「已选功能权限 X / Y」的 X） */
export function countGrantedFlags(checked: RolePermissionChecked): number {
  let count = 0;
  for (const flags of Object.values(checked)) {
    for (const on of Object.values(flags)) if (on) count++;
  }
  return count;
}

/**
 * 勾选态 → 后端 SavePermission 的权限串：`资源ID#权限位,资源ID#权限位`。
 * 只输出权限位之和大于 0 的菜单，按菜单 ID 升序保证稳定可比。
 */
export function buildPermissionPayload(checked: RolePermissionChecked): string {
  const parts: string[] = [];
  const ids = Object.keys(checked)
    .map(Number)
    .filter((id) => Number.isFinite(id))
    .sort((a, b) => a - b);
  for (const id of ids) {
    const flags = checked[id] ?? {};
    let value = 0;
    for (const [flag, on] of Object.entries(flags)) {
      const bit = Number(flag);
      if (on && Number.isFinite(bit)) value += bit;
    }
    if (value > 0) parts.push(`${id}#${value}`);
  }
  return parts.join(',');
}

/** 当前勾选是否与上次加载 / 保存的状态不同 */
export function isPermissionCheckedDirty(
  checked: RolePermissionChecked,
  initial: RolePermissionChecked,
): boolean {
  return buildPermissionPayload(checked) !== buildPermissionPayload(initial);
}

/** 切换单个权限位，返回新的勾选态（不修改入参） */
export function setPermissionFlag(
  checked: RolePermissionChecked,
  rowId: number,
  flagValue: number,
  on: boolean,
): RolePermissionChecked {
  return {
    ...checked,
    [rowId]: { ...(checked[rowId] ?? {}), [flagValue]: on },
  };
}

/**
 * 给一组菜单批量设置权限：全部 / 只读 / 清空。
 * 受限模式（租户管理员）只允许改动只读位，其余位保持原状。
 */
function applyGrantToRows(
  checked: RolePermissionChecked,
  rows: RolePermissionRow[],
  rowIds: Set<number>,
  kind: RoleGrantKind,
  restricted: boolean,
): RolePermissionChecked {
  const next: RolePermissionChecked = { ...checked };
  for (const row of rows) {
    if (!rowIds.has(row.id)) continue;
    const current = { ...(next[row.id] ?? {}) };
    for (const rawFlag of Object.keys(row.flagNames)) {
      const flag = Number(rawFlag);
      if (restricted && flag !== READONLY_FLAG) continue;
      current[flag] = kind === 'all' ? true : kind === 'read' ? flag === READONLY_FLAG : false;
    }
    next[row.id] = current;
  }
  return next;
}

/** 整棵树批量授权 */
export function applyGrantToAll(
  checked: RolePermissionChecked,
  rows: RolePermissionRow[],
  kind: RoleGrantKind,
  restricted: boolean,
): RolePermissionChecked {
  return applyGrantToRows(checked, rows, new Set(rows.map((row) => row.id)), kind, restricted);
}

/** 某个父级菜单（含本节点与全部子菜单）批量授权 */
export function applyGrantToBranch(
  checked: RolePermissionChecked,
  rows: RolePermissionRow[],
  rowId: number,
  kind: RoleGrantKind,
  restricted: boolean,
): RolePermissionChecked {
  const target = rows.find((row) => row.id === rowId);
  if (!target) return checked;
  return applyGrantToRows(checked, rows, new Set(target.subtreeIds), kind, restricted);
}

/** 受限模式下是否禁止该批量方式（只读始终允许） */
export function isGrantKindDisabled(restricted: boolean, kind: RoleGrantKind): boolean {
  return restricted && kind !== 'read';
}

/** 折叠后仍可见的矩阵行：父级被折叠时其所有后代都隐藏 */
export function visiblePermissionRows(
  rows: RolePermissionRow[],
  collapsedIds: ReadonlySet<number>,
): RolePermissionRow[] {
  const hidden = new Set<number>();
  const out: RolePermissionRow[] = [];
  for (const row of rows) {
    if (row.parentId !== null && (collapsedIds.has(row.parentId) || hidden.has(row.parentId))) {
      hidden.add(row.id);
      continue;
    }
    out.push(row);
  }
  return out;
}

/** 全部有子菜单的行 ID（用于「收起全部」） */
export function branchRowIds(rows: RolePermissionRow[]): number[] {
  return rows.filter((row) => row.isBranch).map((row) => row.id);
}

/** 角色列表行摘要：只取后端行里真实存在的字段 */
export interface RoleSummary {
  id: number;
  name: string;
  remark: string;
  isSystem: boolean;
  enabled: boolean;
  type: number | null;
  dataScope: number | null;
  permissionCount: number | null;
}

function toBoolean(value: unknown, fallback: boolean): boolean {
  if (value === undefined || value === null || value === '') return fallback;
  if (typeof value === 'string') return !['false', '0', 'no'].includes(value.trim().toLowerCase());
  return Boolean(value);
}

function toOptionalNumber(value: unknown): number | null {
  if (value === undefined || value === null || value === '') return null;
  const n = Number(value);
  return Number.isFinite(n) ? n : null;
}

/** 统计权限串 `1#3,2#8` 中所有置位的数量（数字的 2 进制 1 个数之和） */
export function countPermissionFlags(value: unknown): number | null {
  if (typeof value !== 'string') return null;
  let count = 0;
  for (const part of value.split(',')) {
    const bits = Number(part.split('#')[1] ?? 0);
    if (!Number.isFinite(bits) || bits <= 0) continue;
    let rest = Math.floor(bits);
    while (rest > 0) {
      count += rest & 1;
      rest >>>= 1;
    }
  }
  return count;
}

/** 读取角色行 ID */
export function roleIdOf(row: Record<string, unknown> | null | undefined): number {
  if (!row) return 0;
  const value = Number(getValueByKey(row, 'Id') ?? 0);
  return Number.isFinite(value) ? value : 0;
}

/** 把列表行归一成角色摘要（缺字段不造值：permissionCount 可空、dataScope 可空） */
export function toRoleSummary(row: Record<string, unknown> | null | undefined): RoleSummary {
  if (!row) {
    return { id: 0, name: '', remark: '', isSystem: false, enabled: true, type: null, dataScope: null, permissionCount: null };
  }
  return {
    id: roleIdOf(row),
    name: String(getValueByKey(row, 'Name') ?? ''),
    remark: String(getValueByKey(row, 'Remark') ?? ''),
    isSystem: toBoolean(getValueByKey(row, 'IsSystem'), false),
    enabled: toBoolean(getValueByKey(row, 'Enable'), true),
    type: toOptionalNumber(getValueByKey(row, 'Type')),
    dataScope: parseDataScope(getValueByKey(row, 'DataScope')),
    permissionCount: countPermissionFlags(getValueByKey(row, 'Permission')),
  };
}

/** 后端 DataScope 数值：默认 -1 之外，角色常用的范围为 0 全部 ~ 4 自定义 */
export function parseDataScope(value: unknown): number | null {
  if (typeof value === 'number' && Number.isInteger(value) && value >= 0 && value <= 4) return value;
  if (typeof value === 'string' && /^\d+$/.test(value.trim())) {
    const n = Number(value.trim());
    return n >= 0 && n <= 4 ? n : null;
  }
  return null;
}

/** 从搜索字段元数据读取 DataScope 的本地化选项（后端 dataSource 驱动） */
export function extractDataScopeOptions(
  searchFields: Array<Pick<FieldMeta, 'name' | 'dataSource'>> | undefined,
): Array<{ value: number; label: string }> {
  const field = (searchFields ?? []).find((item) => String(item.name ?? '').toLowerCase() === 'datascope');
  const source = field?.dataSource;
  if (!source || typeof source !== 'object') return [];
  const options: Array<{ value: number; label: string }> = [];
  for (const [key, label] of Object.entries(source)) {
    const value = Number(key);
    if (value < 0 || value > 4 || !Number.isFinite(value)) continue;
    options.push({ value, label: String(label ?? value) });
  }
  return options.sort((a, b) => a.value - b.value);
}

/** 把行里的 DataScope 值（可能是数字、数字串或本地化文案）解析成选项值 */
export function resolveDataScopeValue(
  value: unknown,
  options: Array<{ value: number; label: string }>,
): number | null {
  const numeric = parseDataScope(value);
  if (numeric !== null) return numeric;
  if (typeof value === 'string') {
    const hit = options.find((item) => item.label === value.trim());
    if (hit) return hit.value;
  }
  return null;
}
