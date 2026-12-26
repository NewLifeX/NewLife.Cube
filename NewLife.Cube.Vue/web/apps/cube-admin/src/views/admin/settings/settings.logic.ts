/**
 * 设置中心表单的纯函数：草稿快照、脏检查与字段显隐规则。
 *
 * 只做数据比较与规则计算，不依赖 Vue / DOM，便于单测与复用。
 */
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';

/** 地图密钥字段 → 仅在其对应服务商被选中时显示（键与后端 MapProvider 下拉选项一致） */
const MAP_KEY_PROVIDERS = new Map<string, string>([
  ['BaiduMapKey', 'Baidu'],
  ['TiandituMapKey', 'Tianditu'],
]);

/** 按字段名读取模型值，兼容后端 PascalCase 与接口返回的 camelCase */
function readModelValue(model: Record<string, unknown>, name: string): unknown {
  if (name in model) return model[name];
  const lower = name.toLowerCase();
  const key = Object.keys(model).find((item) => item.toLowerCase() === lower);
  return key === undefined ? undefined : model[key];
}

/**
 * 给地图密钥字段挂上按服务商显隐的 visibleWhen，字段本身仍保留在 fields 与 model 中。
 *
 * 隐藏只影响表单渲染与校验，不会把模型里的值删掉：切换服务商后另一家的密钥原样保留，
 * 保存时仍按完整字段集提交所有字段。未设置或未知服务商按默认 Offline 处理，两个密钥框都不显示。
 */
export function withMapKeyVisibility(fields: FieldMeta[]): FieldMeta[] {
  return fields.map((field) => {
    const provider = MAP_KEY_PROVIDERS.get(field.name);
    if (!provider) return field;
    return {
      ...field,
      visibleWhen: (model) => {
        const current = readModelValue(model, 'MapProvider') ?? 'Offline';
        return String(current) === provider && (field.visibleWhen?.(model) ?? true);
      },
    };
  });
}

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
