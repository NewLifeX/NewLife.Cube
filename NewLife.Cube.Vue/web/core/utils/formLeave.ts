/**
 * 未保存离开确认。
 *
 * 表单页、单对象页和列表弹窗共用：有改动时先问一句，取消就留在当前页。
 */
import { onBeforeUnmount, onMounted } from 'vue';
import { onBeforeRouteLeave } from 'vue-router';
import { ElMessageBox } from 'element-plus';
import i18n from '../i18n';
import { FORM_LEAVE_MESSAGES } from '../i18n/formLeave';

for (const [locale, messages] of Object.entries(FORM_LEAVE_MESSAGES)) {
  i18n.global.mergeLocaleMessage(locale, messages);
}

/** 表单快照。键排序后比较，避免字段写入顺序造成误报 */
export function formSnapshot(model: Record<string, unknown> | null | undefined): string {
  const source = model ?? {};
  const keys = Object.keys(source).sort();
  return JSON.stringify(keys.map((key) => [key, source[key]]));
}

/** 当前模型是否偏离已保存快照 */
export function isFormDirty(model: Record<string, unknown> | null | undefined, snapshot: string): boolean {
  return formSnapshot(model) !== snapshot;
}

/** 询问是否丢弃未保存修改：默认聚焦“继续编辑”，确认按钮用危险色标明放弃。返回 true 表示确定离开 */
export async function confirmDiscardUnsaved(): Promise<boolean> {
  try {
    await ElMessageBox.confirm(
      i18n.global.t('formLeave.message'),
      i18n.global.t('formLeave.title'),
      {
        type: 'warning',
        confirmButtonText: i18n.global.t('formLeave.discard'),
        cancelButtonText: i18n.global.t('formLeave.keepEditing'),
        confirmButtonClass: 'el-button--danger',
        closeOnClickModal: false,
      },
    );
    return true;
  } catch {
    return false;
  }
}

/**
 * 路由离开与关闭页签时确认。
 * @param dirty 当前是否有未保存修改
 */
export function useUnsavedLeave(dirty: () => boolean): void {
  onBeforeRouteLeave(async () => {
    if (!dirty()) return true;
    return confirmDiscardUnsaved();
  });

  function onBeforeUnload(event: BeforeUnloadEvent): void {
    if (!dirty()) return;
    event.preventDefault();
    event.returnValue = '';
  }

  onMounted(() => window.addEventListener('beforeunload', onBeforeUnload));
  onBeforeUnmount(() => window.removeEventListener('beforeunload', onBeforeUnload));
}
