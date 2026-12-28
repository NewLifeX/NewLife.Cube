import { afterEach, describe, expect, it, vi } from 'vitest';
import { ElMessageBox } from 'element-plus';
import i18n from '../../i18n';
import { FORM_LEAVE_MESSAGES } from '../../i18n/formLeave';
import { confirmDiscardUnsaved, formSnapshot, isFormDirty } from '../formLeave';

describe('formLeave', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('应该忽略键顺序并识别修改', () => {
    const base = formSnapshot({ b: 1, a: 'x' });
    expect(formSnapshot({ a: 'x', b: 1 })).toBe(base);
    expect(isFormDirty({ a: 'y', b: 1 }, base)).toBe(true);
  });

  it('应该为全部支持语言提供确认文案', () => {
    expect(Object.keys(FORM_LEAVE_MESSAGES)).toHaveLength(11);
    for (const messages of Object.values(FORM_LEAVE_MESSAGES)) {
      expect(Object.keys(messages).sort()).toEqual([
        'formLeave.discard',
        'formLeave.keepEditing',
        'formLeave.message',
        'formLeave.title',
      ]);
    }
  });

  it('应该用“继续编辑 / 放弃修改”区分两个动作并给放弃按钮危险色', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);

    await expect(confirmDiscardUnsaved()).resolves.toBe(true);
    expect(confirm).toHaveBeenCalledWith(
      i18n.global.t('formLeave.message'),
      i18n.global.t('formLeave.title'),
      expect.objectContaining({
        type: 'warning',
        confirmButtonText: i18n.global.t('formLeave.discard'),
        cancelButtonText: i18n.global.t('formLeave.keepEditing'),
        confirmButtonClass: 'el-button--danger',
        closeOnClickModal: false,
      }),
    );
  });

  it('应该把取消或关闭确认框视为继续编辑', async () => {
    vi.spyOn(ElMessageBox, 'confirm').mockRejectedValue('cancel');

    await expect(confirmDiscardUnsaved()).resolves.toBe(false);
  });
});
