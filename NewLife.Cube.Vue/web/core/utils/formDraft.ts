/** 新建或单对象表单的本地草稿。只保存输入，不保存页面返回的权限、附件或服务端字段。 */
export interface FormDraft {
  revision: string;
  values: Record<string, unknown>;
}

const scopeKey = (scope: string) => `cube-form-draft:${scope}`;

/** 不同项目、表单、对象和模式各自隔离；名称不参与 ID 或路径拼接。 */
export function formDraftScope(values: {
  namespace: string;
  collection: string;
  key?: number | string | null;
  mode?: string;
}): string {
  return JSON.stringify([values.namespace, values.collection, values.key ?? 'new', values.mode ?? 'edit']);
}

/** 单个损坏字段只忽略自身，其他可编辑输入仍可恢复；没有可用输入时返回 null。 */
export function readDraft(storage: Pick<Storage, 'getItem'>, scope: string): FormDraft | null {
  try {
    const draft = JSON.parse(storage.getItem(scopeKey(scope)) ?? 'null') as Partial<FormDraft> | null;
    if (!draft || typeof draft !== 'object' || !draft.values || typeof draft.values !== 'object' || Array.isArray(draft.values)) return null;
    const valid = (item: unknown) => {
      if (item === null) return true;
      if (typeof item === 'string') return item.length <= 20000;
      if (typeof item === 'number') return Number.isFinite(item);
      return typeof item === 'boolean';
    };
    if (Object.keys(draft.values).length > 128) return null;
    if (Object.hasOwn(draft.values, '__proto__')) return null;
    const values: Record<string, unknown> = {};
    for (const [key, value] of Object.entries(draft.values)) {
      if (Array.isArray(value) ? value.every(valid) : valid(value)) values[key] = value;
    }
    return Object.keys(values).length ? { revision: typeof draft.revision === 'string' ? draft.revision : '', values } : null;
  } catch {
    return null;
  }
}

/** 只接受后端仍然存在的可编辑字段；旧版本被禁用的字段不恢复为可提交值。 */
export function draftPayload(draft: FormDraft, fields: Array<{ name: string; hidden?: boolean; isReadOnly?: boolean; visibleWhen?: (model: Record<string, unknown>) => boolean }>): Record<string, unknown> {
  const out: Record<string, unknown> = {};
  for (const field of fields) {
    if (field.hidden || field.isReadOnly || !(field.name in draft.values)) continue;
    const value = draft.values[field.name];
    if (value === undefined || value === null || typeof value === 'string' || typeof value === 'boolean' || (typeof value === 'number' && Number.isFinite(value))) out[field.name] = value;
    else if (Array.isArray(value) && value.every(item => ['string', 'number', 'boolean'].includes(typeof item))) out[field.name] = [...value];
  }
  const present = Object.entries(out);
  const eligible = fields.filter(field => !field.hidden && !field.isReadOnly && (field.name in draft.values)).filter(field => !field.visibleWhen || field.visibleWhen(draft.values));
  return Object.fromEntries(present.filter(([key]) => eligible.some(field => field.name === key)));
}

/** 保存前记录当前修订；只有发送时仍对应这次修订的草稿，才能由成功保存清理。 */
export function writeDraft(storage: Pick<Storage, 'setItem'>, scope: string, values: Record<string, unknown>): FormDraft {
  const draft: FormDraft = { revision: `${Date.now()}:${Math.random().toString(36).slice(2)}`, values: { ...values } };
  storage.setItem(scopeKey(scope), JSON.stringify(draft));
  return draft;
}

export function removeSavedDraft(storage: Pick<Storage, 'getItem' | 'removeItem'>, scope: string, revision: string): boolean {
  try {
    const current = readDraft(storage, scope);
    if (!current || current.revision !== revision) return false;
    storage.removeItem(scopeKey(scope));
    return true;
  } catch {
    return false;
  }
}

export function removeDraft(storage: Pick<Storage, 'removeItem'>, scope: string): void {
  try { storage.removeItem(scopeKey(scope)); } catch { /* 浏览器禁用存储不影响继续编辑 */ }
}
