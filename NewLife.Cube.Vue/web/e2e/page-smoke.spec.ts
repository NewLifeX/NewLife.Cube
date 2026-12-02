/**
 * 全站页面冒烟 E2E：把后端菜单里登记的所有页面（含隐藏菜单）逐个打开，验证
 *
 * - 页面主内容能渲染（不是空白/404/加载失败占位）
 * - 没有未捕获异常（pageerror）与控制台 error
 * - 没有 5xx 接口响应、没有影响功能的 4xx，设置页不落「不可用」占位
 *
 * 路由清单来自后端 /Cube/MenuTree（2026-12 快照），新增控制器页面时同步补充。
 * 这里只验证「页面可用」；具体交互与落库由各模块 spec 覆盖。
 *
 * 实时通知 SSE 在冒烟里主动断开：它是长连接，几十个页面并行会长期占用后端连接，
 * 推送链路由 notifications.spec.ts 单独验证。
 *
 * 运行：pnpm test:e2e --grep "全站页面冒烟"
 */
import { test, expect, type ConsoleMessage, type Response } from '@playwright/test';

interface PageCase {
  path: string;
  /** 页面就绪标记，不写文案，避免界面语言变化导致误判 */
  ready?: string;
  /** 该页面预期会出现的接口 404（隐藏的纯 API 控制器没有 Index 端点） */
  allowApi404?: RegExp;
  /** 该页面预期会出现的控制台 4xx 噪音（如文件管理未启用时的 403） */
  allowConsole?: RegExp;
}

const pages: PageCase[] = [
  // 测试中心 / 教务系统（区域页）
  { path: '/Test/TestField' },
  { path: '/School/Class' },
  { path: '/School/Student' },
  { path: '/School/TestConfig' },

  // 系统管理：标准列表
  { path: '/Admin/User' },
  { path: '/Admin/Department' },
  { path: '/Admin/Role' },
  { path: '/Admin/Menu' },
  { path: '/Admin/Log' },
  { path: '/Admin/UserConnect' },
  { path: '/Admin/UserOnline' },
  { path: '/Admin/UserStat' },
  { path: '/Admin/UserToken' },
  { path: '/Admin/OAuthLog' },
  { path: '/Admin/NotificationRecord' },
  {
    path: '/Admin/NotificationSend',
    allowApi404: /\/api\/Admin\/NotificationSend(\/meta)?$/,
    allowConsole: /status of 404/i,
  },
  // 未开多租户时菜单里没有这两项，走 catch-all 探测 /meta 后回落动态页（首帧会短暂显示 404 页）
  { path: '/Admin/Tenant', ready: '.cube-table' },
  { path: '/Admin/TenantUser', ready: '.cube-table' },

  // 系统管理：设置中心（单对象表单 + 列表型配置）
  { path: '/Admin/Cube', ready: '.settings-page' },
  { path: '/Admin/Core', ready: '.settings-page' },
  { path: '/Admin/Sys', ready: '.settings-page' },
  { path: '/Admin/Star', ready: '.settings-page' },
  { path: '/Admin/XCode', ready: '.settings-page' },
  { path: '/Admin/MailConfig', ready: '.settings-page' },
  { path: '/Admin/OAuthConfig', ready: '.settings-page' },
  { path: '/Admin/SmsConfig', ready: '.settings-page' },
  { path: '/Admin/AccessRule', ready: '.settings-page' },

  // 系统管理：自定义整页
  { path: '/Admin/Lov', ready: '.lov-page' },
  { path: '/Admin/Parameter', ready: '.parameter-page' },
  { path: '/Admin/File', ready: '.page-header', allowConsole: /status of 403/i },
  { path: '/Admin/Db', ready: '.db-page' },
  { path: '/Admin/Index', ready: '.page-header' },
  { path: '/Admin/Index/Main', ready: '.page-header' },
  { path: '/Admin/Index/Dashboard', ready: '[data-cy="workbench"]' },

  // 魔方管理
  { path: '/Cube/Widget', ready: 'h1' },
  { path: '/Cube/Area' },
  { path: '/Cube/App' },
  { path: '/Cube/Attachment' },
  { path: '/Cube/CronJob' },
  { path: '/Cube/AppLog' },
  { path: '/Cube/PrincipalAgent' },
];

/** 与测试目标无关的浏览器噪音（扩展注入、第三方脚本） */
const ignoredErrorPatterns = [/favicon/i, /ResizeObserver loop/i];

/** 头像/图片兜底等可选资源 404 不影响页面功能 */
const ignored404Patterns = [
  /\/cube\/image\//i,
  /\/favicon\.ico/i,
  /\.(png|jpg|jpeg|gif|svg|ico|woff2?)(\?|$)/i,
  /\/charts(\?|$)/i,
];

function isRelevant404(url: string) {
  if (!url.includes('/api/') && !url.includes('/meta')) return false;
  return !ignored404Patterns.some((pattern) => pattern.test(url));
}

// Vite 开发服务器按需编译，几十个页面并行冷启动时首次加载明显变慢
test.describe.configure({ timeout: 90_000 });

test.describe('全站页面冒烟', () => {
  for (const item of pages) {
    test(`页面可访问且无脚本错误：${item.path}`, async ({ page }) => {
      const scriptErrors: string[] = [];
      const serverErrors: string[] = [];
      const notFound: string[] = [];

      // 204 会让 EventSource 停止重连（规范行为），避免长连接与重试干扰页面关闭
      await page.route('**/Notify/Stream*', (route) => route.fulfill({ status: 204 }));
      page.on('pageerror', (error) => scriptErrors.push(`pageerror: ${error.message}`));
      page.on('console', (message: ConsoleMessage) => {
        if (message.type() !== 'error') return;
        if (ignoredErrorPatterns.some((pattern) => pattern.test(message.text()))) return;
        scriptErrors.push(`console: ${message.text()}`);
      });
      page.on('response', (response: Response) => {
        const url = response.url();
        if (response.status() >= 500 && url.includes('/api/')) serverErrors.push(`${response.status()} ${url}`);
        if (response.status() === 404 && isRelevant404(url)) notFound.push(url);
      });

      await page.goto(item.path, { waitUntil: 'domcontentloaded' });
      await expect(page.locator(item.ready ?? 'h1').first()).toBeVisible({ timeout: 60_000 });

      // 直接读 DOM：locator.innerText 会等待元素出现，无 h1 的页面（如值集管理用 h2）会空等到超时
      const title = await page.evaluate(() => document.querySelector('h1')?.textContent?.trim() ?? '');
      expect(title).not.toMatch(/\b404\b|not found/i);

      // 设置页拉不到 meta 时会渲染「不可用」占位，不能当成正常页面；只看当前可见页，避开标签缓存残留
      if (item.ready?.startsWith('.settings-page')) {
        await expect(page.locator('.settings-unavailable:visible')).toHaveCount(0, { timeout: 5000 });
      }

      const unexpected404 = item.allowApi404 ? notFound.filter((url) => !item.allowApi404!.test(url)) : notFound;
      const unexpectedErrors = item.allowConsole
        ? scriptErrors.filter((text) => !item.allowConsole!.test(text))
        : scriptErrors;

      expect(unexpectedErrors, `控制台/脚本错误:\n${unexpectedErrors.join('\n')}`).toEqual([]);
      expect(serverErrors, `接口 5xx:\n${serverErrors.join('\n')}`).toEqual([]);
      expect(unexpected404, `接口 404:\n${unexpected404.join('\n')}`).toEqual([]);
    });
  }
});
