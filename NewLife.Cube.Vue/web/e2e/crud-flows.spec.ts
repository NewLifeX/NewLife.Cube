/**
 * 实体 CRUD 全流程 E2E（真实落库）
 *
 * 用内置「用户」列表走完 新增 → 刷新可查 → 编辑 → 删除 全链路，
 * 每一步都回查接口，避免只断言 UI 假成功。测试数据用 E2E- 前缀并在 finally 清理。
 *
 * 运行：pnpm test:e2e --grep "实体 CRUD 全流程"
 */
import { test, expect, type Page } from '@playwright/test';

const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';
const pagePath = '/Admin/User';
const apiPath = '/api/Admin/User';

async function listRows(page: Page, keyword: string) {
  const res = await page.request.get(`${apiBase}${apiPath}?q=${encodeURIComponent(keyword)}&pageSize=20`, {
    ignoreHTTPSErrors: true,
  });
  expect(res.ok()).toBeTruthy();
  const body = await res.json();
  return (body?.data ?? []) as Array<Record<string, unknown>>;
}

/** 按名称精确轮询：实体缓存可能滞后，q 查询也可能先返回旧投影，不能用「查到任意一行」判定成功 */
async function waitForRow(page: Page, expectedName: string) {
  for (let i = 0; i < 30; i++) {
    const rows = await listRows(page, expectedName);
    const hit = rows.find((row) => String(row.name ?? row.Name ?? '') === expectedName);
    if (hit) return hit;
    await page.waitForTimeout(300);
  }
  return undefined;
}

async function deleteRow(page: Page, id: unknown) {
  if (!id) return;
  // 清理不能占用用例主预算：接口慢时放弃清理，避免把断言失败伪装成超时
  await page.request
    .delete(`${apiBase}${apiPath}?ids=${id}`, { ignoreHTTPSErrors: true, timeout: 10_000 })
    .catch(() => undefined);
}

/** 列表页搜索框：关键字框是搜索区唯一带 placeholder 的文本输入（首个输入可能是关联下拉） */
async function search(page: Page, keyword: string) {
  const input = page.locator('.cts-wrap .el-input__inner').first();
  await expect(input).toBeVisible({ timeout: 20000 });
  await input.fill(keyword);
  await input.press('Enter');
}

test.describe('实体 CRUD 全流程', () => {
  test('用户：新增 → 刷新可查 → 编辑 → 删除', async ({ page }) => {
    const name = `E2E-USER-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`;
    const renamed = `${name}-R`;
    let id: unknown;

    try {
      await page.goto(pagePath);
      await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });

      // 新增
      await page.locator('[data-role="add"], [data-role="header-add"]').click();
      const dialog = page.locator('.cube-form-surface:visible');
      await expect(dialog.locator('.fmc-field').first()).toBeVisible({ timeout: 20000 });
      await page.locator('#fmc-Name').fill(name);
      // 性别是用户新增表单的必填下拉项，不选会卡在客户端校验；按结构取首个下拉，避免依赖界面语言
      await dialog.locator('.el-select').first().click();
      await page.locator('.el-select-dropdown__item:visible').first().click();
      await dialog.locator('.fsf-actions .el-button--primary').click();
      await expect(dialog).toBeHidden({ timeout: 20000 });

      // 回查接口确认落库
      const created = await waitForRow(page, name);
      expect(created, '新增后接口应能查到记录').toBeTruthy();
      id = created!.id ?? created!.ID;

      // 刷新页面再搜，确认不是内存态
      await page.reload();
      await search(page, name);
      const row = page.locator('.el-table__body tr', { hasText: name }).first();
      await expect(row).toBeVisible({ timeout: 20000 });

      // 编辑：行内第一个动作是编辑
      await row.locator('.ctg-actions button').first().click();
      const edit = page.locator('.cube-form-surface:visible');
      await expect(edit.locator('.fmc-field').first()).toBeVisible({ timeout: 20000 });
      await expect(page.locator('#fmc-Name')).toHaveValue(name);
      await page.locator('#fmc-Name').fill(renamed);
      await edit.locator('.fsf-actions .el-button--primary').click();
      await expect(edit).toBeHidden({ timeout: 20000 });

      const updated = await waitForRow(page, renamed);
      expect(updated, '编辑后接口应能查到新名称').toBeTruthy();
      expect(String(updated!.name ?? updated!.Name)).toBe(renamed);

      // 删除：行内第二个动作是删除，确认后记录消失
      await page.reload();
      await search(page, renamed);
      const renamedRow = page.locator('.el-table__body tr', { hasText: renamed }).first();
      await expect(renamedRow).toBeVisible({ timeout: 20000 });
      await renamedRow.locator('.ctg-actions button').nth(1).click();
      const confirm = page.locator('.el-message-box');
      await expect(confirm).toBeVisible({ timeout: 10000 });

      const [deleteResp] = await Promise.all([
        page.waitForResponse(
          (response) => response.url().includes(`${apiPath}/`) && response.request().method() === 'DELETE',
          { timeout: 20000 },
        ),
        confirm.locator('.el-button--primary').click(),
      ]);
      expect(deleteResp.ok()).toBeTruthy();

      await expect
        .poll(async () => (await listRows(page, renamed)).some((row) => String(row.id) === String(id)), { timeout: 20000 })
        .toBe(false);
      id = undefined;
    } finally {
      await deleteRow(page, id);
    }
  });

  test('新增表单不出现服务器自动填充的审计字段', async ({ page }) => {
    await page.goto(pagePath);
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });

    await page.locator('[data-role="add"], [data-role="header-add"]').click();
    const dialog = page.locator('.cube-form-surface:visible');
    await expect(dialog.locator('.fmc-field').first()).toBeVisible({ timeout: 20000 });

    // 这些字段由拦截器在保存时自动写入，出现在新增表单会因非空约束把用户卡死
    for (const name of ['CreateUserId', 'CreateTime', 'CreateIP', 'UpdateUserId', 'UpdateTime', 'UpdateIP']) {
      await expect(page.locator(`#fmc-${name}`)).toHaveCount(0);
    }

    await dialog.locator('.fsf-actions .el-button').first().click();
    // 表单渲染后关闭需要确认放弃修改
    const discard = page.locator('.el-message-box').last();
    if (await discard.isVisible().catch(() => false)) {
      await discard.locator('.el-button--primary').click();
    }
    await expect(dialog).toBeHidden({ timeout: 10000 });
  });

  test('用户：搜索不存在的关键字显示空状态而不是白屏', async ({ page }) => {
    await page.goto(pagePath);
    await expect(page.locator('.cube-table')).toBeVisible({ timeout: 20000 });

    await search(page, `__no_such_user_${Date.now()}`);
    // 通知铃铛也有 el-empty，必须限定在表格区域内取可见的空状态
    await page.locator('.ctg .el-table__empty-text:visible, .ctg .el-table__empty-block:visible').first().waitFor({ state: 'visible', timeout: 20000 });
    await expect(page.locator('.cube-table')).toBeVisible();
  });
});
