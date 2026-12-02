/** AI 填表目标：接收 fill_form 工具生成的字段值（键为字段名） */
export type AiFillTarget = (values: Record<string, unknown>) => void;

/** 当前打开的表单（后进先出：多层弹窗时只填充最上层表单） */
const targets: AiFillTarget[] = [];

/**
 * 注册 AI 填表目标，返回注销函数。
 * 表单弹窗打开时注册、关闭时注销，确保 fill_form 只作用于当前可见表单。
 *
 * @param target 接收字段值的回调
 * @returns 注销函数（可重复调用）
 */
export function registerAiFillTarget(target: AiFillTarget): () => void {
  targets.push(target);
  return () => {
    const index = targets.indexOf(target);
    if (index >= 0) targets.splice(index, 1);
  };
}

/**
 * 把 AI 生成的字段值应用到当前表单。
 *
 * @param values 字段名到值的映射
 * @returns 有表单接收时返回 true；没有打开的表单时返回 false
 */
export function applyAiFillValues(values: Record<string, unknown>): boolean {
  const target = targets[targets.length - 1];
  if (!target || !values || typeof values !== 'object') return false;

  target(values);
  return true;
}
