import { describe, expect, it, vi } from 'vitest';
import { mount } from '@vue/test-utils';
import { defineComponent } from 'vue';
import ElementPlus from 'element-plus';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import RolePage from './index.vue';
import { roleMessages } from './role.messages';

testI18n.global.mergeLocaleMessage('zh-CN', roleMessages['zh-CN']);

vi.mock('vue-router', () => ({ useRoute: () => ({ path: '/Admin/Role' }) }));

const CubeTableStub = defineComponent({
  name: 'CubeTable',
  props: ['showPageHelp', 'pageDescription', 'showSearch', 'showAdd', 'showImport', 'columnsSetting'],
  template: '<div class="ct-stub"><slot name="toolbar-extra" /><slot name="table" :ctx="{}" /></div>',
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

describe('RolePage 角色权限页头', () => {
  it('不再渲染可见页头与重复新增，只保留工具栏里的权限说明入口', async () => {
    const wrapper = mountPage();
    const table = wrapper.findComponent(CubeTableStub);

    // 页面说明走 CubeTable 的 pageDescription；关闭通用说明入口，避免与自有权限说明弹窗重复
    expect(table.props('pageDescription')).toBe(roleMessages['zh-CN']['rolePage.subtitle']);
    expect(table.props('showPageHelp')).toBe(false);
    expect(wrapper.find('[data-testid="role-add"]').exists()).toBe(false);
    expect(wrapper.findAll('[data-testid="role-help"]')).toHaveLength(1);
    expect(wrapper.text()).not.toContain(roleMessages['zh-CN']['rolePage.title']);

    const dialog = wrapper.findComponent(RoleHelpDialogStub);
    expect(dialog.props('modelValue')).toBe(false);

    await wrapper.find('[data-testid="role-help"]').trigger('click');
    expect(dialog.props('modelValue')).toBe(true);
  });
});
