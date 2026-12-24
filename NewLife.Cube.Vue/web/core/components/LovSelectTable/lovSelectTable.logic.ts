/** 将当前页的勾选状态合并到跨页已选值，保留其余页的选择和原有顺序。 */
export function mergePageSelection(
  selectedValues: readonly string[],
  pageValues: readonly string[],
  checkedValues: readonly string[],
): string[] {
  const selected = new Set(selectedValues);
  const checked = new Set(checkedValues);
  for (const value of pageValues) {
    if (checked.has(value)) {
      selected.add(value);
    } else {
      selected.delete(value);
    }
  }
  return [...selected];
}
