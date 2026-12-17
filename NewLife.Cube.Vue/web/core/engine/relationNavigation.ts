import type { RelationDefinition } from './pagePreset';

/** 关联逻辑上下文用简短白名单，避免把整行业务字段或凭据带入地址栏。 */
export function relationContext(value: Record<string, unknown>): Record<string, string | number> {
  const context: Record<string, string | number> = {};
  for (const [key, item] of Object.entries(value)) {
    if (!/^[a-zA-Z][a-zA-Z0-9_]{0,63}$/.test(key) || /token|secret|password|cookie|authorization/i.test(key)) continue;
    if (typeof item === 'string' && item.length > 0 && item.length <= 200) context[key] = item;
    else if (typeof item === 'number' && Number.isFinite(item)) context[key] = item;
  }
  return context;
}

export interface RelationLink {
  definition: RelationDefinition;
  context: Record<string, unknown>;
  to: { path: string; query: Record<string, string | number> };
}

/** 只生成同应用的路径和明确的关联键；无关联不生成入口，是否能看由目标接口或业务判断。 */
export function resolveRelation(definition: RelationDefinition, row: Record<string, unknown>): RelationLink | null {
  if (!definition.route || !definition.route.startsWith('/') || definition.route.startsWith('//')) return null;
  const context = relationContext(definition.context(row) || {});
  if (!Object.keys(context).length || /^(?:https?:)?\/\//i.test(definition.route)) return null;
  const sorted = Object.fromEntries(Object.entries(context).sort(([a], [b]) => a.localeCompare(b)));
  return { definition, context: sorted, to: { path: definition.route, query: sorted } };
}
