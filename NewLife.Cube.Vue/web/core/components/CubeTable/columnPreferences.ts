/**
 * 推荐列设置与用户列设置分开保存。版本名区分规则来源，换推荐方案时
 * 不把旧用户的显式隐藏无条件当作新方案的个人覆盖。
 */
export interface ColumnPreferences {
  schema?: string;
  visible?: Record<string, boolean>;
  order?: string[];
  fixed?: Record<string, 'left' | 'right' | ''>;
}

export interface ColumnRecommendation {
  /** 平台/团队的推荐规则标识。 */
  owner?: string;
  /** 推荐版本，方便比较与展示。 */
  published?: string;
  visible?: Record<string, boolean>;
  order?: string[];
  fixed?: Record<string, 'left' | 'right' | ''>;
  /** 推荐设置版本；改变它使未覆盖的字段回到新建议。 */
  version?: string;
}

const cleanVisibility = (value: unknown): Record<string, boolean> => {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
  const out: Record<string, boolean> = {};
  for (const [key, visible] of Object.entries(value)) if (typeof visible === 'boolean') out[key] = visible;
  return out;
};

const cleanKeys = (value: unknown): string[] => Array.isArray(value)
  ? [...new Set(value.filter((key): key is string => typeof key === 'string' && key.length > 0))] : [];

const cleanFixed = (value: unknown): Record<string, 'left' | 'right'> => {
  if (!value || typeof value !== 'object' || Array.isArray(value)) return {};
  const out: Record<string, 'left' | 'right'> = {};
  for (const [key, side] of Object.entries(value)) if (side === 'left' || side === 'right') out[key] = side;
  return out;
};

/** 与固定列 UI/当前列集合比较时共用结构。 */
export const cleanFixedColumns = cleanFixed;

export function readColumnPreferences(value: string | null): ColumnPreferences {
  if (!value) return {};
  try {
    const parsed = JSON.parse(value) as Record<string, unknown>;
    if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) return {};
    return { schema: typeof parsed.schema === 'string' ? parsed.schema : undefined, visible: cleanVisibility(parsed.visible), order: cleanKeys(parsed.order), fixed: cleanFixed(parsed.fixed) };
  } catch { return {}; }
}

/** 仅采用推荐版本相符的个人覆盖；字段新增的规则仍对原用户生效。 */
export function mergeColumnRecommendation(defaults: ColumnRecommendation, preferences: ColumnPreferences): ColumnRecommendation {
  const current = preferences.schema === `${defaults.owner ?? ''}@${defaults.version ?? ''}`;
  return {
    visible: { ...cleanVisibility(defaults.visible), ...(current ? cleanVisibility(preferences.visible) : {}) },
    order: current && preferences.order?.length ? [...preferences.order] : cleanKeys(defaults.order),
    fixed: { ...cleanFixed(defaults.fixed), ...(current ? cleanFixed(preferences.fixed) : {}) },
  };
}

/** 重置后落盘推荐方案，也可撤销更换推荐规则后产生的个人差异。 */
export function resetColumnPreferences(defaults: ColumnRecommendation): ColumnPreferences {
  return { schema: `${defaults.owner ?? ''}@${defaults.version ?? ''}`, visible: cleanVisibility(defaults.visible), order: cleanKeys(defaults.order), fixed: cleanFixed(defaults.fixed) };
}
