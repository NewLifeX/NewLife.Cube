/**
 * 租户切换隔离验证（Playwright + 全量接口 mock）
 *
 * 不启动后端、不访问数据库：所有 /Auth、/Cube、/Notify 等接口由 page.route 截获。
 * 严格按后端 [ApiController] 的查询参数绑定校验 POST /Auth/SwitchTenant?tenantId=...，
 * 同时确认请求体为空、站点配置注入的旧 X-Tenant 头不会覆盖目标租户。
 */
import { expect, test, type Page, type Route } from '@playwright/test';

interface SwitchCall {
  url: string;
  postData: string | null;
  headers: Record<string, string>;
}

interface TenantState {
  currentTenantId: number;
}

const tenantItems = [
  {
    tenantId: 1,
    code: 't1',
    name: '租户一',
    enable: true,
    tenantEnable: true,
    roleNames: '管理员',
    joinTime: '2026-01-01T00:00:00',
    isCurrent: false,
    canSwitch: true,
  },
  {
    tenantId: 2,
    code: 't2',
    name: '租户二',
    enable: true,
    tenantEnable: true,
    roleNames: '管理员',
    joinTime: '2026-02-01T00:00:00',
    isCurrent: false,
    canSwitch: true,
  },
];

function fulfillJson(route: Route, body: unknown) {
  return route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify(body),
  });
}

async function installMocks(page: Page, state: TenantState, calls: SwitchCall[]) {
  await page.route('**/*', async (route) => {
    const request = route.request();
    const url = new URL(request.url());

    // 外部字体/Logo 等一律本地空响应，确保用例不访问外网
    if (url.hostname !== '127.0.0.1' && url.hostname !== 'localhost') {
      return route.fulfill({ status: 200, body: '' });
    }

    const path = url.pathname;
    if (/^\/Auth\/Info$/i.test(path)) {
      return fulfillJson(route, {
        code: 0,
        data: {
          id: 1,
          name: 'alice',
          displayName: 'Alice',
          enableTenant: true,
          tenantId: state.currentTenantId,
          isSystemAdmin: true,
          tenants: [
            { id: 1, code: 't1', name: '租户一' },
            { id: 2, code: 't2', name: '租户二' },
          ],
        },
      });
    }
    if (/^\/Auth\/Tenants$/i.test(path)) {
      return fulfillJson(route, {
        code: 0,
        data: {
          enableTenant: true,
          currentTenantId: state.currentTenantId,
          isSystemAdmin: true,
          items: tenantItems.map((item) => ({
            ...item,
            isCurrent: item.tenantId === state.currentTenantId,
          })),
        },
      });
    }
    if (/^\/Auth\/SwitchTenant$/i.test(path)) {
      calls.push({ url: request.url(), postData: request.postData(), headers: request.headers() });
      const tenantId = Number(url.searchParams.get('tenantId'));
      state.currentTenantId = tenantId;
      return fulfillJson(route, { code: 0, data: true, message: 'ok' });
    }
    if (/^\/Cube\/MenuTree$/i.test(path)) return fulfillJson(route, { code: 0, data: [] });
    if (/^\/Cube\/Site$/i.test(path)) {
      return fulfillJson(route, {
        code: 0,
        data: { name: '租户切换 Mock', logo: '', language: 'zh-CN', enableTenant: true },
      });
    }
    if (/^\/(Auth|Cube|Notify|Sso|Mfa|Ai)\//i.test(path)) {
      return fulfillJson(route, { code: 0, data: null });
    }

    return route.continue();
  });
}

async function prepare(page: Page, state: TenantState, calls: SwitchCall[]) {
  await page.addInitScript(() => {
    localStorage.setItem('token', 'mock-token');
    localStorage.setItem('cube-language', 'zh-CN');
    // 模拟站点已注入旧租户头，验证切换请求不会被它带偏
    (window as unknown as { _CUBE_CONFIG_: unknown })._CUBE_CONFIG_ = {
      request: {
        baseUrl: window.location.origin,
        additionalRequestHeaders: () => ({ 'X-Tenant': 'old-tenant', 'X-Tenant-Id': '1' }),
      },
    };
  });
  await installMocks(page, state, calls);
}

async function expectSwitchedRequest(call: SwitchCall | undefined, tenantId: number) {
  expect(call).toBeTruthy();
  const url = new URL(call!.url);
  expect(url.pathname).toBe('/Auth/SwitchTenant');
  expect(url.searchParams.get('tenantId')).toBe(String(tenantId));
  expect(call!.postData ?? '').toBe('');
  // 站点注入的旧租户头必须被清空，不能覆盖 tenantId 查询参数
  expect(call!.headers['x-tenant'] ?? '').toBe('');
  expect(call!.headers['x-tenant-id'] ?? '').toBe('');
}

test('切换到非零租户：查询参数下发、清空旧租户头并刷新为当前租户', async ({ page }) => {
  const state: TenantState = { currentTenantId: 1 };
  const calls: SwitchCall[] = [];
  await prepare(page, state, calls);

  await page.goto('/profile/tenants');
  const row2 = page.locator('.el-table__row').filter({ hasText: '租户二' });
  await expect(row2).toBeVisible({ timeout: 15_000 });

  const switchRequest = page.waitForRequest((req) => req.url().includes('/Auth/SwitchTenant'));
  await row2.getByRole('button', { name: '切换租户' }).click();
  await switchRequest;

  await expectSwitchedRequest(calls[0], 2);
  await expect(row2.getByText('当前租户').first()).toBeVisible();
  await expect(row2.getByRole('button', { name: '切换租户' })).toHaveCount(0);
});

test('返回系统后台：tenantId=0 原样下发并刷新隐藏入口', async ({ page }) => {
  const state: TenantState = { currentTenantId: 2 };
  const calls: SwitchCall[] = [];
  await prepare(page, state, calls);

  await page.goto('/profile/tenants');
  const consoleButton = page.getByRole('button', { name: '系统后台' });
  await expect(consoleButton).toBeVisible({ timeout: 15_000 });

  const switchRequest = page.waitForRequest((req) => req.url().includes('/Auth/SwitchTenant'));
  await consoleButton.click();
  await switchRequest;

  await expectSwitchedRequest(calls[0], 0);
  await expect(consoleButton).toHaveCount(0);
});
