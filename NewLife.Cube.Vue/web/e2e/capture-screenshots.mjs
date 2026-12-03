/**
 * README 界面截图采集脚本（Vue 官方皮肤 / 主仓库）
 *
 * 用法：
 *   1. 构建皮肤：cd NewLife.Cube.Vue/web && pnpm build
 *   2. 构建宿主：dotnet build 魔方3.slnx -c Debug（把 wwwroot 嵌入程序集）
 *   3. 启动 UserCenter（默认 http://localhost:7116）
 *   4. cd NewLife.Cube.Vue/web && node e2e/capture-screenshots.mjs
 *
 * 产物：Doc/screenshots/{zh-CN,en-US}/*.png（桌面 1728×900，移动 390×844）
 */
import { chromium } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';

const BASE = process.env.E2E_BASE_URL || 'http://localhost:7116';
const WEB_ROOT = path.resolve(process.cwd());
const REPO_ROOT = path.resolve(WEB_ROOT, '..', '..');
const OUT_ROOT = path.join(REPO_ROOT, 'Doc', 'screenshots');
const LANGS = (process.env.SHOT_LANGS || 'zh-CN,en-US').split(',').map((s) => s.trim()).filter(Boolean);
const LANG_KEY = 'cube-language';
const DESKTOP = { width: 1728, height: 900 };
const MOBILE = { width: 390, height: 844 };

const SEED_NAMES = ['Alice Chen', 'Bob Li', 'Carol Wang', 'David Zhao'];
const SEED_ROWS = [
  { Name: 'alice', DisplayName: SEED_NAMES[0], Sex: 2, Age: 28, Mobile: '13800000001', Enable: true, Remark: 'Product manager' },
  { Name: 'bob', DisplayName: SEED_NAMES[1], Sex: 1, Age: 31, Mobile: '13800000002', Enable: true, Remark: 'Backend engineer' },
  { Name: 'carol', DisplayName: SEED_NAMES[2], Sex: 2, Age: 26, Mobile: '13800000003', Enable: true, Remark: 'Designer' },
  { Name: 'david', DisplayName: SEED_NAMES[3], Sex: 1, Age: 35, Mobile: '13800000004', Enable: true, Remark: 'Operations' },
];

const AI_ANSWER = {
  'zh-CN': [
    '## 用户数据概览',
    '',
    '当前列表共 **4** 名用户，平均年龄 30 岁，全部处于启用状态。',
    '',
    '| 指标 | 数值 |',
    '| --- | --- |',
    '| 用户总数 | 4 |',
    '| 平均年龄 | 30 |',
    '| 启用比例 | 100% |',
    '',
    '> 建议按角色或部门维度继续拆分，观察用户分布。',
  ].join('\n'),
  'en-US': [
    '## User overview',
    '',
    'The current list has **4** users, average age 30, all enabled.',
    '',
    '| Metric | Value |',
    '| --- | --- |',
    '| Users | 4 |',
    '| Average age | 30 |',
    '| Enabled | 100% |',
    '',
    '> Break the data down by role or department to see the distribution.',
  ].join('\n'),
};

const log = (...args) => console.log('[shots]', ...args);

async function settle(page, ms = 600) {
  await page.waitForLoadState('networkidle').catch(() => {});
  await page.waitForTimeout(ms);
}

async function shot(page, dir, name, clip) {
  // 演示站 Logo 指向外网 favicon，离线时会渲染成一堆 alt 文字；截图前隐藏加载失败的图片
  await page
    .evaluate(() => {
      document.querySelectorAll('img').forEach((img) => {
        if (!img.complete || img.naturalWidth === 0) img.setAttribute('data-shot-hidden', '1');
      });
    })
    .catch(() => {});
  await page
    .evaluate(() => {
      document.querySelectorAll('img[data-shot-hidden="1"]').forEach((img) => {
        img.style.visibility = 'hidden';
      });
    })
    .catch(() => {});

  const file = path.join(dir, `${name}.png`);
  await page.screenshot({ path: file, animations: 'disabled', ...(clip ? { clip } : {}) });
  const size = fs.statSync(file).size;
  log(`${path.basename(path.dirname(file))}/${name}.png ${(size / 1024).toFixed(0)} KB`);
  return { name, file, size };
}

/** 登录页整屏截取，保持与其余截图一致的 16:9 构图 */
async function shotLogin(page, dir) {
  return shot(page, dir, 'login');
}

async function login(page) {
  await page.goto('/login');
  await page.locator('[data-cy="username"]').waitFor({ timeout: 30000 });
  await settle(page, 800);
  await page.locator('[data-cy="username"]').fill('admin');
  await page.locator('[data-cy="password"]').fill('admin');
  await page.locator('.login-btn').click();
  await page.waitForURL((url) => !url.pathname.includes('/login'), { timeout: 30000 });
  await settle(page, 1500);
}

async function seed(page) {
  const list = await page.request.get('/api/Admin/User?pageIndex=0&pageSize=100');
  if (list.ok()) {
    const json = await list.json();
    const rows = json?.data?.rows ?? json?.data ?? [];
    for (const row of Array.isArray(rows) ? rows : []) {
      const display = row?.displayName ?? row?.DisplayName;
      if (row?.id != null && SEED_NAMES.includes(display)) await page.request.delete(`/api/Admin/User/${row.id}`);
    }
  }
  for (const row of SEED_ROWS) {
    await page.request.post('/api/Admin/User', { data: row });
  }
}

async function enableAi(page) {
  const res = await page.request.get('/api/Admin/Cube');
  if (!res.ok()) return;
  const json = await res.json();
  if (json?.data && json.data.aiSwitch !== true) {
    json.data.aiSwitch = true;
    await page.request.put('/api/Admin/Cube', { data: json.data });
  }
}

async function mockAi(page, lang) {
  await page.route('**/Ai/AiChat', async (route) => {
    const events = [
      { type: 'tool_call_start', toolCallId: 't1', name: 'query_data' },
      { type: 'tool_call_done', toolCallId: 't1', name: 'query_data', result: '{"count":4}' },
      { type: 'content_delta', content: AI_ANSWER[lang] ?? AI_ANSWER['zh-CN'] },
      { type: 'message_done' },
    ];
    await route.fulfill({
      status: 200,
      contentType: 'text/event-stream',
      body: events.map((e) => `data: ${JSON.stringify(e)}\n\n`).join(''),
    });
  });
}

async function captureLanguage(browser, lang) {
  const dir = path.join(OUT_ROOT, lang);
  fs.mkdirSync(dir, { recursive: true });
  const isZh = lang === 'zh-CN';
  const shots = [];

  const context = await browser.newContext({ baseURL: BASE, viewport: DESKTOP, locale: lang, deviceScaleFactor: 1, ignoreHTTPSErrors: true });
  await context.addInitScript(([key, value]) => {
    try { window.localStorage.setItem(key, value); } catch { /* ignore */ }
  }, [LANG_KEY, lang]);
  // 主图统一用浅色主题，暗色留作单独一张
  await context.addInitScript(() => {
    try { window.localStorage.setItem('cube-mode', 'light'); } catch { /* ignore */ }
  });
  const page = await context.newPage();

  await page.goto('/login');
  await page.locator('[data-cy="username"]').waitFor({ timeout: 30000 });
  await settle(page, 900);
  shots.push(await shotLogin(page, dir));

  await login(page);
  await settle(page, 2500);
  shots.push(await shot(page, dir, 'workbench'));

  await seed(page);
  await page.goto('/Admin/User');
  await page.locator('.cube-table').waitFor({ timeout: 30000 });
  await settle(page, 900);
  shots.push(await shot(page, dir, 'list'));

  await page.goto('/Admin/User');
  await page.locator('.cube-table').waitFor({ timeout: 30000 });
  await page.locator('[data-role="add"]').click();
  await page.locator('.el-dialog:visible').waitFor();
  await settle(page, 700);
  shots.push(await shot(page, dir, 'form'));
  await page.keyboard.press('Escape');
  await page.waitForTimeout(400);

  await page.goto('/profile');
  await settle(page, 1200);
  shots.push(await shot(page, dir, 'user-center'));

  await enableAi(page);
  await mockAi(page, lang);
  await page.goto('/');
  await settle(page, 900);
  await page.locator('.ai-fab').click();
  await page.locator('.ai-panel').waitFor();
  await page.locator('.ai-panel-footer textarea').fill(isZh ? '分析当前用户数据' : 'Analyze the user list');
  await page.locator('.ai-panel-footer button.el-button--primary').click();
  await page.locator('.ai-panel .ai-msg .ai-bubble').last().getByText(isZh ? '用户数据概览' : 'User overview').waitFor({ timeout: 15000 });
  await settle(page, 800);
  shots.push(await shot(page, dir, 'ai-assistant'));
  await page.locator('.ai-panel-header button').last().click();
  await page.waitForTimeout(300);

  // 暗色主题：写偏好后重载
  await page.evaluate(() => window.localStorage.setItem('cube-mode', 'dark'));
  await page.reload();
  await settle(page, 2000);
  await page.mouse.move(0, 0);
  shots.push(await shot(page, dir, 'dark'));
  await page.evaluate(() => window.localStorage.setItem('cube-mode', 'light'));

  await context.close();

  const mobileContext = await browser.newContext({ baseURL: BASE, viewport: MOBILE, locale: lang, deviceScaleFactor: 1, isMobile: true, hasTouch: true, ignoreHTTPSErrors: true });
  await mobileContext.addInitScript(([key, value]) => {
    try { window.localStorage.setItem(key, value); } catch { /* ignore */ }
  }, [LANG_KEY, lang]);
  const mobilePage = await mobileContext.newPage();
  await login(mobilePage);
  await settle(mobilePage, 1200);
  shots.push(await shot(mobilePage, dir, 'mobile'));
  await mobileContext.close();

  return shots;
}

(async () => {
  const browser = await chromium.launch();
  const all = [];
  try {
    for (const lang of LANGS) {
      log(`语言：${lang}`);
      all.push(...(await captureLanguage(browser, lang)));
    }
  } finally {
    await browser.close();
  }
  const total = all.reduce((sum, s) => sum + s.size, 0);
  log(`完成：${all.length} 张，合计 ${(total / 1024 / 1024).toFixed(2)} MB`);
})();
