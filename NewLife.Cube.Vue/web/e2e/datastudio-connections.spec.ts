/**
 * 数据工坊 E2E：数据连接卡片、自动连接测试与不可删除、手工 SQLite 连接全生命周期。
 *
 * 覆盖：
 * - 自动同步连接 Cube/Log/Membership 以卡片展示；「测试连接」成功；删除按钮禁用（不可删除）；
 * - 搜索过滤卡片；
 * - 新建 E2E 手工 SQLite 连接（连接串指向隔离库 Cube.db）→ 测试成功 → 编辑显示名 → 删除；
 * - 连接串不回显、不落列表响应（页面正文与列表响应都不出现明文片段）。
 */
import { test, expect, type APIRequestContext, type Locator, type Page } from '@playwright/test';
import fs from 'node:fs';
import path from 'node:path';
import { adminToken, apiData, createApiContext, rawApi, tryApi } from './datastudio-helpers';

test.use({ locale: 'zh-CN' });
test.describe.configure({ mode: 'serial' });

const stamp = Date.now();
const manualName = `E2E_Manual_${stamp}`;
const manualDisplay = `E2E手工连接_${stamp}`;
const manualDisplayEdited = `E2E手工连接_已改_${stamp}`;
// 每个用例自己创建一个独占的临时 SQLite 文件，不依赖 7199 开发库或 demo 数据
const connDir = path.join('C:\\X\\NewLife.Cube', '.tmp', 'datastudio-e2e');
const connFile = path.join(connDir, `E2E_Conn_${stamp}.db`);
const connFileBase = path.basename(connFile);
const connectionString = `${connFile.replace(/\\/g, '/')};provider=sqlite`;

let api: APIRequestContext;
let token: string;
let cubeId = 0;
let manualId = 0;

function connCard(page: Page, keyword: string): Locator {
  return page.locator('.ds-conn-card').filter({ hasText: keyword }).first();
}

function formItem(dialog: Locator, label: string): Locator {
  return dialog.locator('.el-form-item').filter({ has: dialog.page().locator('.el-form-item__label', { hasText: label }) }).first();
}

test.beforeAll(async () => {
  api = await createApiContext();
  token = await adminToken(api);
  const databases = await apiData<Array<{ id: number; name: string; isManual: boolean }>>(
    api,
    token,
    'get',
    '/api/DataStudio/StudioDatabase?pageSize=100',
  );
  for (const name of ['Cube', 'Log', 'Membership']) {
    expect(databases.some((db) => db.name === name), `应存在自动同步连接 ${name}`).toBeTruthy();
  }
  cubeId = databases.find((db) => db.name === 'Cube')!.id;
});

test.afterAll(async () => {
  if (manualId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioDatabase/${manualId}`);
  for (const suffix of ['', '-wal', '-shm', '-journal']) {
    try {
      fs.rmSync(`${connFile}${suffix}`, { force: true });
    } catch {
      // 忽略清理失败
    }
  }
  await api?.dispose();
});

test('自动连接：Cube/Log/Membership 卡片、测试连接成功、删除按钮不可用', async ({ page }) => {
  await page.goto('/DataStudio/StudioDatabase');
  await expect(page.locator('.ds-page')).toBeVisible({ timeout: 30000 });
  await expect(page.locator('.ds-conn-card').first()).toBeVisible({ timeout: 30000 });

  for (const name of ['Cube', 'Log', 'Membership']) {
    const card = connCard(page, name);
    await expect(card, `应显示自动连接 ${name} 的卡片`).toBeVisible({ timeout: 20000 });
    await expect(card.locator('.ds-conn-tags')).toContainText('自动同步');
    await expect(card.locator('.ds-conn-tags')).not.toContainText('手工连接');
    // 自动同步连接由配置中心管理：删除按钮为禁用状态，不存在可用的「删除连接」按钮
    const locked = card.locator('button[aria-label="自动同步连接不可删除"]');
    await expect(locked).toBeVisible();
    await expect(locked).toBeDisabled();
    await expect(card.locator('button[aria-label="删除连接"]')).toHaveCount(0);
    await expect(card.getByRole('button', { name: '测试连接', exact: true })).toBeVisible();
  }

  // Cube 自动连接测试连接成功（接口真实返回 success，UI 显示连接正常）
  const cubeCard = connCard(page, 'Cube');
  const testResponsePromise = page.waitForResponse(
    (r) => r.url().includes(`/api/DataStudio/StudioDatabase/${cubeId}/test`) && r.request().method() === 'POST',
    { timeout: 30000 },
  );
  await cubeCard.getByRole('button', { name: '测试连接', exact: true }).click();
  const testResponse = await testResponsePromise;
  expect(testResponse.ok(), '测试连接接口应成功').toBeTruthy();
  const testBody = await testResponse.json();
  expect(testBody.code).toBe(0);
  expect(testBody.data?.success, `自动连接 Cube 应测试成功: ${JSON.stringify(testBody).slice(0, 200)}`).toBe(true);
  const success = cubeCard.locator('.ds-conn-test-result.is-success');
  await expect(success).toBeVisible({ timeout: 20000 });
  await expect(success).toContainText('连接正常');

  // 关键字搜索可过滤卡片
  const search = page.locator('.ds-conn-search input').first();
  await expect(search).toBeVisible();
  await search.fill('Cube');
  await expect(page.locator('.ds-conn-card')).toHaveCount(1);
  await expect(connCard(page, 'Cube')).toBeVisible();
  await search.fill('');
  await expect(page.locator('.ds-conn-card').filter({ hasText: 'Membership' })).toBeVisible({ timeout: 20000 });

  // 自动同步分类只显示自动连接
  await page.locator('.ds-conn-toolbar .ds-seg-btn', { hasText: '自动同步' }).click();
  await expect(page.locator('.ds-conn-toolbar .ds-seg-btn', { hasText: '自动同步' })).toHaveClass(/is-active/);
  expect(await page.locator('.ds-conn-card').count()).toBeGreaterThanOrEqual(3);
  await expect(page.locator('.ds-conn-card').filter({ hasText: '手工连接' })).toHaveCount(0);
  await page.locator('.ds-conn-toolbar .ds-seg-btn', { hasText: /^全部/ }).click();
});

test('手工 SQLite 连接：创建 → 测试成功 → 编辑 → 删除（清理）', async ({ page }) => {
  try {
    fs.mkdirSync(connDir, { recursive: true });
    fs.writeFileSync(connFile, Buffer.alloc(0));
    await page.goto('/DataStudio/StudioDatabase');
    await expect(page.locator('.ds-conn-card').first()).toBeVisible({ timeout: 30000 });

    // 新建连接
    await page.locator('.ds-page-actions').getByRole('button', { name: '新建连接', exact: true }).click();
    const dialog = page.locator('.el-dialog:visible');
    await expect(dialog).toBeVisible({ timeout: 10000 });
    await expect(dialog).toContainText('新建数据连接');
    // 默认即手工连接；如默认不是则显式选择
    const manualRadio = dialog.locator('.el-radio-button', { hasText: '手工连接' });
    if (!(await manualRadio.locator('input').isChecked().catch(() => false))) {
      await manualRadio.click();
    }
    await formItem(dialog, '连接名').locator('input').fill(manualName);
    await formItem(dialog, '显示名').locator('input').fill(manualDisplay);
    await formItem(dialog, '数据库类型').locator('.el-select').click();
    const sqliteOption = page.locator('.el-select-dropdown__item:visible', { hasText: 'SQLite' }).first();
    await expect(sqliteOption).toBeVisible({ timeout: 10000 });
    await sqliteOption.click();
    await formItem(dialog, '连接字符串').locator('input').fill(connectionString);
    await expect(formItem(dialog, '连接字符串').locator('input')).toHaveValue(connectionString);

    const createPromise = page.waitForResponse(
      (r) => r.url().endsWith('/api/DataStudio/StudioDatabase') && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await dialog.getByRole('button', { name: '保存连接', exact: true }).click();
    const createResponse = await createPromise;
    expect(createResponse.ok(), '新建连接接口应成功').toBeTruthy();
    const createBody = await createResponse.json();
    expect(createBody.code, JSON.stringify(createBody).slice(0, 300)).toBe(0);
    manualId = createBody.data?.id;
    expect(manualId, '新建连接应返回主键').toBeTruthy();
    expect(createBody.data?.isManual).toBe(true);
    expect(createBody.data?.dbType).toBe('SQLite');
    const sentPayload = createResponse.request().postDataJSON() as Record<string, unknown>;
    expect(sentPayload.IsManual).toBe(true);
    expect(sentPayload.DbType).toBe('SQLite');
    expect(String(sentPayload.ConnectionString)).toContain(connFileBase);
    await expect(dialog).toBeHidden({ timeout: 20000 });

    // 卡片出现并显示手工连接标记；连接串不回显
    const card = connCard(page, manualName);
    await expect(card).toBeVisible({ timeout: 20000 });
    await expect(card.locator('.ds-conn-name')).toHaveText(manualDisplay);
    await expect(card.locator('.ds-conn-tags')).toContainText('手工连接');
    await expect(card).toContainText('连接串已加密保存');
    const pageText = await page.locator('body').innerText();
    expect(pageText).not.toContain('provider=sqlite');
    expect(pageText).not.toContain(connFileBase);

    // 测试连接成功
    const testPromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioDatabase/${manualId}/test`) && r.request().method() === 'POST',
      { timeout: 30000 },
    );
    await card.getByRole('button', { name: '测试连接', exact: true }).click();
    const testResponse = await testPromise;
    const testBody = await testResponse.json();
    expect(testResponse.ok()).toBeTruthy();
    expect(testBody.data?.success, `手工 SQLite 连接应测试成功: ${JSON.stringify(testBody).slice(0, 200)}`).toBe(true);
    await expect(card.locator('.ds-conn-test-result.is-success')).toBeVisible({ timeout: 20000 });
    await expect(card.locator('.ds-conn-test-result.is-success')).toContainText('连接正常');

    // 编辑：连接串不回显，只改显示名
    await card.locator('button[aria-label="编辑连接"]').click();
    const editDialog = page.locator('.el-dialog:visible');
    await expect(editDialog).toBeVisible({ timeout: 10000 });
    await expect(editDialog).toContainText('编辑数据连接');
    await expect(formItem(editDialog, '连接字符串').locator('input')).toHaveValue('');
    // 手工连接的连接名可编辑，自动同步连接才只读；这里确认回填了原连接名
    await expect(formItem(editDialog, '连接名').locator('input')).toHaveValue(manualName);
    await formItem(editDialog, '显示名').locator('input').fill(manualDisplayEdited);
    const updatePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioDatabase/${manualId}`) && r.request().method() === 'PUT',
      { timeout: 30000 },
    );
    await editDialog.getByRole('button', { name: '保存修改', exact: true }).click();
    const updateResponse = await updatePromise;
    expect(updateResponse.ok(), '编辑连接接口应成功').toBeTruthy();
    const updatePayload = updateResponse.request().postDataJSON() as Record<string, unknown>;
    expect(String(updatePayload.DisplayName)).toBe(manualDisplayEdited);
    expect(updatePayload.ConnectionString, '未填写新连接串时不应覆盖已保存密文').toBeUndefined();
    await expect(editDialog).toBeHidden({ timeout: 20000 });
    await expect(connCard(page, manualName).locator('.ds-conn-name')).toHaveText(manualDisplayEdited, { timeout: 20000 });

    // 接口回查：显示名已更新，仍为手工 SQLite，列表响应不包含连接串明文
    const listed = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/StudioDatabase?q=${encodeURIComponent(manualName)}&pageSize=20`,
    );
    const row = (listed ?? []).find((db) => String(db.name) === manualName);
    expect(row, '接口应能查到手工连接').toBeTruthy();
    expect(String(row!.displayName)).toBe(manualDisplayEdited);
    expect(row!.isManual).toBe(true);
    expect(row!.dbType).toBe('SQLite');
    expect(JSON.stringify(row)).not.toContain(connFileBase);

    // 删除：确认弹窗后卡片消失、接口不再返回
    await connCard(page, manualName).locator('button[aria-label="删除连接"]').click();
    const confirm = page.locator('.el-message-box:visible');
    await expect(confirm).toBeVisible({ timeout: 10000 });
    await expect(confirm).toContainText('删除数据连接');
    const deletePromise = page.waitForResponse(
      (r) => r.url().includes(`/api/DataStudio/StudioDatabase/${manualId}`) && r.request().method() === 'DELETE',
      { timeout: 30000 },
    );
    await confirm.locator('.el-message-box__btns .el-button--primary').click();
    const deleteResponse = await deletePromise;
    expect(deleteResponse.ok(), '删除连接接口应成功').toBeTruthy();
    await expect(page.locator('.ds-conn-card').filter({ hasText: manualName })).toHaveCount(0, { timeout: 20000 });
    const gone = await rawApi(api, token, 'get', `/api/DataStudio/StudioDatabase/${manualId}`);
    expect(gone.body.code, '连接删除后按编号查询应返回业务错误').not.toBe(0);
    const after = await apiData<Array<Record<string, unknown>>>(
      api,
      token,
      'get',
      `/api/DataStudio/StudioDatabase?q=${encodeURIComponent(manualName)}&pageSize=20`,
    );
    expect((after ?? []).filter((db) => String(db.name) === manualName).length).toBe(0);
    manualId = 0;
  } finally {
    if (manualId) await tryApi(api, token, 'delete', `/api/DataStudio/StudioDatabase/${manualId}`);
    for (const suffix of ['', '-wal', '-shm', '-journal']) {
      try {
        fs.rmSync(`${connFile}${suffix}`, { force: true });
      } catch {
        // 忽略清理失败
      }
    }
  }
});
