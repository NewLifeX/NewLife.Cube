/**
 * `CubeTableFormDialog` 的 preset 集成测试
 *
 * 纯函数合并已由 `pagePreset.spec` 覆盖；这里钉住「页面 preset 真的传到了表单渲染器」，
 * 防止引擎合并成功但弹窗仍按默认两列/自动分组渲染。
 *
 * 运行：pnpm test:unit core/components/CubeTable/__tests__/CubeTableFormDialog.spec.ts
 */
import './domShims';
import { afterEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import { mount } from '@vue/test-utils';
import ElementPlus, { ElDialog, ElDrawer } from 'element-plus';
import CubeTableFormDialog from '../CubeTableFormDialog.vue';
import FormContent from '../../../views/components/FormContent.vue';
import { useFormSurface } from '../../../composables/useFormSurface';
import { FIELDS, makeFakeCtx } from './fakeCtx';
import { testI18n } from '../../../__tests__/helpers/i18n';

describe('CubeTableFormDialog preset 集成', () => {
  afterEach(() => {
    // 全局打开方式是模块级单例，用例间恢复默认（右侧抽屉）
    useFormSurface().setFormSurface('drawer');
  });

  it('应该把 preset 的表单列数与分组方式传给 FormContent', async () => {
    const ctx = makeFakeCtx({
      formFields: [FIELDS.name, FIELDS.count],
      preset: {
        form: { columns: 3, groupBy: 'category' },
      },
    });
    ctx.dialogVisible.value = true;

    const wrapper = mount(CubeTableFormDialog, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    const content = wrapper.findComponent(FormContent);
    expect(content.exists()).toBe(true);
    expect(content.props('columns')).toBe(3);
    expect(content.props('groupBy')).toBe('category');
  });

  it('应该按字段数自适应 当没有 preset 时', async () => {
    const ctx = makeFakeCtx({ formFields: [FIELDS.name, FIELDS.count] });
    ctx.dialogVisible.value = true;

    const wrapper = mount(CubeTableFormDialog, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    const content = wrapper.findComponent(FormContent);
    expect(content.props('columns')).toBe(2);
    expect(content.props('groupBy')).toBe('auto');
  });

  it('默认用右侧抽屉承载表单，并保留同一份 FormContent', async () => {
    const ctx = makeFakeCtx({ formFields: [FIELDS.name] });
    ctx.dialogVisible.value = true;

    const wrapper = mount(CubeTableFormDialog, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    expect(wrapper.findComponent(ElDrawer).exists()).toBe(true);
    expect(wrapper.findComponent(ElDialog).exists()).toBe(false);
    expect(wrapper.findComponent(FormContent).exists()).toBe(true);
    // 全局样式以 cube-form-surface 为宿主锚点（去默认页头/内边距、手机端全屏）
    expect(document.body.querySelector('.cube-form-surface.el-drawer')).not.toBeNull();
  });

  it('全局打开方式切到 modal 时改为居中弹窗，表单主体不变', async () => {
    useFormSurface().setFormSurface('modal');
    const ctx = makeFakeCtx({ formFields: [FIELDS.name] });
    ctx.dialogVisible.value = true;

    const wrapper = mount(CubeTableFormDialog, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await nextTick();
    await nextTick();

    expect(wrapper.findComponent(ElDialog).exists()).toBe(true);
    expect(wrapper.findComponent(ElDrawer).exists()).toBe(false);
    expect(wrapper.findComponent(FormContent).exists()).toBe(true);
    expect(document.body.querySelector('.cube-form-surface.el-dialog')).not.toBeNull();
  });
});
