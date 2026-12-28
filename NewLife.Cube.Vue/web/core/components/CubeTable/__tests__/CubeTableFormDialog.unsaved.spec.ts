/**
 * CubeTableFormDialog 未保存修改确认回归。
 *
 * 未改动、详情回填完成、改后恢复原值都不应提示；真实修改、恢复出未保存草稿
 * 才在取消、页头关闭或 ESC 时先确认，并按“继续编辑 / 放弃修改”处理。
 */
import './domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus, { ElDrawer, ElMessageBox } from 'element-plus';
import CubeTableFormDialog from '../CubeTableFormDialog.vue';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';
import { readDraft, writeDraft, type FormDraft } from '../../../utils/formDraft';
import { useFormSurface } from '../../../composables/useFormSurface';

const SCOPE = 'test:form-leave';

async function mountEdit(options: { restored?: boolean; initialName?: string } = {}) {
  const ctx = makeFakeCtx({
    formFields: [FIELDS.id, FIELDS.name, FIELDS.count],
    formMode: 'edit',
  });
  Object.assign(ctx.formModel, {
    Id: 7,
    Name: options.initialName ?? '原始值',
    Count: 302,
  });
  let restoredDraft: FormDraft | null = null;
  if (options.restored) {
    restoredDraft = writeDraft(sessionStorage, SCOPE, { Name: '草稿值' });
    ctx.formModel.Name = '草稿值';
  }
  const closeDialog = vi.fn(() => {
    ctx.dialogVisible.value = false;
  });
  ctx.closeDialog = closeDialog;
  ctx.dialogVisible.value = true;
  const wrapper = mount(CubeTableFormDialog, {
    props: { ctx, draftScope: SCOPE, restoredDraft },
    attachTo: document.body,
    global: { plugins: [ElementPlus, testI18n] },
  });
  await nextTick();
  await nextTick();
  return { ctx, wrapper, closeDialog };
}

async function clickFooter(wrapper: Awaited<ReturnType<typeof mountEdit>>['wrapper'], text: string) {
  const button = wrapper.findAllComponents({ name: 'ElButton' }).find((item) => item.text() === text);
  expect(button, `未找到底部按钮：${text}`).toBeTruthy();
  await button!.trigger('click');
  await nextTick();
}

describe('CubeTableFormDialog 未保存修改确认', () => {
  beforeEach(() => {
    sessionStorage.clear();
    useFormSurface().setFormSurface('drawer');
  });

  afterEach(() => {
    vi.restoreAllMocks();
    document.body.innerHTML = '';
    sessionStorage.clear();
    useFormSurface().setFormSurface('drawer');
  });

  it('未修改直接取消：不确认，直接关闭', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { ctx, wrapper, closeDialog } = await mountEdit();

    await clickFooter(wrapper, '取消');

    await vi.waitFor(() => expect(closeDialog).toHaveBeenCalledTimes(1));
    expect(confirm).not.toHaveBeenCalled();
    expect(ctx.dialogVisible.value).toBe(false);
    wrapper.unmount();
  });

  it('未修改点页头关闭：不确认，直接关闭', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { ctx, wrapper } = await mountEdit();
    const closeButton = document.body.querySelector<HTMLButtonElement>('.fss-close');
    expect(closeButton).not.toBeNull();

    closeButton!.click();
    await nextTick();
    await nextTick();

    expect(confirm).not.toHaveBeenCalled();
    expect(ctx.dialogVisible.value).toBe(false);
    wrapper.unmount();
  });

  it('未修改按 ESC：不确认，允许关闭', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { wrapper } = await mountEdit();
    const beforeClose = wrapper.findComponent(ElDrawer).props('beforeClose') as (
      done: () => void,
    ) => Promise<void>;
    const done = vi.fn();

    await beforeClose(done);

    expect(confirm).not.toHaveBeenCalled();
    expect(done).toHaveBeenCalledTimes(1);
    wrapper.unmount();
  });

  it('修改后取消：先确认；继续编辑时不关闭', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockRejectedValueOnce('cancel');
    const { ctx, wrapper, closeDialog } = await mountEdit();
    ctx.formModel.Name = '改过了';
    await nextTick();

    await clickFooter(wrapper, '取消');

    await vi.waitFor(() => expect(confirm).toHaveBeenCalledTimes(1));
    expect(closeDialog).not.toHaveBeenCalled();
    expect(ctx.dialogVisible.value).toBe(true);
    wrapper.unmount();
  });

  it('修改后确认放弃：关闭并清理当前草稿', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { ctx, wrapper, closeDialog } = await mountEdit();
    ctx.formModel.Name = '改过了';
    writeDraft(sessionStorage, SCOPE, { Name: '改过了' });
    await nextTick();

    await clickFooter(wrapper, '取消');

    await vi.waitFor(() => expect(closeDialog).toHaveBeenCalledTimes(1));
    expect(confirm).toHaveBeenCalledTimes(1);
    expect(readDraft(sessionStorage, SCOPE)).toBeNull();
    expect(wrapper.emitted('discarded')).toBeTruthy();
    expect(ctx.dialogVisible.value).toBe(false);
    wrapper.unmount();
  });

  it('重新打开并恢复出未保存草稿：即使未再输入也要确认', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const { wrapper, closeDialog } = await mountEdit({ restored: true });

    await clickFooter(wrapper, '取消');

    await vi.waitFor(() => expect(closeDialog).toHaveBeenCalledTimes(1));
    expect(confirm).toHaveBeenCalledTimes(1);
    wrapper.unmount();
  });

  it('编辑详情回填完成后才建立基线：回填本身不算修改', async () => {
    const confirm = vi.spyOn(ElMessageBox, 'confirm').mockResolvedValue('confirm' as never);
    const ctx = makeFakeCtx({
      formFields: [FIELDS.id, FIELDS.name, FIELDS.count],
      formMode: 'edit',
    });
    ctx.formLoading.value = true;
    ctx.dialogVisible.value = true;
    const closeDialog = vi.fn(() => {
      ctx.dialogVisible.value = false;
    });
    ctx.closeDialog = closeDialog;
    const wrapper = mount(CubeTableFormDialog, {
      props: { ctx, draftScope: SCOPE },
      attachTo: document.body,
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    Object.assign(ctx.formModel, { Id: 7, Name: '详情回填值', Count: 302 });
    ctx.formLoading.value = false;
    await nextTick();
    await nextTick();
    await clickFooter(wrapper, '取消');

    await vi.waitFor(() => expect(closeDialog).toHaveBeenCalledTimes(1));
    expect(confirm).not.toHaveBeenCalled();
    wrapper.unmount();
  });
});
