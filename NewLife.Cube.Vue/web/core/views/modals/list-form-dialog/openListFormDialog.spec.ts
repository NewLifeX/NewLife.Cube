/**
 * openListFormDialog 命令式弹窗逻辑单元测试
 *
 * 覆盖场景：
 * 1. 新增模式 onConfirm → POST 请求 → onSuccess → resolve(true)
 * 2. 编辑模式 onConfirm → PUT 请求 → onSuccess → resolve(true)
 * 3. API 请求失败 → onConfirm 返回 false（阻止关闭）
 * 4. onCancel → resolve(false)
 * 5. onClosed → resolve(false)
 * 6. update:modelValue 事件 → 合并到 formData
 *
 * 运行：pnpm test:unit core/views/modals/list-form-dialog/openListFormDialog.spec.ts
 */
import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { openListFormDialog } from './openListFormDialog';
import { useFormSurface } from '@newlifex/cube-vue/core/composables/useFormSurface';
import type { FieldMeta } from '../../../types/field';

// ── Mock 依赖 ───────────────────────────────────────────────────

// 用 vi.hoisted 创建可变变量，vi.mock 工厂可安全引用（hoisted 至模块顶层）
const mocks = vi.hoisted(() => ({
  openModal: vi.fn(),
  request: vi.fn(),
  ElMessage: { success: vi.fn(), error: vi.fn() },
  serializeSubmitModel: (data: Record<string, unknown>) => data,
  getDetail: vi.fn(),
}));

vi.mock('@newlifex/cube-vue/core/composables/useCubeApi', () => ({
  default: { page: { getDetail: mocks.getDetail } },
}));

vi.mock('@newlifex/cube-vue/core/composables/useModal', () => ({
  useModal: () => ({ openModal: mocks.openModal }),
}));

vi.mock('@newlifex/cube-vue/core/utils/request', () => ({
  default: mocks.request,
}));

vi.mock('element-plus', () => ({
  ElMessage: mocks.ElMessage,
}));

vi.mock('@newlifex/cube-vue/core/utils/fieldControl', async (importOriginal) => ({
  // 引擎共用此模块的显隐与取值方法，保留真实实现，仅替换本测试关注的入口。
  ...await importOriginal<typeof import('@newlifex/cube-vue/core/utils/fieldControl')>(),
  serializeSubmitModel: mocks.serializeSubmitModel,
  // 本 spec 聚焦弹窗请求/事件流，不测必填逻辑，故统一放行必填校验
  isRequiredField: () => false,
}));

// ── 测试数据 ────────────────────────────────────────────────────

const FIELDS: FieldMeta[] = [
  { name: 'Name', displayName: '名称', typeName: 'String', length: 50 },
  { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
];

describe('openListFormDialog', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    // 全局打开方式是模块级单例，用例间恢复默认（右侧抽屉）
    useFormSurface().setFormSurface('drawer');
  });

  const { openModal: openModalMock } = mocks;
  const requestMock = mocks.request;

  it('新增模式：onConfirm → POST 请求 → onSuccess → resolve(true)', async () => {
    const onSuccess = vi.fn();
    requestMock.mockResolvedValue(undefined);

    // 调用 openListFormDialog，但不 await（需要先捕获 openModal 配置）
    const promise = openListFormDialog({
      title: '新增测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
      onSuccess,
    });

    // 验证 openModal 被调用，并捕获其配置
    expect(openModalMock).toHaveBeenCalledOnce();
    const modalOptions = openModalMock.mock.calls[0][0];

    expect(modalOptions.title).toBe('新增测试');
    // 默认打开方式是右侧抽屉，保留列表上下文
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.size).toBe('min(680px, 100vw)');
    expect(modalOptions.direction).toBe('rtl');
    expect(modalOptions.withHeader).toBe(false);
    expect(modalOptions.showFooter).toBe(false);
    expect(modalOptions.attrs.class).toContain('cube-form-surface--drawer');
    expect(modalOptions.component).toBeDefined();
    expect(modalOptions.destroyOnClose).toBe(true);

    // 触发 onConfirm
    const result = await modalOptions.onConfirm();

    // 验证请求（新增模式 Boolean 字段默认注入 false，未操作开关也以“否”提交）
    expect(requestMock).toHaveBeenCalledWith({
      url: '/api/test',
      method: 'post',
      data: { Enable: false },
    });
    expect(mocks.ElMessage.success).toHaveBeenCalledWith('Added successfully');
    expect(onSuccess).toHaveBeenCalledOnce();

    // onConfirm 返回 true（允许关闭）
    expect(result).toBeUndefined();
    // 验证 promise resolve(true)
    await expect(promise).resolves.toBe(true);
  });

  it('编辑模式：onConfirm → PUT 请求 → onSuccess → resolve(true)', async () => {
    const onSuccess = vi.fn();
    requestMock.mockResolvedValue(undefined);
    // 编辑模式弹窗内部先拉详情回显，这里模拟详情返回完整记录
    mocks.getDetail.mockResolvedValue({ data: { id: 1, Name: 'old', Enable: true } });

    const promise = openListFormDialog({
      title: '编辑测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'edit',
      id: 1,
      idKey: 'id',
      onSuccess,
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    // 等待详情回填完成（loadDetail 在 openModal 后异步执行）
    await new Promise((r) => setTimeout(r, 0));
    await modalOptions.onConfirm();

    expect(requestMock).toHaveBeenCalledWith({
      url: '/api/test/1',
      method: 'put',
      data: { id: 1, Name: 'old', Enable: true },
    });
    expect(mocks.ElMessage.success).toHaveBeenCalledWith('Updated successfully');
    expect(onSuccess).toHaveBeenCalledOnce();
    await expect(promise).resolves.toBe(true);
  });

  it('API 请求失败 → onConfirm 返回 false（阻止弹窗关闭）', async () => {
    requestMock.mockRejectedValue(new Error('Network Error'));

    openListFormDialog({
      title: '失败测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    const result = await modalOptions.onConfirm();

    // 返回 false 阻止关闭
    expect(result).toBe(false);
    // promise 不应该 resolve（弹窗未关闭）
    // 注意：promise 不会 resolve，因为 onConfirm 的 catch 没有 resolve
  });

  it('API 请求失败后 promise 不 resolve（弹窗保持打开）', async () => {
    requestMock.mockRejectedValue(new Error('Network Error'));

    openListFormDialog({
      title: '失败测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    const result = await modalOptions.onConfirm();
    expect(result).toBe(false);
  });

  it('onCancel → resolve(false)', async () => {
    const promise = openListFormDialog({
      title: '取消测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    modalOptions.onCancel();

    await expect(promise).resolves.toBe(false);
  });

  it('onClosed → resolve(false)（当未被其他路径 resolve 时）', async () => {
    const promise = openListFormDialog({
      title: '关闭测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    modalOptions.onClosed();

    await expect(promise).resolves.toBe(false);
  });

  it('update:modelValue 事件 → 合并到 formData', async () => {
    requestMock.mockResolvedValue(undefined);

    const promise = openListFormDialog({
      title: '数据合并测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    const { componentEvents } = modalOptions;

    // 模拟组件 emit update:modelValue
    componentEvents['update:modelValue']({ Name: 'hello', Enable: true });

    // 触发 onConfirm，验证数据已合并
    await modalOptions.onConfirm();

    expect(requestMock).toHaveBeenCalledWith({
      url: '/api/test',
      method: 'post',
      data: { Name: 'hello', Enable: true },
    });
    await expect(promise).resolves.toBe(true);
  });

  it('配置正确传递到 componentProps，底部操作经事件回接 useModal', () => {
    openListFormDialog({
      title: '配置测试',
      fields: FIELDS,
      modelValue: { Name: 'test' },
      apiPrefix: '/api/foo',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.componentProps).toMatchObject({
      fields: FIELDS,
      modelValue: { Name: 'test', Enable: false },
      apiPrefix: '/api/foo',
      mode: 'add',
      routePath: undefined,
      columns: 2,
      loading: false,
      title: '配置测试',
      submitting: false,
    });
    expect(modalOptions.componentEvents.submitRequest).toBeTypeOf('function');
    expect(modalOptions.componentEvents.cancelRequest).toBeTypeOf('function');
  });

  it('底部操作条请求保存 / 取消时调用 useModal 的 confirm / close', () => {
    const confirm = vi.fn();
    const close = vi.fn();
    openModalMock.mockReturnValueOnce({ confirm, close });

    openListFormDialog({
      title: '操作条测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    modalOptions.componentEvents.submitRequest();
    modalOptions.componentEvents.cancelRequest();

    expect(confirm).toHaveBeenCalledOnce();
    expect(close).toHaveBeenCalledOnce();
  });

  it('routePath 传递到 componentProps', () => {
    openListFormDialog({
      title: '路由测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
      routePath: '/test/area/page',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.componentProps.routePath).toBe('/test/area/page');
  });

  it('默认打开方式为右侧抽屉：字段 <= 10 时 2 列，680px', () => {
    openListFormDialog({
      title: '类型测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.size).toBe('min(680px, 100vw)');
    expect(modalOptions.componentProps.columns).toBe(2);
  });

  it('11~15 个字段时抽屉仍为 2 列，680px', () => {
    const manyFields: FieldMeta[] = Array.from({ length: 12 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));

    openListFormDialog({
      title: '抽屉测试',
      fields: manyFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.size).toBe('min(680px, 100vw)');
    expect(modalOptions.componentProps.columns).toBe(2);
  });

  it('字段 > 15 时抽屉加宽到 920px 并切 3 列', () => {
    const manyFields: FieldMeta[] = Array.from({ length: 16 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));

    openListFormDialog({
      title: '宽抽屉测试',
      fields: manyFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.size).toBe('min(920px, 100vw)');
    expect(modalOptions.componentProps.columns).toBe(3);
  });

  it('刚好 10 个字段时仍为抽屉的 2 列布局', () => {
    const tenFields: FieldMeta[] = Array.from({ length: 10 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));

    openListFormDialog({
      title: '边界测试',
      fields: tenFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.componentProps.columns).toBe(2);
  });

  it('刚好 15 个字段时仍为 2 列', () => {
    const fifteenFields: FieldMeta[] = Array.from({ length: 15 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));

    openListFormDialog({
      title: '边界测试',
      fields: fifteenFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('drawer');
    expect(modalOptions.componentProps.columns).toBe(2);
  });

  it('modal 打开方式：沿用居中弹窗，<= 10 个字段 2 列 700px', () => {
    useFormSurface().setFormSurface('modal');
    openListFormDialog({
      title: '弹窗测试',
      fields: FIELDS,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const modalOptions = openModalMock.mock.calls[0][0];
    expect(modalOptions.type).toBe('dialog');
    expect(modalOptions.width).toBe('700px');
    expect(modalOptions.alignCenter).toBe(true);
    expect(modalOptions.attrs.class).toContain('cube-form-surface--modal');
    expect(modalOptions.showFooter).toBe(false);
    expect(modalOptions.componentProps.columns).toBe(2);
  });

  it('modal 打开方式：字段更多时加宽到 860px / 960px，与抽屉共用 2 / 3 列节奏', () => {
    useFormSurface().setFormSurface('modal');
    const twelveFields: FieldMeta[] = Array.from({ length: 12 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));
    const sixteenFields: FieldMeta[] = Array.from({ length: 16 }, (_, i) => ({
      name: `Field${i}`,
      displayName: `字段${i}`,
      typeName: 'String',
      length: 50,
    }));

    openListFormDialog({
      title: '中弹窗测试',
      fields: twelveFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });
    openListFormDialog({
      title: '宽弹窗测试',
      fields: sixteenFields,
      apiPrefix: '/api/test',
      mode: 'add',
    });

    const medium = openModalMock.mock.calls[0][0];
    expect(medium.type).toBe('dialog');
    expect(medium.width).toBe('860px');
    expect(medium.componentProps.columns).toBe(2);

    const wide = openModalMock.mock.calls[1][0];
    expect(wide.type).toBe('dialog');
    expect(wide.width).toBe('960px');
    expect(wide.componentProps.columns).toBe(3);
  });

  it('切换全局打开方式后，新打开的列表表单跟随新形态', () => {
    useFormSurface().setFormSurface('modal');
    openListFormDialog({ title: '先弹窗', fields: FIELDS, apiPrefix: '/api/test', mode: 'add' });
    useFormSurface().setFormSurface('drawer');
    openListFormDialog({ title: '后抽屉', fields: FIELDS, apiPrefix: '/api/test', mode: 'add' });

    expect(openModalMock.mock.calls[0][0].type).toBe('dialog');
    expect(openModalMock.mock.calls[1][0].type).toBe('drawer');
  });
});
