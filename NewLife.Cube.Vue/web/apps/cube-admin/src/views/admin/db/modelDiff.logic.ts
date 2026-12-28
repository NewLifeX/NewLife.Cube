import type { DbDiffView } from '@newlifex/cube-vue/core/utils/dbSchema';

/** 差异行的稳定键：优先物理表名，缺失时退回逻辑名 */
export function diffRowKey(item: Pick<DbDiffView, 'tableName' | 'name'>): string {
  return item.tableName || item.name || '';
}

/**
 * 按关键字筛选差异表
 * @param items 差异表集合
 * @param keyword 关键字，匹配逻辑名、物理表名、显示名与多出字段名
 * @returns 过滤后的差异表
 */
export function filterDiffTables(items: readonly DbDiffView[], keyword: string): DbDiffView[] {
  const key = keyword.trim().toLowerCase();
  if (!key) return [...items];

  return items.filter((item) =>
    [item.name, item.tableName, item.displayName, ...item.extraColumns].some((text) =>
      String(text ?? '').toLowerCase().includes(key),
    ),
  );
}

/**
 * 可见差异是否全部展开
 * @param items 当前可见差异表
 * @param expandedKeys 已展开行的键
 * @returns 有可见项且全部展开时为 true
 */
export function isAllDiffsExpanded(items: readonly DbDiffView[], expandedKeys: readonly string[]): boolean {
  if (!items.length) return false;
  const expanded = new Set(expandedKeys);
  return items.every((item) => expanded.has(diffRowKey(item)));
}
