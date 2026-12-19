/**
 * 列表表单「全局打开方式」端到端组件测试（openListFormDialog + ModalContainer）
 *
 * 单测里 useModal 常被整体 mock，覆盖不到 form 外层壳与底部操作条；
 * 这里用真实 ModalContainer 挂载抽屉 / 弹窗，确认自定义页头、底部按钮、取消关闭链路在两种形态下都成立。
 *
 * 运行：pnpm test:unit core/views/modals/list-form-dialog/listFormSurface.integration.spec.ts
 */
import { afterEach, describe, expect, it, vi } from 'vitest';
import { nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import ModalContainer from '../../../components/ModalContainer.vue';
import request from '@newlifex/cube-vue/core/utils/request';
import { modals } from '../../../composables/useModal';
import { useFormSurface } from '../../../composables/useFormSurface';
import { testI18n } from '../../../__tests__/helpers/i18n';
import { openListFormDialog } from './openListFormDialog';
import type { FieldMeta } from '../../../types/field';

vi.mock('@newlifex/cube-vue/core/utils/request', async (importOriginal) => ({
  ...(await importOriginal<typeof import('@newlifex/cube-vue/core/utils/request')>()),
  default: vi.fn(async () => undefined),
}));

const FIELDS: FieldMeta[] = [
  // 选填：聚焦「点击保存 → 校验通过 → useModal 确认链路」，必填拦截已有专门用例覆盖
  { name: 'Name', displayName: '名称', typeName: 'String', length: 50, nullable: true, required: false },
  { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
];

async function settle(): Promise<void> {
  await nextTick();
  await nextTick();
  await new Promise((resolve) => setTimeout(resolve, 0));
  await nextTick();
}

function buttonTexts(root: Element): string[] {
  return [...root.querySelectorAll('.fsf-actions button')].map(
    (button) => button.textContent?.trim() ?? '',
  );
}

function cleanup(): void {
  modals.splice(0);
  document.body.innerHTML = '';
  useFormSurface().setFormSurface('drawer');
}

afterEach(cleanup);

describe('列表表单全局打开方式（真实 ModalContainer）', () => {
  it('默认 drawer：el-drawer 内渲染统一页头、底部操作条，取消后 resolve(false)', async () => {
    const wrapper = mount(ModalContainer, {
      attachTo: document.body,
      global: { plugins: [ElementPlus, testI18n] },
    });

    const promise = openListFormDialog({
      title: '新增用户',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });
    await settle();

    const drawer = document.body.querySelector<HTMLElement>('.cube-form-surface.el-drawer');
    expect(drawer).not.toBeNull();
    expect(drawer!.querySelector('.fss-title')?.textContent).toBe('新增用户');
    expect(buttonTexts(drawer!)).toEqual(['取消', '保存']);
    // 原 ElDrawer 页头 / 页脚不重复展示：头部使用 fss-head，底部使用 fsf-actions
    expect(drawer!.querySelector('.el-drawer__header')).toBeNull();
    expect(drawer!.querySelectorAll('.el-drawer__footer button')).toHaveLength(0);

    const cancel = [...drawer!.querySelectorAll<HTMLButtonElement>('.fsf-actions button')].find(
      (button) => button.textContent?.trim() === '取消',
    )!;
    cancel.click();
    await expect(promise).resolves.toBe(false);

    wrapper.unmount();
  });

  it('modal：el-dialog 内渲染同一份页头 / 操作条，取消后 resolve(false)', async () => {
    useFormSurface().setFormSurface('modal');
    const wrapper = mount(ModalContainer, {
      attachTo: document.body,
      global: { plugins: [ElementPlus, testI18n] },
    });

    const promise = openListFormDialog({
      title: '编辑用户',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });
    await settle();

    const dialog = document.body.querySelector<HTMLElement>('.cube-form-surface.el-dialog');
    expect(dialog).not.toBeNull();
    expect(dialog!.querySelector('.fss-title')?.textContent).toBe('编辑用户');
    expect(buttonTexts(dialog!)).toEqual(['取消', '保存']);
    // 原 ElDialog 页脚按钮不会重复出现
    expect(dialog!.querySelectorAll('.el-dialog__footer button')).toHaveLength(0);

    const cancel = [...dialog!.querySelectorAll<HTMLButtonElement>('.fsf-actions button')].find(
      (button) => button.textContent?.trim() === '取消',
    )!;
    cancel.click();
    await expect(promise).resolves.toBe(false);

    wrapper.unmount();
  });

  it('modal：点击底部保存走 useModal 确认链路，POST 成功后 resolve(true)', async () => {
    useFormSurface().setFormSurface('modal');
    const wrapper = mount(ModalContainer, {
      attachTo: document.body,
      global: { plugins: [ElementPlus, testI18n] },
    });

    const promise = openListFormDialog({
      title: '新增用户',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });
    await settle();

    const dialog = document.body.querySelector<HTMLElement>('.cube-form-surface.el-dialog')!;
    const save = [...dialog.querySelectorAll<HTMLButtonElement>('.fsf-actions button')].find(
      (button) => button.textContent?.trim() === '保存',
    )!;
    save.click();

    await expect(promise).resolves.toBe(true);
    expect(vi.mocked(request)).toHaveBeenCalledWith({
      url: '/api/test',
      method: 'post',
      data: { Enable: false },
    });

    wrapper.unmount();
  });
});
