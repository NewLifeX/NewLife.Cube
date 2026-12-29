import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import { defineComponent } from 'vue';
import ElementPlus from 'element-plus';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import { makeFakeCtx } from '@newlifex/cube-vue/core/components/CubeTable/__tests__/fakeCtx';
import RolePage from './index.vue';
import { roleMessages } from './role.messages';

testI18n.global.mergeLocaleMessage('zh-CN', roleMessages['zh-CN']);

vi.mock('vue-router', () => ({ useRoute: () => ({ path: '/Admin/Role' }) }));

const CubeTableStub = defineComponent({
  name: 'CubeTable',
  props: ['showPageHelp', 'pageDescription', 'showSearch', 'showAdd', 'showImport', 'columnsSetting'],
  setup() {
    return {
      ctx: makeFakeCtx({
        keyword: 'admin',
        setting: { enableAdd: true },
        searchFields: [
          { name: 'q', displayName: '关键字', typeName: 'String' },
          { name: 'dtStart', displayName: '更新时间', typeName: 'DateTime', kind: 'range', end: 'dtEnd', itemType: 'Date' },
          { name: 'Enable', displayName: '启用', typeName: 'Boolean' },
        ],
      }),
    };
  },
  template:
    '<div class="ct-stub"><slot name="actions" :ctx="ctx" /><slot name="toolbar-extra" /><slot name="table" :ctx="ctx" /></div>',
});

const RoleWorkspaceStub = defineComponent({
  name: 'RoleWorkspace',
  props: ['ctx'],
  template: '<div class="role-workspace-stub" />',
});

const RoleHelpDialogStub = defineComponent({
  name: 'RoleHelpDialog',
  props: ['modelValue'],
  template: '<div class="role-help-dialog-stub" />',
});

function mountPage() {
  return mount(RolePage, {
    global: {
      plugins: [ElementPlus, testI18n],
      stubs: {
        CubeTable: CubeTableStub,
        RoleWorkspace: RoleWorkspaceStub,
        RoleHelpDialog: RoleHelpDialogStub,
      },
    },
  });
}

describe('RolePage 角色权限页工具栏', () => {
  it('工具栏最左提供新增角色与关键字日期搜索，保留权限说明且不渲染可见页头', async () => {
    const wrapper = mountPage();
    await flushPromises();
    const table = wrapper.findComponent(CubeTableStub);

    // 页面说明走 CubeTable 的 pageDescription；关闭通用说明入口，避免与自有权限说明弹窗重复
    expect(table.props('pageDescription')).toBe(roleMessages['zh-CN']['rolePage.subtitle']);
    expect(table.props('showPageHelp')).toBe(false);
    expect(wrapper.text()).not.toContain(roleMessages['zh-CN']['rolePage.title']);
    expect(wrapper.findAll('[data-testid="role-help"]')).toHaveLength(1);

    // 新增角色位于工具栏最左，权限说明在其右侧
    const add = wrapper.find('[data-testid="role-add"]');
    expect(add.exists()).toBe(true);
    expect(
      wrapper
        .findAll('[data-testid="role-add"], [data-testid="role-help"]')
        .map((node) => node.attributes('data-testid')),
    ).toEqual(['role-add', 'role-help']);
    const ctx = (table.vm as unknown as { ctx: ReturnType<typeof makeFakeCtx> }).ctx;
    const openCreate = vi.spyOn(ctx, 'openCreate');
    await add.trigger('click');
    expect(openCreate).toHaveBeenCalledTimes(1);

    // 关键字与单个日期区间在工具栏内默认可见，其余条件收进更多
    expect(wrapper.find('.role-toolbar .cts-keyword').exists()).toBe(true);
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    expect(picker.exists()).toBe(true);
    expect(picker.props('type')).toBe('daterange');
    expect(picker.props('valueFormat')).toBe('YYYY-MM-DD');
    expect(wrapper.find('[data-role="search-more"]').exists()).toBe(true);

    const dialog = wrapper.findComponent(RoleHelpDialogStub);
    expect(dialog.props('modelValue')).toBe(false);
    await wrapper.find('[data-testid="role-help"]').trigger('click');
    expect(dialog.props('modelValue')).toBe(true);
  });
});
