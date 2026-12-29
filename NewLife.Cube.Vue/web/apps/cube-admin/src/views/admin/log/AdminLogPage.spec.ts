import '@newlifex/cube-vue/core/components/CubeTable/__tests__/domShims';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { nextTick } from 'vue';
import { flushPromises, mount } from '@vue/test-utils';
import ElementPlus from 'element-plus';
import { createMemoryHistory, createRouter, type Router } from 'vue-router';
import { testI18n } from '@newlifex/cube-vue/core/__tests__/helpers/i18n';
import { LIST_OVERVIEW_STORAGE_PREFIX } from '@newlifex/cube-vue/core/composables/useListOverview';
import AdminLogPage from './index.vue';
import { auditLogMessages } from './auditLog.messages';
import { AUDIT_OVERVIEW_KEY } from './useAuditLogPage';

for (const locale of ['zh-CN', 'zh-TW', 'en-US'] as const) {
  testI18n.global.mergeLocaleMessage(locale, auditLogMessages[locale]);
}

const h = vi.hoisted(() => ({ request: vi.fn() }));

vi.mock('@newlifex/cube-vue/core/utils/request', () => ({
  default: (...args: unknown[]) => h.request(...args),
  request: (...args: unknown[]) => h.request(...args),
}));

interface MockRow {
  id: string;
  category: string;
  action: string;
  success: boolean;
  remark: string;
  traceId: string;
  userName: string;
  createIP: string;
  createAddress: string;
  createTime: string;
}

const ROWS: MockRow[] = [
  {
    id: 'row-1',
    category: '用户',
    action: '修改',
    success: true,
    remark: 'Id=1,登录次数=5045 -> 5046,最后登录=2026-12-28 21:56:26 -> 2026-12-28 21:56:46',
    traceId: 'trace/abc',
    userName: '管理员',
    createIP: '127.0.0.1',
    createAddress: '环回地址',
    createTime: '2026-12-28 21:56:46',
  },
  {
    id: 'row-2',
    category: '用户',
    action: '密码登录',
    success: true,
    remark: '用户：admin',
    traceId: 'trace-login',
    userName: '管理员',
    createIP: '::1',
    createAddress: '环回地址',
    createTime: '2026-12-28 21:56:26',
  },
  {
    id: 'row-3',
    category: '访问',
    action: '拒绝',
    success: false,
    remark: '用户管理员访问资源[Cube/Index]需要查看权限。',
    traceId: '',
    userName: '管理员',
    createIP: '127.0.0.1',
    createAddress: '环回地址',
    createTime: '2026-12-26 23:55:17',
  },
  {
    id: 'row-4',
    category: '文件',
    action: '上传',
    success: true,
    remark: '多行备注\n<b>原文应保持为文本</b>',
    traceId: 'trace-upload',
    userName: '测试员',
    createIP: '10.0.0.8',
    createAddress: '内网地址',
    createTime: '2026-12-26 20:00:00',
  },
];

const META = {
  search: [
    { name: 'Category', dataSource: { 用户: '用户 (3)', 访问: '访问 (1)', 文件: '文件 (1)' } },
    {
      name: 'Action',
      dataSource: {
        修改: '修改 (1)',
        密码登录: '密码登录 (1)',
        拒绝: '拒绝 (1)',
        上传: '上传 (1)',
      },
    },
  ],
  list: [{ name: 'TraceId', url: 'http://trace.e2e.invalid/trace?id={TraceId}' }],
};

const calls: Array<{ url: string; params: Record<string, unknown> }> = [];
let failNextList = false;
let listTotal = 42;
let holdList = false;
let releaseList: (() => void) | null = null;
const overviewKey = `${LIST_OVERVIEW_STORAGE_PREFIX}${AUDIT_OVERVIEW_KEY}`;

function installRequests(): void {
  h.request.mockImplementation(
    async (config: { url?: string; method?: string; params?: Record<string, unknown> }) => {
      const url = String(config.url ?? '');
      if (url === '/api/Admin/Log/meta') return { code: 0, data: META };
      if (url === '/api/Admin/Log/stats/overview') {
        return {
          code: 0,
          data: {
            total: { value: '1,744' },
            users: { value: '568' },
            fail: { value: '880' },
            rate: { value: '49.5%' },
          },
        };
      }
      if (url === '/api/Admin/Log/chart/trend') {
        return {
          code: 0,
          data: {
            xAxis: { data: ['12-27', '12-28'] },
            series: [{ data: [10, 20] }, { data: [1, 0] }],
          },
        };
      }
      if (url === '/api/Admin/Log') {
        const params = config.params ?? {};
        calls.push({ url, params });
        if (holdList) {
          await new Promise<void>((resolve) => {
            releaseList = resolve;
          });
        }
        if (failNextList) {
          failNextList = false;
          throw new Error('网络异常');
        }
        const pageIndex = Number(params.pageIndex ?? 1);
        const narrowed = Object.keys(params).some((key) =>
          ['Q', 'category', 'action', 'success', 'userId', 'dtStart', 'dtEnd'].includes(key),
        );
        let matched = ROWS.filter((row) => {
          if (params.success === 'false' && row.success) return false;
          if (params.success === 'true' && !row.success) return false;
          if (params.category && row.category !== params.category) return false;
          if (params.action && row.action !== params.action) return false;
          if (
            params.Q &&
            !JSON.stringify(row).toLowerCase().includes(String(params.Q).toLowerCase())
          )
            return false;
          return true;
        });
        let data: MockRow[];
        if (narrowed) {
          data = matched;
        } else {
          matched = ROWS;
          data = pageIndex === 2 ? ROWS.slice(2, 4) : ROWS.slice(0, 2);
        }
        return {
          code: 0,
          page: {
            pageIndex,
            pageSize: Number(params.pageSize ?? 20),
            totalCount: narrowed ? matched.length : listTotal,
          },
          data,
        };
      }
      return { code: 0, data: null };
    },
  );
}

async function settle(): Promise<void> {
  await flushPromises();
  await nextTick();
  await flushPromises();
  await nextTick();
}

async function mountPage(
  path = '/Admin/Log',
): Promise<{ wrapper: ReturnType<typeof mount>; router: Router }> {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/Admin/Log', component: { template: '<div />' } }],
  });
  await router.push(path);
  await router.isReady();
  const wrapper = mount(AdminLogPage, {
    global: { plugins: [ElementPlus, testI18n, router] },
    attachTo: document.body,
  });
  await settle();
  return { wrapper, router };
}

function isShown(element: Element | null): boolean {
  let current: Element | null = element;
  while (current) {
    if (current instanceof HTMLElement && current.style.display === 'none') return false;
    current = current.parentElement;
  }
  return Boolean(element);
}

function overviewToggle(wrapper: ReturnType<typeof mount>, state: 'expanded' | 'collapsed') {
  return wrapper.find(`[data-role="overview-toggle"][data-overview-state="${state}"]`);
}

describe('审计日志专用页面', () => {
  beforeEach(() => {
    window.localStorage.clear();
    calls.length = 0;
    failNextList = false;
    listTotal = 42;
    holdList = false;
    releaseList = null;
    h.request.mockReset();
    installRequests();
  });

  it('首屏无可见大标题，账本工具栏承载只读与刷新，账本总数只在分页处出现一次', async () => {
    listTotal = 1234;
    const { wrapper } = await mountPage();

    const header = wrapper.find('[data-testid="audit-header"]');
    expect(header.exists()).toBe(true);
    expect(header.find('h1.audit-header__sr').text()).toBe('审计日志');
    expect(header.find('.audit-header__kicker').exists()).toBe(false);
    expect(header.find('.audit-header__subtitle').exists()).toBe(false);
    expect(header.find('[data-testid="audit-readonly"]').exists()).toBe(false);
    expect(header.find('[data-testid="audit-refresh"]').exists()).toBe(false);

    const toolbar = wrapper.find('.audit-ledger__head');
    const readonly = toolbar.find('[data-testid="audit-readonly"]');
    expect(readonly.exists()).toBe(true);
    expect(readonly.text()).toContain('只读留痕');
    expect(readonly.attributes('tabindex')).toBe('0');
    expect(readonly.attributes('role')).toBe('note');
    expect(readonly.attributes('aria-label')).toContain('不能删除');
    expect(readonly.attributes('title')).toContain('不能删除');
    (readonly.element as HTMLElement).focus();
    expect(document.activeElement).toBe(readonly.element);
    const refresh = toolbar.find('[data-testid="audit-refresh"]');
    expect(refresh.exists()).toBe(true);
    expect(refresh.text()).toContain('刷新');
    const help = toolbar.find('[data-role="page-help"]');
    expect(help.exists()).toBe(true);
    expect(help.attributes('aria-label')).toContain('页面说明');

    expect(wrapper.find('[data-testid="audit-stat-total"]').text()).toContain('1,744');
    expect(wrapper.find('[data-testid="audit-stat-failed"]').text()).toContain('880');
    expect(wrapper.find('[data-testid="audit-stat-rate"]').text()).toContain('49.5%');
    expect(wrapper.find('.audit-ledger__total').exists()).toBe(false);
    const total = wrapper.find('[data-testid="audit-total"]');
    expect(total.text()).toContain('共 1,234 条');
    expect(total.find('strong').text()).toBe('1,234');
    expect(wrapper.text().match(/共 1,234 条/g)).toHaveLength(1);
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);

    const detail = wrapper.find('[data-testid="audit-detail"]');
    expect(detail.find('.audit-detail__title').text()).toBe('修改');
    expect(wrapper.find('.audit-row.is-active').attributes('data-log-id')).toBe('row-1');
    expect(detail.findAll('.change-item.is-changed')).toHaveLength(2);
    expect(detail.find('.change-item__diff').text()).toContain('5045');
    expect(detail.find('.change-item__diff').text()).toContain('5046');
    expect(detail.find('.detail-trace-link').attributes('href')).toBe(
      'http://trace.e2e.invalid/trace?id=trace%2Fabc',
    );

    const raw = detail.find('.raw-record');
    expect(raw.attributes('open')).toBeUndefined();
    await raw.find('summary').trigger('click');
    expect(detail.find('.raw-record__body').element.textContent).toBe(ROWS[0].remark);
    wrapper.unmount();
  });

  it('概览默认展开，收起后整块不占高度且只在工具栏保留展开按钮，焦点随状态移动并记住选择', async () => {
    const { wrapper } = await mountPage();
    const collapse = overviewToggle(wrapper, 'expanded');
    expect(collapse.exists()).toBe(true);
    expect(collapse.attributes('aria-expanded')).toBe('true');
    expect(collapse.text()).toContain('收起概览');
    expect(collapse.attributes('aria-controls')).toBe('audit-overview-panel');
    expect(wrapper.find('#audit-overview-panel').exists()).toBe(true);
    expect(wrapper.find('[data-testid="audit-overview-summary"]').exists()).toBe(false);
    expect(isShown(wrapper.find('[data-testid="audit-overview"]').element)).toBe(true);
    expect(wrapper.find('[data-testid="audit-stat-total"]').isVisible()).toBe(true);

    await wrapper.find('[data-log-id="row-2"]').trigger('click');
    await settle();
    const callsBeforeFold = calls.length;

    await collapse.trigger('click');
    await settle();

    const expand = overviewToggle(wrapper, 'collapsed');
    expect(expand.exists()).toBe(true);
    expect(expand.attributes('aria-expanded')).toBe('false');
    expect(expand.text()).toContain('展开概览');
    expect(expand.attributes('aria-controls')).toBe('audit-overview-panel');
    expect(wrapper.find('#audit-overview-panel').exists()).toBe(true);
    expect(isShown(expand.element)).toBe(true);
    expect(isShown(wrapper.find('[data-testid="audit-overview"]').element)).toBe(false);
    expect(isShown(wrapper.find('[data-testid="audit-stat-total"]').element)).toBe(false);
    expect(wrapper.find('[data-testid="audit-overview-summary"]').exists()).toBe(false);
    expect(document.activeElement).toBe(expand.element);
    expect(wrapper.findAll('[data-testid="audit-overview-toggle"]')).toHaveLength(1);
    expect(wrapper.find('[data-testid="audit-log-page"]').classes()).toContain(
      'is-overview-collapsed',
    );
    expect(calls.length).toBe(callsBeforeFold);
    expect(wrapper.find('.audit-row.is-active').attributes('data-log-id')).toBe('row-2');
    expect(wrapper.find('.audit-detail__title').text()).toBe('密码登录');
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);
    expect(window.localStorage.getItem(overviewKey)).toBe('1');
    expect(window.localStorage.getItem('cube.audit-log.overview-collapsed')).toBeNull();
    wrapper.unmount();

    const second = await mountPage();
    expect(second.wrapper.find('[data-testid="audit-log-page"]').classes()).toContain(
      'is-overview-collapsed',
    );
    expect(isShown(second.wrapper.find('[data-testid="audit-overview"]').element)).toBe(false);
    const secondExpand = overviewToggle(second.wrapper, 'collapsed');
    expect(secondExpand.exists()).toBe(true);
    expect(secondExpand.attributes('aria-expanded')).toBe('false');
    expect(second.wrapper.findAll('[data-testid="audit-overview-toggle"]')).toHaveLength(1);

    await secondExpand.trigger('click');
    await settle();
    const secondCollapse = overviewToggle(second.wrapper, 'expanded');
    expect(secondCollapse.exists()).toBe(true);
    expect(secondCollapse.attributes('aria-expanded')).toBe('true');
    expect(document.activeElement).toBe(secondCollapse.element);
    expect(isShown(second.wrapper.find('[data-testid="audit-overview"]').element)).toBe(true);
    expect(second.wrapper.find('[data-testid="audit-stat-total"]').isVisible()).toBe(true);
    expect(second.wrapper.find('[data-testid="audit-overview-summary"]').exists()).toBe(false);
    expect(window.localStorage.getItem(overviewKey)).toBe('0');
    expect(window.localStorage.getItem('cube.audit-log.overview-collapsed')).toBeNull();
    second.wrapper.unmount();
  });

  it('旧 localStorage 折叠键不再是事实源，默认仍展开', async () => {
    window.localStorage.setItem('cube.audit-log.overview-collapsed', '1');
    const { wrapper } = await mountPage();
    expect(wrapper.find('[data-testid="audit-log-page"]').classes()).not.toContain(
      'is-overview-collapsed',
    );
    expect(isShown(wrapper.find('[data-testid="audit-overview"]').element)).toBe(true);
    expect(overviewToggle(wrapper, 'expanded').attributes('aria-expanded')).toBe('true');
    expect(window.localStorage.getItem(overviewKey)).toBeNull();
    wrapper.unmount();
  });

  it('工具栏刷新保留 loading 状态并重新请求列表与概览', async () => {
    const { wrapper } = await mountPage();
    calls.length = 0;
    holdList = true;
    const refresh = wrapper.find('[data-testid="audit-refresh"]');
    await refresh.trigger('click');
    await nextTick();
    await flushPromises();
    expect(calls.length).toBeGreaterThanOrEqual(1);
    expect(refresh.classes()).toContain('is-loading');
    expect(refresh.attributes('disabled')).toBeDefined();
    releaseList?.();
    releaseList = null;
    holdList = false;
    await settle();
    expect(wrapper.find('[data-testid="audit-refresh"]').classes()).not.toContain('is-loading');
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);
    wrapper.unmount();
  });

  it('默认筛选只露出关键字、结果、日期范围与重置，类别和操作收进更多条件', async () => {
    const { wrapper } = await mountPage();
    expect(isShown(wrapper.find('[data-testid="audit-search"]').element)).toBe(true);
    expect(isShown(wrapper.find('.audit-outcome').element)).toBe(true);
    expect(isShown(wrapper.find('.audit-filters__date').element)).toBe(true);
    expect(isShown(wrapper.find('[data-testid="audit-reset"]').element)).toBe(true);
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(false);
    expect(isShown(wrapper.find('[data-testid="audit-action"]').element)).toBe(false);
    const more = wrapper.find('[data-testid="audit-more-filters"]');
    expect(more.exists()).toBe(true);
    expect(more.attributes('aria-expanded')).toBe('false');
    expect(more.attributes('aria-controls')).toBe('audit-filter-advanced');
    expect(wrapper.find('[data-testid="audit-collapse-filters"]').exists()).toBe(false);
    expect(
      wrapper.findAll('button').filter((button) => button.text().trim() === '查询'),
    ).toHaveLength(0);

    await more.trigger('click');
    await settle();
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(true);
    expect(isShown(wrapper.find('[data-testid="audit-action"]').element)).toBe(true);
    expect(wrapper.find('[data-testid="audit-more-filters"]').exists()).toBe(false);
    const footer = wrapper.find('[data-testid="audit-filter-footer"]');
    expect(footer.exists()).toBe(true);
    const collapse = footer.find('[data-testid="audit-collapse-filters"]');
    expect(collapse.exists()).toBe(true);
    expect(collapse.attributes('aria-expanded')).toBe('true');
    expect(collapse.text()).toContain('收起条件');
    const reset = footer.find('[data-testid="audit-reset"]');
    expect(reset.exists()).toBe(true);
    expect(footer.element.lastElementChild).toBe(reset.element);
    wrapper.unmount();
  });

  it('深链带入隐藏条件时首次自动展开，用户收起后显示数量且不再抢回，重置后清空', async () => {
    const { wrapper, router } = await mountPage(
      '/Admin/Log?category=%E8%AE%BF%E9%97%AE&success=false',
    );
    expect(calls.at(-1)?.params).toMatchObject({ category: '访问', success: 'false' });
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(true);
    expect(isShown(wrapper.find('[data-testid="audit-action"]').element)).toBe(true);
    expect(wrapper.find('[data-testid="audit-collapse-filters"]').exists()).toBe(true);
    expect(wrapper.find('[data-testid="audit-more-filters"]').exists()).toBe(false);

    await wrapper.find('[data-testid="audit-collapse-filters"]').trigger('click');
    await settle();
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(false);
    expect(isShown(wrapper.find('[data-testid="audit-action"]').element)).toBe(false);
    const more = wrapper.find('[data-testid="audit-more-filters"]');
    expect(more.exists()).toBe(true);
    expect(more.attributes('aria-expanded')).toBe('false');
    expect(more.find('[data-testid="audit-more-count"]').text()).toBe('1');
    expect(more.attributes('aria-label')).toContain('1');
    expect(router.currentRoute.value.query).toMatchObject({ category: '访问', success: 'false' });
    expect(calls.at(-1)?.params).toMatchObject({ category: '访问', success: 'false' });

    // 用户主动收起后，即使地址栏又带入新的隐藏条件也不再自动展开，只更新数量。
    await router.push(
      '/Admin/Log?category=%E8%AE%BF%E9%97%AE&action=%E6%8B%92%E7%BB%9D&success=false',
    );
    await settle();
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(false);
    expect(wrapper.find('[data-testid="audit-more-count"]').text()).toBe('2');
    expect(calls.at(-1)?.params).toMatchObject({
      category: '访问',
      action: '拒绝',
      success: 'false',
    });
    expect(wrapper.findAll('.audit-row')).toHaveLength(1);

    await wrapper.find('[data-testid="audit-more-filters"]').trigger('click');
    await settle();
    expect(isShown(wrapper.find('[data-testid="audit-action"]').element)).toBe(true);
    await wrapper.find('[data-testid="audit-reset"]').trigger('click');
    await settle();
    expect(router.currentRoute.value.query).toEqual({});
    expect(calls.at(-1)?.params).toMatchObject({ pageIndex: 1, pageSize: 20 });
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);
    expect(wrapper.find('[data-testid="audit-reset"]').attributes('disabled')).toBeDefined();
    wrapper.unmount();
  });

  it('结果筛选与关键字防抖搜索会更新地址栏并携带正确请求参数，重置后恢复全量列表', async () => {
    const { wrapper, router } = await mountPage();
    calls.length = 0;

    const failedButton = wrapper
      .findAll('.audit-outcome__btn')
      .find((item) => item.text() === '失败');
    expect(failedButton).toBeDefined();
    await failedButton!.trigger('click');
    await settle();

    expect(router.currentRoute.value.query).toMatchObject({ success: 'false' });
    expect(calls.at(-1)?.params).toMatchObject({ pageIndex: 1, pageSize: 20, success: 'false' });
    expect(wrapper.findAll('.audit-row')).toHaveLength(1);
    expect(wrapper.find('.audit-row.is-failed').exists()).toBe(true);
    expect(wrapper.find('.audit-detail__badge').text()).toBe('操作失败');

    const input = wrapper.find('.audit-filters__search input');
    await input.setValue('admin');
    await input.trigger('keyup.enter');
    await settle();

    expect(router.currentRoute.value.query).toMatchObject({ q: 'admin', success: 'false' });
    expect(calls.at(-1)?.params).toMatchObject({ Q: 'admin', success: 'false' });
    expect(wrapper.find('.audit-ledger__state').exists()).toBe(true);

    await wrapper.find('[data-testid="audit-reset"]').trigger('click');
    await settle();
    expect(router.currentRoute.value.query).toEqual({});
    expect(calls.at(-1)?.params).toMatchObject({ pageIndex: 1, pageSize: 20 });
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);
    wrapper.unmount();
  });

  it('从深链恢复用户范围、类别、结果与闭区间日期，并把结束日转成次日零点请求', async () => {
    const { wrapper } = await mountPage(
      '/Admin/Log?userId=1&category=%E8%AE%BF%E9%97%AE&success=false&dtStart=2026-12-25&dtEnd=2026-12-28',
    );

    expect(calls.at(-1)?.params).toMatchObject({
      pageIndex: 1,
      pageSize: 20,
      category: '访问',
      success: 'false',
      userId: '1',
      dtStart: '2026-12-25',
      dtEnd: '2026-12-29',
    });
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(true);
    expect(wrapper.find('.audit-filters__scope-chip').text()).toContain('#1');
    expect(wrapper.find('.audit-detail__badge').text()).toBe('操作失败');
    expect(wrapper.find('.detail-prose').text()).toBe(ROWS[2].remark);
    expect(wrapper.find('.detail-prose b').exists()).toBe(false);
    wrapper.unmount();
  });

  it('仅有 userId 深链时保持筛选收起与用户范围清除入口', async () => {
    const { wrapper, router } = await mountPage('/Admin/Log?userId=1');
    expect(isShown(wrapper.find('[data-testid="audit-category"]').element)).toBe(false);
    expect(wrapper.find('[data-testid="audit-more-filters"]').exists()).toBe(true);
    expect(wrapper.find('[data-testid="audit-more-count"]').exists()).toBe(false);
    const scope = wrapper.find('.audit-filters__scope');
    expect(scope.text()).toContain('#1');
    expect(calls.at(-1)?.params).toMatchObject({ userId: '1' });

    await scope.find('.audit-filters__scope-clear').trigger('click');
    await settle();
    expect(router.currentRoute.value.query).toEqual({});
    expect(calls.at(-1)?.params).not.toHaveProperty('userId');
    wrapper.unmount();
  });

  it('分页请求第二页时传 pageIndex=2 并切换选中记录；非结构化多行原文不被 HTML 解释', async () => {
    const { wrapper, router } = await mountPage();
    calls.length = 0;

    const pageTwo = wrapper.findAll('.el-pager li').find((item) => item.text() === '2');
    expect(pageTwo).toBeDefined();
    await pageTwo!.trigger('click');
    await settle();

    expect(router.currentRoute.value.query).toMatchObject({ page: '2' });
    expect(calls.at(-1)?.params).toMatchObject({ pageIndex: 2, pageSize: 20 });
    expect(wrapper.findAll('.audit-row').map((item) => item.attributes('data-log-id'))).toEqual([
      'row-3',
      'row-4',
    ]);
    expect(wrapper.find('.audit-row.is-active').attributes('data-log-id')).toBe('row-3');

    await wrapper.find('[data-log-id="row-4"]').trigger('click');
    await settle();
    expect(wrapper.find('.audit-detail__title').text()).toBe('上传');
    expect(wrapper.find('.detail-prose').text()).toBe(ROWS[3].remark);
    expect(wrapper.find('.detail-prose b').exists()).toBe(false);
    wrapper.unmount();
  });

  it('列表加载失败时显示错误与重试入口，重试成功后恢复内容', async () => {
    failNextList = true;
    const { wrapper } = await mountPage();

    expect(wrapper.find('[data-testid="audit-list-retry"]').exists()).toBe(true);
    expect(wrapper.find('.audit-state__hint').text()).toContain('网络异常');
    expect(wrapper.findAll('.audit-row')).toHaveLength(0);

    await wrapper.find('[data-testid="audit-list-retry"]').trigger('click');
    await settle();
    expect(wrapper.findAll('.audit-row')).toHaveLength(2);
    expect(wrapper.find('[data-testid="audit-list-retry"]').exists()).toBe(false);
    wrapper.unmount();
  });
});
