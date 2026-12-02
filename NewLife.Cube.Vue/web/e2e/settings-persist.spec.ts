/**
 * 设置中心保存/回显 E2E
 *
 * 覆盖两类曾经真实出错的字段：
 * - 首部连续大写的缩写字段（AISwitch / SQLPath）：后端 camelCase 与元数据 PascalCase 对不上，
 *   保存后再刷新开关/输入框回显旧值；
 * - 布尔开关：el-switch 之前没有 id，label 关联不到控件。
 *
 * 每个用例改动一个无害字段，校验「保存 → 刷新 → 回显」并最终通过接口恢复原值。
 *
 * 运行：pnpm test:e2e --grep "设置中心"
 */
import { test, expect, type Page } from '@playwright/test';

const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

type SettingModel = Record<string, unknown>;

async function readSetting(page: Page, controller: string): Promise<SettingModel> {
  const res = await page.request.get(`${apiBase}/api/Admin/${controller}`, { ignoreHTTPSErrors: true });
  expect(res.ok()).toBeTruthy();
  const body = await res.json();
  return (body?.data ?? {}) as SettingModel;
}

async function writeSetting(page: Page, controller: string, model: SettingModel) {
  const res = await page.request.put(`${apiBase}/api/Admin/${controller}`, {
    data: model,
    ignoreHTTPSErrors: true,
  });
  expect(res.ok()).toBeTruthy();
}

/** 后端返回 camelCase（aISwitch/aiSwitch），按名称忽略大小写取值 */
function pick(model: SettingModel, name: string): unknown {
  const key = Object.keys(model).find((item) => item.toLowerCase() === name.toLowerCase());
  return key ? model[key] : undefined;
}

/** 开关控件的 id 落在视觉隐藏的 input 上，交互与状态都取外层 .el-switch */
async function controlOf(page: Page, id: string) {
  const field = page.locator(id).first();
  const isSwitch = await field
    .evaluate((el) => el.classList.contains('el-switch__input'))
    .catch(() => false);
  return isSwitch ? field.locator('xpath=..') : field;
}

/** 切换设置页的分类 Tab，直到目标字段可见（Tab 内容是异步渲染，切换后要等一拍） */
async function revealField(page: Page, id: string, tabHint?: RegExp) {
  const visible = async () => {
    const field = page.locator(id).first();
    if ((await field.count()) === 0) return false;
    if (await field.isVisible()) return true;
    // 开关 input 视觉隐藏，父级 .el-switch 有尺寸即算可见
    return field.evaluate((el) => {
      const sw = el.closest('.el-switch') as HTMLElement | null;
      return !!sw && sw.offsetWidth > 0;
    });
  };

  if (await visible()) return controlOf(page, id);

  const tabs = page.locator('.fmc-group-tabs .el-tabs__item');
  // 分类 Tab 过多时导航条可横向滚动，AI 等靠后的 Tab 会被裁切/被滚动箭头挡住，
  // 用 DOM click 触发切换，避免命中的是覆盖层
  const clickTab = async (index: number) => {
    await tabs.nth(index).evaluate((el) => (el as HTMLElement).click());
    await page.waitForTimeout(600);
  };

  if (tabHint) {
    const texts = await tabs.allInnerTexts();
    const hintIndex = texts.findIndex((text) => tabHint.test(text));
    if (hintIndex >= 0) {
      await clickTab(hintIndex);
      if (await visible()) return controlOf(page, id);
    }
  }

  const count = await tabs.count();
  for (let i = 0; i < count; i++) {
    await clickTab(i);
    if (await visible()) return controlOf(page, id);
  }

  const tabsText = await tabs.allInnerTexts();
  const ids = await page.evaluate(() => Array.from(document.querySelectorAll('[id^="fmc-"]')).map((el) => el.id));
  throw new Error(`设置页未找到字段 ${id}；tabs=${tabsText.join(',')}；ids=${ids.join(',')}`);
}

/** 保存并等待 PUT 请求完成，避免只等 UI 提示导致时序不稳 */
async function save(page: Page, controller: string) {
  const [response] = await Promise.all([
    page.waitForResponse(
      (item) => item.url().includes(`/api/Admin/${controller}`) && item.request().method() === 'PUT',
      { timeout: 20000 },
    ),
    page.locator('.form-actions .fa-btn--primary').click(),
  ]);
  expect(response.ok()).toBeTruthy();
}

test.describe('设置中心保存与回显', () => {
  test('魔方设置：AI 总开关保存后刷新仍保持', async ({ page }) => {
    const original = await readSetting(page, 'Cube');
    const originalValue = Boolean(pick(original, 'AISwitch'));
    const targetValue = !originalValue;

    try {
      await page.goto('/Admin/Cube');
      await expect(page.locator('.settings-page .fmc-field').first()).toBeVisible({ timeout: 20000 });

      const toggle = await revealField(page, '#fmc-AISwitch', /AI/i);
      const before = await toggle.evaluate((el) => el.classList.contains('is-checked'));
      expect(before).toBe(originalValue);

      await toggle.click();
      await save(page, 'Cube');

      // 接口已落库
      await expect
        .poll(async () => Boolean(pick(await readSetting(page, 'Cube'), 'AISwitch')), { timeout: 15000 })
        .toBe(targetValue);

      // 刷新后 UI 回显同值（回归：曾经一直是关闭）
      await page.reload();
      await expect(page.locator('.settings-page .fmc-field').first()).toBeVisible({ timeout: 20000 });
      const reloaded = await revealField(page, '#fmc-AISwitch', /AI/i);
      await expect(reloaded.locator('input[role="switch"]')).toHaveAttribute('aria-checked', String(targetValue));
    } finally {
      await writeSetting(page, 'Cube', original);
    }
  });

  test('数据中间件：SQLPath 保存后刷新仍保持', async ({ page }) => {
    const original = await readSetting(page, 'XCode');
    const originalValue = String(pick(original, 'SQLPath') ?? '');
    const targetValue = originalValue === 'E2E-SqlLog' ? 'E2E-SqlLog-2' : 'E2E-SqlLog';

    try {
      await page.goto('/Admin/XCode');
      await expect(page.locator('.settings-page .fmc-field').first()).toBeVisible({ timeout: 20000 });

      const input = await revealField(page, '#fmc-SQLPath');
      await expect(input).toHaveValue(originalValue);
      await input.fill(targetValue);
      await save(page, 'XCode');

      await expect
        .poll(async () => String(pick(await readSetting(page, 'XCode'), 'SQLPath') ?? ''), { timeout: 15000 })
        .toBe(targetValue);

      await page.reload();
      await expect(page.locator('.settings-page .fmc-field').first()).toBeVisible({ timeout: 20000 });
      const reloaded = await revealField(page, '#fmc-SQLPath');
      await expect(reloaded).toHaveValue(targetValue);
    } finally {
      await writeSetting(page, 'XCode', original);
    }
  });
});
