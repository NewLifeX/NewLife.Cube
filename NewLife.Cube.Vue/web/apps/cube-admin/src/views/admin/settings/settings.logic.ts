/**
 * 设置中心表单草稿的纯函数：快照、脏检查。
 *
 * 只做数据比较，不依赖 Vue / DOM，便于单测与复用。
 */

/** 复制一份设置表单模型，避免「已保存快照」与编辑中的对象共享引用 */
export function cloneSettingsModel(model: Record<string, unknown>): Record<string, unknown> {
  return JSON.parse(JSON.stringify(model ?? {})) as Record<string, unknown>;
}

/**
 * 归一化比较值：对象按键名排序、丢弃 undefined，数组保持顺序。
 * 使字段顺序不同的两个等价模型也判定为相同。
 */
function normalizeValue(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(normalizeValue);
  if (value && typeof value === 'object') {
    const source = value as Record<string, unknown>;
    const sorted: Record<string, unknown> = {};
    for (const key of Object.keys(source).sort()) {
      if (source[key] !== undefined) sorted[key] = normalizeValue(source[key]);
    }
    return sorted;
  }
  return value;
}

/** 当前编辑模型是否与上次保存值不同（用于未保存提示与「恢复上次保存」按钮） */
export function isSettingsModelDirty(
  current: Record<string, unknown>,
  saved: Record<string, unknown>,
): boolean {
  return JSON.stringify(normalizeValue(current)) !== JSON.stringify(normalizeValue(saved));
}

/** 设置页在表单页与列表页两种形态之间切换时，导航项是否处于当前路由 */
export function isActiveSettingsController(controller: string, activeController: string): boolean {
  return !!controller && controller === activeController;
}
