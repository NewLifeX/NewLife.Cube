/**
 * PageHome（Vue 工作台）组件测试
 *
 * 用 mock 的 API 驱动真实 useWorkbench + useWorkbenchPage，验证：
 *   1. 设计稿默认节奏：主监控 / 系统信息 / 最近登录 / 个人概览 / 快捷入口；
 *   2. KPI、内容卡、快捷入口、个人信息、系统信息渲染的是后端真实数据；
 *   3. KPI 点击按后端 url 跳转；
 *   4. 布局编辑：拖动排序、隐藏、恢复、保存、恢复默认；
 *   5. 监控卡手动刷新与在线用户切换；
 *   6. 加载失败展示错误态并可重试，空数据展示空状态，加载中展示骨架屏。
 *
 * 运行：pnpm test:unit core/__tests__/PageHome.spec.ts
 */
import '../components/CubeTable/__tests__/domShims';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { flushPromises, mount } from '@vue/test-utils';
import { nextTick } from 'vue';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter } from 'vue-router';
import PageHome from '../pages/PageHome.vue';
import { testI18n } from './helpers/i18n';
import { FOCUS_OVERVIEW_IDS, useFocusMode } from '../composables/useFocusMode';

/** jsdom 会缓存 getComputedStyle；沿父链检查 v-show 写入的内联 display。 */
function isShown(target: { element: Element }): boolean {
  let current: Element | null = target.element;
  while (current) {
    if (current instanceof HTMLElement && current.style.display === 'none') return false;
    current = current.parentElement;
  }
  return true;
}

const h = vi.hoisted(() => ({
  getAction: vi.fn(),
  postAction: vi.fn(),
}));

vi.mock('../composables/useCubeApi', () => ({
  usePageApi: () => ({ getAction: h.getAction, postAction: h.postAction }),
}));

const dashboardData = {
  user: { name: 'admin', displayName: '管理员', roles: ['Administrators'] },
  kpis: [
    { name: 'UserCount', label: '用户总数', value: '12', trend: '注册用户', color: 'blue', url: '/Admin/User' },
    { name: 'OnlineCount', label: '在线用户', value: '3', trend: '当前在线', color: 'cyan', url: '' },
  ],
  widgets: [
    {
      name: 'Profile',
      title: '个人信息',
      icon: 'fa-user-circle',
      cols: 4,
      category: '个人',
      widgetType: 'Content',
      data: {
        name: 'admin',
        displayName: '管理员',
        roleNames: 'Administrators,运营',
        online: true,
        logins: 12,
        lastLogin: '2026-10-20 06:00:00',
        lastLoginIP: '127.0.0.1',
        registerTime: '2025-01-01 08:00:00',
      },
    },
    {
      name: 'QuickLink',
      title: '快捷入口',
      icon: 'fa-th-large',
      cols: 4,
      category: '通用',
      widgetType: 'Content',
      data: { links: [{ name: '用户管理', url: '/Admin/User', icon: 'fa-users' }] },
    },
    {
      name: 'Monitor',
      title: '性能监控',
      icon: 'fa-line-chart',
      cols: 8,
      category: '系统',
      widgetType: 'Chart',
      data: null,
    },
    {
      name: 'SysInfo',
      title: '系统信息',
      icon: 'fa-server',
      cols: 4,
      category: '系统',
      widgetType: 'Kv',
      data: {
        操作系统: 'Windows 11',
        更多信息: '<a href="/Admin/Index/Main">查看完整服务器信息 »</a>',
      },
    },
    {
      name: 'LoginLog',
      title: '登录与在线',
      icon: 'fa-users',
      cols: 4,
      category: '系统',
      widgetType: 'Content',
      data: {
        logins: [{ createTime: '2026-10-20 05:00:00', userName: 'admin', action: '登录', createIP: '127.0.0.1' }],
        onlines: [{ name: 'admin', createTime: '2026-10-20 05:00:00', oAuthProvider: '本地' }],
      },
    },
  ],
  quickLinks: [{ name: '用户管理', url: '/Admin/User' }],
  profile: { displayName: '管理员', roleNames: 'Administrators', logins: 12, online: true },
  sysInfo: { 操作系统: 'Windows 11' },
};

/** 设计稿默认顺序：主监控 + 系统信息一行，最近登录 + 个人概览 + 快捷入口一行 */
const DESIGN_ORDER = ['Monitor', 'SysInfo', 'LoginLog', 'Profile', 'QuickLink'];

async function createTestRouter() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', name: 'home', component: { template: '<div />' } },
      { path: '/Admin/User', name: 'user', component: { template: '<div />' } },
      { path: '/Admin/Log', name: 'log', component: { template: '<div />' } },
      { path: '/Admin/Index/Main', name: 'main', component: { template: '<div />' } },
      { path: '/profile', name: 'profile', component: { template: '<div />' } },
    ],
  });
  await router.push('/');
  await router.isReady();
  return router;
}

async function mountHome() {
  const router = await createTestRouter();
  const wrapper = mount(PageHome, { global: { plugins: [ElementPlus, testI18n, router] } });
  await flushPromises();
  return { wrapper, router };
}

function widgetNames(wrapper: Awaited<ReturnType<typeof mountHome>>['wrapper']): (string | undefined)[] {
  return wrapper.findAll('[data-cy="workbench-widget"]').map((card) => card.attributes('data-widget'));
}

describe('PageHome — 工作台真实数据渲染', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    h.postAction.mockResolvedValue({ code: 0, message: '', data: 'ok' });
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') return Promise.resolve({ code: 0, message: '', data: dashboardData });
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
  });

  it('渲染欢迎横幅、KPI 与全部内容卡，并按设计稿节奏排布', async () => {
    const { wrapper } = await mountHome();

    expect(widgetNames(wrapper)).toEqual(DESIGN_ORDER);

    const profileCard = wrapper.find('[data-widget="Profile"]');
    expect(profileCard.attributes('style') ?? '').toContain('--wb-span: 4');
    expect(profileCard.attributes('style') ?? '').not.toContain('grid-column');
    expect(wrapper.find('[data-widget="Monitor"]').attributes('style') ?? '').toContain('--wb-span: 8');

    expect(wrapper.find('[data-cy="workbench-banner"]').text()).toContain('管理员');
    expect(wrapper.find('[data-cy="workbench-banner"]').text()).not.toContain('Administrators');
    expect(wrapper.find('[data-cy="workbench-banner"]').find('[data-cy="profile-presence"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="workbench-banner"]').find('.wb-hero-date').exists()).toBe(true);

    expect(wrapper.find('[data-cy="profile-roles"]').text()).toBe('Administrators / 运营');
    expect(wrapper.find('[data-cy="profile-presence"]').classes()).toContain('is-online');
    expect(wrapper.find('[data-cy="profile-presence"]').text()).toContain('在线');
    expect(wrapper.find('a.wb-profile-action').attributes('href')).toBe('/profile');

    const userCount = wrapper.find('[data-cy="workbench-kpi-UserCount"]');
    expect(userCount.text()).toContain('12');
    expect(userCount.text()).toContain('用户总数');
    expect(userCount.text()).toContain('注册用户');
    expect(userCount.classes()).toContain('wb-tone-blue');
    expect(wrapper.find('[data-cy="workbench-kpi-OnlineCount"]').classes()).toContain('wb-tone-cyan');
    expect(wrapper.find('[data-cy="workbench-kpi-OnlineCount"]').find('.wb-live-dot').exists()).toBe(true);

    expect(wrapper.findAll('[data-cy="workbench-widget"]')).toHaveLength(5);
    expect(wrapper.find('[data-cy="workbench-monitor"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-monitor"] svg').exists()).toBe(true);
    expect(wrapper.findAll('[data-cy="workbench-monitor"] path.wb-chart-line')).toHaveLength(2);
    expect(wrapper.findAll('[data-cy="workbench-monitor"] path.wb-chart-area')).toHaveLength(2);
    expect(wrapper.find('[data-cy="workbench-monitor"]').text()).toContain('100%');
    expect(wrapper.find('[data-cy="workbench-monitor"]').text()).toContain('10:00:00');

    expect(wrapper.text()).toContain('用户管理');
    expect(wrapper.text()).toContain('上次登录');
    expect(wrapper.text()).toContain('2026-10-20 06:00:00');
    expect(wrapper.text()).toContain('Windows 11');
    expect(wrapper.find('a[href="/Admin/Index/Main"]').text()).toBe('查看完整服务器信息 »');

    wrapper.unmount();
  });

  it('不渲染已废弃的独立 AI 诊断入口，诊断统一由 AI 助手承接', async () => {
    const { wrapper } = await mountHome();
    const banner = wrapper.find('[data-cy="workbench-banner"]');

    expect(banner.find('[data-cy="workbench-ai-diagnose"]').exists()).toBe(false);
    expect(banner.findAll('button').map((button) => button.text())).not.toContain('AI 诊断');
    expect(banner.text()).not.toMatch(/AI\s*诊断/);

    wrapper.unmount();
  });

  it('个人信息卡把角色放在展示名下，离线状态在右侧 当部件 roleNames 为空且 online 为 false', async () => {
    const widgets = dashboardData.widgets.map((widget) => {
      if (widget.name !== 'Profile') return widget;
      return {
        ...widget,
        data: { ...(widget.data as object), roleNames: '', online: false },
      };
    });
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') {
        return Promise.resolve({
          code: 0,
          message: '',
          data: { ...dashboardData, widgets },
        });
      }
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
    const { wrapper } = await mountHome();

    expect(wrapper.find('[data-cy="profile-roles"]').text()).toBe('Administrators');
    const presence = wrapper.find('[data-cy="profile-presence"]');
    expect(presence.classes()).toContain('is-offline');
    expect(presence.classes()).not.toContain('is-online');
    expect(presence.text()).toContain('离线');
    expect(wrapper.find('[data-cy="workbench-banner"]').text()).not.toContain('离线');

    wrapper.unmount();
  });

  it('按 KPI 的 url 跳转 当点击指标卡', async () => {
    const { wrapper, router } = await mountHome();

    await wrapper.find('[data-cy="workbench-kpi-UserCount"]').trigger('click');
    await flushPromises();

    expect(router.currentRoute.value.path).toBe('/Admin/User');

    wrapper.unmount();
  });

  it('快捷入口把历史 ~/ 前缀规范化为站内路由', async () => {
    const widgets = dashboardData.widgets.map((widget) =>
      widget.name === 'QuickLink'
        ? { ...widget, data: { links: [{ name: '审计日志', url: '~/Admin/Log', icon: 'fa-history' }] } }
        : widget,
    );
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') {
        return Promise.resolve({
          code: 0,
          message: '',
          data: { ...dashboardData, widgets },
        });
      }
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
    const { wrapper } = await mountHome();

    const link = wrapper.find('[data-widget="QuickLink"] a.wb-quick-link');
    expect(link.text()).toContain('审计日志');
    expect(link.attributes('href')).toBe('/Admin/Log');

    wrapper.unmount();
  });

  it('展示错误态并可重试 当 Dashboard 返回业务错误', async () => {
    h.getAction.mockResolvedValue({ code: 500, message: '数据库不可用', data: null });
    const { wrapper } = await mountHome();

    expect(wrapper.text()).toContain('工作台加载失败');
    expect(wrapper.text()).toContain('数据库不可用');

    h.getAction.mockResolvedValue({ code: 0, message: '', data: dashboardData });
    await wrapper.find('button').trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-cy="workbench-banner"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('展示空状态 当后端返回空工作台', async () => {
    h.getAction.mockResolvedValue({ code: 0, message: '', data: { kpis: [], widgets: [] } });
    const { wrapper } = await mountHome();

    expect(wrapper.text()).toContain('暂无工作台数据');

    wrapper.unmount();
  });

  it('首次加载展示骨架屏 当 Dashboard 尚未返回', async () => {
    let resolveDashboard: (value: unknown) => void = () => {};
    h.getAction.mockImplementationOnce(
      () =>
        new Promise((resolve) => {
          resolveDashboard = resolve;
        }),
    );
    const router = await createTestRouter();
    const wrapper = mount(PageHome, { global: { plugins: [ElementPlus, testI18n, router] } });
    await nextTick();

    expect(wrapper.find('.wb-skeleton').exists()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-banner"]').exists()).toBe(false);

    resolveDashboard({ code: 0, message: '', data: dashboardData });
    await flushPromises();

    expect(wrapper.find('.wb-skeleton').exists()).toBe(false);
    expect(wrapper.find('[data-cy="workbench-banner"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('在线用户与最近登录可切换查看 当点击登录卡页签', async () => {
    const { wrapper } = await mountHome();

    const loginsTab = wrapper.find('[data-cy="workbench-tab-logins"]');
    const onlinesTab = wrapper.find('[data-cy="workbench-tab-onlines"]');
    expect(loginsTab.classes()).toContain('is-active');
    expect(wrapper.text()).toContain('登录 · 127.0.0.1');

    await onlinesTab.trigger('click');

    expect(onlinesTab.classes()).toContain('is-active');
    expect(loginsTab.classes()).not.toContain('is-active');
    expect(wrapper.text()).toContain('本地');

    wrapper.unmount();
  });

  it('点击监控卡刷新会再拉取一次 MonitorData', async () => {
    const { wrapper } = await mountHome();
    const before = h.getAction.mock.calls.filter(([action]) => action === 'MonitorData').length;

    await wrapper.find('[data-cy="workbench-monitor"] button').trigger('click');
    await flushPromises();

    const after = h.getAction.mock.calls.filter(([action]) => action === 'MonitorData').length;
    expect(after).toBe(before + 1);

    wrapper.unmount();
  });
});

describe('PageHome — 卡片布局编辑', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    h.postAction.mockResolvedValue({ code: 0, message: '', data: 'ok' });
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') return Promise.resolve({ code: 0, message: '', data: dashboardData });
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
  });

  it('进入编辑态后可隐藏与恢复卡片', async () => {
    const { wrapper } = await mountHome();
    expect(wrapper.find('[data-cy="workbench-hidden"]').exists()).toBe(false);

    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');

    expect(wrapper.find('[data-cy="workbench-layout-hint"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-hidden"]').exists()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-hidden"]').text()).toContain('没有被隐藏的卡片');

    await wrapper.find('[data-widget="QuickLink"] .wb-card-hide').trigger('click');

    expect(wrapper.find('[data-widget="QuickLink"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="workbench-hidden"]').text()).toContain('快捷入口');

    await wrapper.find('[data-cy="workbench-hidden"] button').trigger('click');

    expect(wrapper.find('[data-widget="QuickLink"]').exists()).toBe(true);
    expect(widgetNames(wrapper).at(-1)).toBe('QuickLink');
    expect(wrapper.find('[data-cy="workbench-layout-save"]').attributes('disabled')).toBeUndefined();

    wrapper.unmount();
  });

  it('拖动卡片可调整顺序并标记未保存', async () => {
    const { wrapper } = await mountHome();
    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');

    await wrapper.find('[data-widget="QuickLink"]').trigger('dragstart');
    await wrapper.find('[data-widget="Monitor"]').trigger('drop');

    expect(widgetNames(wrapper)[0]).toBe('QuickLink');
    expect(widgetNames(wrapper)).toHaveLength(5);
    expect(wrapper.find('[data-cy="workbench-layout-save"]').attributes('disabled')).toBeUndefined();

    wrapper.unmount();
  });

  it('保存布局会提交可见顺序与隐藏标记', async () => {
    const { wrapper } = await mountHome();
    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');
    await wrapper.find('[data-widget="QuickLink"] .wb-card-hide').trigger('click');

    await wrapper.find('[data-cy="workbench-layout-save"]').trigger('click');
    await flushPromises();

    expect(h.postAction).toHaveBeenCalledTimes(1);
    const [action, payload] = h.postAction.mock.calls[0] as [string, Record<string, { sort: number; hide: boolean }>];
    expect(action).toBe('SaveWidgetLayout');
    expect(payload.QuickLink).toMatchObject({ hide: true });
    expect(payload.Monitor).toMatchObject({ hide: false });
    expect(payload.Profile).toMatchObject({ hide: false });
    expect(payload.QuickLink.sort).toBeGreaterThan(payload.Monitor.sort);
    expect(wrapper.find('[data-cy="workbench-layout-save"]').attributes('disabled')).toBeDefined();

    wrapper.unmount();
  });

  it('保存失败时保留未保存状态', async () => {
    h.postAction.mockResolvedValue({ code: 500, message: '保存失败', data: null });
    const { wrapper } = await mountHome();
    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');
    await wrapper.find('[data-widget="QuickLink"] .wb-card-hide').trigger('click');

    await wrapper.find('[data-cy="workbench-layout-save"]').trigger('click');
    await flushPromises();

    expect(wrapper.find('[data-cy="workbench-layout-save"]').attributes('disabled')).toBeUndefined();
    expect(wrapper.find('[data-widget="QuickLink"]').exists()).toBe(false);

    wrapper.unmount();
  });

  it('恢复默认布局会调用接口并回到设计稿顺序', async () => {
    const { wrapper } = await mountHome();
    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');
    await wrapper.find('[data-widget="QuickLink"] .wb-card-hide').trigger('click');
    await wrapper.find('[data-cy="workbench-layout-reset"]').trigger('click');
    await flushPromises();

    expect(h.postAction).toHaveBeenCalledWith('ResetWidgetLayout');
    expect(widgetNames(wrapper)).toEqual(DESIGN_ORDER);
    expect(wrapper.find('[data-cy="workbench-hidden"]').text()).toContain('没有被隐藏的卡片');

    wrapper.unmount();
  });
});

describe('PageHome — 专注操作模式', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    sessionStorage.clear();
    useFocusMode().setActive(false);
    sessionStorage.clear();
    h.postAction.mockResolvedValue({ code: 0, message: '', data: 'ok' });
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') return Promise.resolve({ code: 0, message: '', data: dashboardData });
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
  });

  afterEach(() => {
    sessionStorage.clear();
    useFocusMode().setActive(false);
    sessionStorage.clear();
  });

  it('默认舒展：欢迎文案、KPI 与专注入口均可见', async () => {
    const { wrapper } = await mountHome();
    const toggle = wrapper.find('[data-cy="workbench-focus-toggle"]');

    expect(toggle.element.tagName).toBe('BUTTON');
    expect(toggle.attributes('type')).toBe('button');
    expect(toggle.text()).toBe('收起概览');
    expect(toggle.attributes('aria-expanded')).toBe('true');
    expect(toggle.attributes('title')).toBe('专注操作：收起非操作内容，留出更多操作空间');

    const controls = (toggle.attributes('aria-controls') ?? '').split(/\s+/);
    expect(controls).toEqual([FOCUS_OVERVIEW_IDS.workbenchHero, FOCUS_OVERVIEW_IDS.workbenchKpis]);
    for (const id of controls) {
      expect(wrapper.find(`#${id}`).exists(), id).toBe(true);
    }
    expect(wrapper.find('.wb-hero-copy').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-kpis"]').isVisible()).toBe(true);
    expect(isShown(wrapper.find('[data-cy="workbench-kpi-links"]'))).toBe(false);
    expect(wrapper.find('[data-cy="workbench-banner"]').text()).toContain('管理员');
    expect(sessionStorage.getItem('cube-focus-mode')).toBeNull();

    wrapper.unmount();
  });

  it('点击收起概览：欢迎文案与 KPI 不占位，操作入口和全部工作台部件仍可用', async () => {
    const { wrapper } = await mountHome();

    await wrapper.find('[data-cy="workbench-focus-toggle"]').trigger('click');

    const toggle = wrapper.find('[data-cy="workbench-focus-toggle"]');
    expect(toggle.text()).toBe('展开概览');
    expect(toggle.attributes('aria-expanded')).toBe('false');
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('1');

    expect(wrapper.find('.wb-hero-copy').isVisible()).toBe(false);
    expect(wrapper.find('.wb-hero-scene').isVisible()).toBe(false);
    expect(isShown(wrapper.find('[data-cy="workbench-kpis"]'))).toBe(false);
    expect(isShown(wrapper.find('[data-cy="workbench-kpi-OnlineCount"]'))).toBe(false);
    const compactLink = wrapper.find('[data-cy="workbench-kpi-link-UserCount"]');
    expect(compactLink.exists()).toBe(true);
    expect(isShown(compactLink)).toBe(true);
    expect(compactLink.element.tagName).toBe('BUTTON');
    expect(compactLink.attributes('type')).toBe('button');
    expect(compactLink.text()).toContain('用户总数');
    expect(compactLink.text()).toContain('12');
    expect(wrapper.find('[data-cy="workbench-kpi-link-OnlineCount"]').exists()).toBe(false);
    expect(wrapper.find('[data-cy="workbench-banner"]').classes()).toContain('wb-hero--focus');
    expect(wrapper.find('[data-cy="workbench"]').classes()).toContain('workbench--focus');

    // 操作入口仍可访问，欢迎区的布局编辑 / 刷新没有随展示内容一起消失
    expect(toggle.isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-layout-toggle"]').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-refresh"]').isVisible()).toBe(true);

    // 全部工作台部件与内部操作仍在
    expect(widgetNames(wrapper)).toEqual(DESIGN_ORDER);
    expect(wrapper.find('[data-cy="workbench-monitor"]').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-monitor"] button').isVisible()).toBe(true);
    expect(wrapper.find('[data-widget="QuickLink"] a.wb-quick-link').isVisible()).toBe(true);

    // 进入布局编辑后，保存 / 恢复 / 隐藏卡片入口仍然可达
    await wrapper.find('[data-cy="workbench-layout-toggle"]').trigger('click');
    expect(wrapper.find('[data-cy="workbench-layout-save"]').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-layout-reset"]').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-hidden"]').isVisible()).toBe(true);

    wrapper.unmount();
  });

  it('再次点击恢复舒展态，并写回会话记忆', async () => {
    const { wrapper } = await mountHome();
    const toggle = () => wrapper.find('[data-cy="workbench-focus-toggle"]');

    await toggle().trigger('click');
    await toggle().trigger('click');

    expect(toggle().text()).toBe('收起概览');
    expect(toggle().attributes('aria-expanded')).toBe('true');
    expect(wrapper.find('.wb-hero-copy').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-kpis"]').isVisible()).toBe(true);
    expect(wrapper.find('[data-cy="workbench-banner"]').classes()).not.toContain('wb-hero--focus');
    expect(sessionStorage.getItem('cube-focus-mode')).toBe('0');

    wrapper.unmount();
  });

  it('可跳转 KPI 紧凑入口沿用 openKpi：点击、Enter 与 Space 都可跳转', async () => {
    const { wrapper, router } = await mountHome();
    await wrapper.find('[data-cy="workbench-focus-toggle"]').trigger('click');
    const link = () => wrapper.find('[data-cy="workbench-kpi-link-UserCount"]');

    await link().trigger('click');
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/Admin/User');

    await router.push('/');
    await flushPromises();
    await link().trigger('keydown', { key: 'Enter' });
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/Admin/User');

    await router.push('/');
    await flushPromises();
    await link().trigger('keydown', { key: ' ' });
    await flushPromises();
    expect(router.currentRoute.value.path).toBe('/Admin/User');

    wrapper.unmount();
  });

  it('全部 KPI 都可跳转时 aria-controls 不包含 workbench-kpis，紧凑入口显示全部可点击 KPI', async () => {
    const kpis = dashboardData.kpis.map((kpi) => ({ ...kpi, url: '/Admin/User' }));
    h.getAction.mockImplementation((action: string) => {
      if (action === 'Dashboard') {
        return Promise.resolve({ code: 0, message: '', data: { ...dashboardData, kpis } });
      }
      return Promise.resolve({
        code: 0,
        message: '',
        data: { xs: ['10:00:00'], series: [[10], [20]], memUsed: 512, memTotal: 1024 },
      });
    });
    const { wrapper } = await mountHome();
    const toggle = wrapper.find('[data-cy="workbench-focus-toggle"]');

    expect((toggle.attributes('aria-controls') ?? '').split(/\s+/)).toEqual([FOCUS_OVERVIEW_IDS.workbenchHero]);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.workbenchHero}`).exists()).toBe(true);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.workbenchKpis}`).exists()).toBe(true);

    await toggle.trigger('click');
    expect(isShown(wrapper.find('[data-cy="workbench-kpis"]'))).toBe(false);
    const links = wrapper.findAll('[data-cy^="workbench-kpi-link-"]');
    expect(links).toHaveLength(2);
    for (const link of links) {
      expect(isShown(link)).toBe(true);
      expect(link.element.tagName).toBe('BUTTON');
    }
    expect(wrapper.find('[data-cy="workbench-kpi-link-OnlineCount"]').exists()).toBe(true);

    wrapper.unmount();
  });

  it('没有 KPI 时 aria-controls 不引用不存在的 workbench-kpis', async () => {
    h.getAction.mockResolvedValue({ code: 0, message: '', data: { kpis: [], widgets: [] } });
    const { wrapper } = await mountHome();
    const toggle = wrapper.find('[data-cy="workbench-focus-toggle"]');

    expect((toggle.attributes('aria-controls') ?? '').split(/\s+/)).toEqual([FOCUS_OVERVIEW_IDS.workbenchHero]);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.workbenchHero}`).exists()).toBe(true);
    expect(wrapper.find(`#${FOCUS_OVERVIEW_IDS.workbenchKpis}`).exists()).toBe(false);
    expect(wrapper.find('[data-cy="workbench-kpi-links"]').exists()).toBe(false);

    wrapper.unmount();
  });
});
