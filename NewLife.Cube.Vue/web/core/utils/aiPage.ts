/** AI 助手看到的页面形态 */
export interface AiPageContext {
  page: 'list' | 'form' | 'detail';
  mode: 'add' | 'edit' | 'view';
}

/**
 * 按路由判断 AI 助手的页面上下文。
 *
 * 列表保持 list；新增/编辑/单对象配置是 form；详情是 detail。
 * 这样表单桥接和系统诊断能对上当前页，而不是一律当成列表。
 */
export function classifyAiPage(path: string, hasId = false): AiPageContext {
  const normalized = path.split('?')[0].replace(/\/+$/, '').toLowerCase();
  if (normalized.endsWith('/add')) return { page: 'form', mode: 'add' };
  if (normalized.endsWith('/detail')) return { page: 'detail', mode: 'view' };
  if (normalized.endsWith('/edit') || normalized.endsWith('/form') || normalized.endsWith('/object')) {
    return { page: 'form', mode: hasId ? 'edit' : 'add' };
  }
  return { page: 'list', mode: 'add' };
}
