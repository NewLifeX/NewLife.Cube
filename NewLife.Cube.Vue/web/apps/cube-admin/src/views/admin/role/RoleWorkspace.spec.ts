import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import { makeFakeCtx } from '@newlifex/cube-vue/core/components/CubeTable/__tests__/fakeCtx';
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';
import RoleWorkspace from './components/RoleWorkspace.vue';
import { roleMessages } from './role.messages';
import type { RolePermissionNode } from './role.logic';

testI18n.global.mergeLocaleMessage('zh-CN', roleMessages['zh-CN']);

const h = vi.hoisted(() => ({ request: vi.fn() }));

vi.mock('@newlifex/cube-vue/core/utils/request', () => ({
  default: (...args: unknown[]) => h.request(...args),
  request: (...args: unknown[]) => h.request(...args),
}));

const dataScopeField: FieldMeta = {
  name: 'DataScope',
  displayName: '数据范围',
  typeName: 'Int32',
  dataSource: { '0': '全部数据', '1': '本部门及以下', '2': '本部门', '3': '仅本人', '4': '自定义' },
};

const createTimeField: FieldMeta = {
  name: 'dtStart',
  displayName: '更新时间',
  typeName: 'DateTime',
  kind: 'range',
  end: 'dtEnd',
  itemType: 'Date',
};

const treeByRole: Record<number, RolePermissionNode[]> = {
  1: [
    {
      id: 1,
      name: 'Dashboard',
      displayName: '工作台',
      flags: [
        { value: 1, name: '查看' },
        { value: 2, name: '新增' },
      ],
      granted: 1,
      children: [],
    },
    {
      id: 2,
      name: 'User',
      displayName: '用户管理',
      flags: [
        { value: 1, name: '查看' },
        { value: 4, name: '修改' },
      ],
      granted: 4,
      children: [
        {
          id: 21,
          name: 'UserList',
          displayName: '用户列表',
          flags: [{ value: 1, name: '查看' }],
          granted: 0,
        },
      ],
    },
  ],
  2: [
    {
      id: 1,
      name: 'Dashboard',
      displayName: '工作台',
      flags: [{ value: 1, name: '查看' }],
      granted: 0,
      children: [],
    },
  ],
};

const roleRows = [
  {
    id: 1,
    name: '系统管理员',
    remark: '拥有全部管理功能与数据范围',
    isSystem: true,
    enable: true,
    type: 1,
    dataScope: 0,
    permission: '1#3,2#4',
  },
  {
    id: 2,
    name: '普通用户',
    remark: '日常使用',
    isSystem: false,
    enable: true,
    type: 2,
    dataScope: 3,
    permission: '1#1',
  },
];

function makeCtx() {
  return makeFakeCtx({
    list: roleRows,
    total: 2,
    searchFields: [dataScopeField],
    setting: { enableAdd: true, enableSelect: true },
  });
}

async function mountWorkspace() {
  const ctx = makeCtx();
  const openCreate = vi.spyOn(ctx, 'openCreate');
  const openEdit = vi.spyOn(ctx, 'openEdit');
  const refresh = vi.spyOn(ctx, 'refresh');

  const wrapper = mount(RoleWorkspace, {
    props: { ctx },
    global: { plugins: [ElementPlus, testI18n] },
  });
  await flushPromises();
  await flushPromises();
  return { wrapper, ctx, openCreate, openEdit, refresh };
}

function savePayloadOf(): string | undefined {
  const call = h.request.mock.calls.find(([config]) =>
    String((config as { url?: string }).url).includes('SavePermission'),
  );
  return (call?.[0] as { data?: { permission?: string } } | undefined)?.data?.permission;
}

describe('RoleWorkspace 角色权限工作区', () => {
  beforeEach(() => {
    h.request.mockReset();
    h.request.mockImplementation(async (config: { url?: string; params?: { roleId?: number } }) => {
      if (String(config.url).includes('PermissionTree')) {
        return { code: 0, data: { restricted: false, tree: treeByRole[Number(config.params?.roleId)] ?? [] } };
      }
      if (String(config.url).includes('SavePermission')) return { code: 0, data: { success: true } };
      return { code: 0, data: [] };
    });
  });

  it('应加载当前角色的权限树并渲染矩阵与已选数量', async () => {
    const { wrapper } = await mountWorkspace();

    expect(wrapper.findAll('.role-item')).toHaveLength(2);
    expect(wrapper.find('.role-item.is-active').text()).toContain('系统管理员');
    expect(h.request).toHaveBeenCalledWith(
      expect.objectContaining({
        url: '/api/Admin/Role/PermissionTree',
        params: { roleId: 1 },
      }),
    );

    expect(wrapper.find('[data-testid="role-permission-matrix"]').exists()).toBe(true);
    const headers = wrapper.findAll('.perm-table th').map((th) => th.text());
    expect(headers).toContain('查看');
    expect(headers).toContain('新增');
    expect(headers).toContain('修改');
    expect(wrapper.findAll('.perm-table tbody tr')).toHaveLength(3);
    expect(wrapper.text()).toContain('已选功能权限 2 / 5');
    expect(wrapper.text()).toContain('用户列表');

    // 数据范围来自行数据，选中项为 0=全部数据
    expect(wrapper.find('.scope-option.is-active').text()).toBe('全部数据');
    expect(wrapper.find('[data-testid="role-permission-status"]').text()).toBe('已保存');
    expect(
      wrapper.find('[data-testid="role-save-permission"]').attributes('disabled'),
    ).toBeDefined();
  });

  it('新建角色只在左栏保留一个入口，点击打开新增弹窗', async () => {
    const { wrapper, openCreate } = await mountWorkspace();

    const addButtons = wrapper.findAll('[data-testid="role-add"]');
    expect(addButtons).toHaveLength(1);

    await addButtons[0].trigger('click');
    expect(openCreate).toHaveBeenCalledTimes(1);
  });

  it('勾选权限只改本地草稿，保存才向 SavePermission 提交真实权限串', async () => {
    const { wrapper, refresh } = await mountWorkspace();
    const boxes = wrapper.findAll('input[type="checkbox"]');
    expect(boxes).toHaveLength(5);

    // 给「工作台 · 新增」打勾
    await boxes[1].setValue(true);
    await flushPromises();

    expect(wrapper.find('[data-testid="role-permission-status"]').text()).toBe('有未保存的修改');
    expect(
      wrapper.find('[data-testid="role-save-permission"]').attributes('disabled'),
    ).toBeUndefined();
    expect(h.request.mock.calls.some(([config]) => String((config as { url?: string }).url).includes('SavePermission'))).toBe(false);

    await wrapper.find('[data-testid="role-save-permission"]').trigger('click');
    await flushPromises();

    expect(savePayloadOf()).toBe('1#3,2#4');
    expect(wrapper.find('[data-testid="role-permission-status"]').text()).toBe('已保存');
    expect(refresh).toHaveBeenCalled();
  });

  it('切换角色应加载该角色的权限树与数据范围', async () => {
    const { wrapper } = await mountWorkspace();

    await wrapper.findAll('.role-item')[1].trigger('click');
    await flushPromises();
    await flushPromises();

    expect(h.request).toHaveBeenCalledWith(
      expect.objectContaining({
        url: '/api/Admin/Role/PermissionTree',
        params: { roleId: 2 },
      }),
    );
    expect(wrapper.find('.role-item.is-active').text()).toContain('普通用户');
    expect(wrapper.text()).toContain('已选功能权限 0 / 1');
    expect(wrapper.find('.scope-option.is-active').text()).toBe('仅本人');
  });

  it('「恢复修改」应放弃未保存的勾选', async () => {
    const { wrapper } = await mountWorkspace();
    const boxes = wrapper.findAll('input[type="checkbox"]');
    await boxes[0].setValue(false);
    await flushPromises();
    expect(wrapper.find('[data-testid="role-permission-status"]').text()).toBe('有未保存的修改');

    await wrapper.findAll('.perm-foot-actions button').find((btn) => btn.text() === '恢复修改')!.trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-testid="role-permission-status"]').text()).toBe('已保存');
    expect((wrapper.findAll('input[type="checkbox"]')[0].element as HTMLInputElement).checked).toBe(true);
  });

  it('整组授权应只影响当前分支，并保留后端只读位的受限语义', async () => {
    h.request.mockImplementation(async (config: { url?: string }) => {
      if (String(config.url).includes('PermissionTree')) {
        return { code: 0, data: { restricted: true, tree: treeByRole[1] } };
      }
      return { code: 0, data: {} };
    });
    const { wrapper } = await mountWorkspace();

    // 受限模式：非查看位禁用
    const boxes = wrapper.findAll('input[type="checkbox"]');
    expect((boxes[1].element as HTMLInputElement).disabled).toBe(true);
    expect((boxes[0].element as HTMLInputElement).disabled).toBe(false);
    // 全局「全部权限」按钮禁用
    expect(
      wrapper.findAll('.perm-toolbar-buttons button').find((btn) => btn.text() === '全部权限')!.attributes('disabled'),
    ).toBeDefined();
  });

  it('收起态在侧栏固定显示关键字与单个日期区间，其他条件收进更多', async () => {
    const ctx = makeFakeCtx({
      list: roleRows,
      total: 2,
      searchFields: [dataScopeField, createTimeField],
      setting: { enableAdd: true, enableSelect: true },
    });
    const wrapper = mount(RoleWorkspace, {
      props: { ctx },
      global: { plugins: [ElementPlus, testI18n] },
    });
    await flushPromises();

    expect(wrapper.find('.role-search-wrap .cts-keyword').exists()).toBe(true);
    expect(wrapper.findAll('.cts-item')).toHaveLength(1);
    expect(wrapper.find('.cts-item').text()).toContain('更新时间');
    const picker = wrapper.findComponent({ name: 'ElDatePicker' });
    expect(picker.exists()).toBe(true);
    expect(picker.props('type')).toBe('daterange');
    expect(picker.props('valueFormat')).toBe('YYYY-MM-DD');
    expect(wrapper.find('[data-role="search-more"]').exists()).toBe(true);

    await wrapper.find('[data-role="search-more"]').trigger('click');
    expect(wrapper.findAll('.cts-item').length).toBeGreaterThan(1);
    expect(wrapper.text()).toContain('数据范围');
  });
});
