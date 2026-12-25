/**
 * 列表元数据渲染 E2E（内置用户表）
 *
 * 验证 `/Admin/User` 列表按后端 /meta 渲染列头，并通过真实接口播种记录确认数据可落到列表。
 * 字段控件的按类型渲染已由单测 `core/views/components/FormContent.fieldtypes.spec.ts`
 * 与 `fieldControl.spec.ts` 覆盖，本文件只验证列表元数据链路。
 *
 * 运行：pnpm test:e2e --grep "列表元数据渲染"
 */
import { test, expect } from '@playwright/test';
import { readListFields } from './metaHelper';

const basePath = '/Admin/User';

test.describe('列表元数据渲染', () => {
  test('列表按后端元数据渲染列头', async ({ page }) => {
    await page.goto(basePath);
    await expect(page.locator('.el-table th').nth(2)).toBeVisible({ timeout: 20000 });

    // 列头文案来自后端元数据（按界面语言本地化），先取 /meta 再逐列比对，避免写死中文/英文
    const fields = await readListFields(page, '/api/Admin/User/meta');
    expect(fields.length).toBeGreaterThan(5);

    const identity = (await page.locator('.ctg-identity').count()) > 0;
    const headers = (await page.locator('.el-table th').allInnerTexts()).join('|');
    for (const field of fields) {
      const key = field.name.toLowerCase();
      // 身份列把头像与账号收进昵称单元格，独立列头不再出现
      if (identity && (key === 'avatar' || key === 'avatarimage' || key === 'name')) continue;
      expect(headers).toContain(field.header);
    }
    if (identity) await expect(page.locator('.ctg-identity').first()).toBeVisible();
  });

  test('播种的用户出现在列表中', async ({ page, request }) => {
    const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';
    const name = `e2e-user-${Date.now()}`;
    const displayName = `E2E User ${Date.now()}`;

    const created = await request.post(`${apiBase}/api/Admin/User`, {
      data: { name, displayName, sex: 1, age: 18, enable: true },
      ignoreHTTPSErrors: true,
    });
    expect(created.ok()).toBeTruthy();
    const body = await created.json();
    expect(body.code).toBe(0);
    const id = body?.data?.id ?? body?.data?.ID;

    try {
      await page.goto(basePath);
      await expect(page.locator('.el-table')).toBeVisible({ timeout: 20000 });
      await expect(page.getByText(displayName).first()).toBeVisible({ timeout: 20000 });
    } finally {
      if (id) await request.delete(`${apiBase}/api/Admin/User?ids=${id}`, { ignoreHTTPSErrors: true });
    }
  });
});