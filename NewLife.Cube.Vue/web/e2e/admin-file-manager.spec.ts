import fs from 'node:fs';
import { test, expect, type APIRequestContext, type Page, type Request } from '@playwright/test';

/**
 * 文件管理页的核心体验回归：一次取数进入页面、目录树带图标按需展开、目录动作不误显示压缩，
 * 以及新建/上传/重命名/删除通过真实后端完成。测试数据统一使用 E2E_FM_ 前缀并在结束时清理。
 */
const apiBase = process.env.PLAYWRIGHT_API_URL || 'https://localhost:7116';

async function setFileManager(page: Page, enabled: boolean) {
  const res = await page.request.get(`${apiBase}/api/Admin/Cube`, { ignoreHTTPSErrors: true });
  const body = await res.json();
  const model = body?.data ?? {};
  model.enableFileManager = enabled;

  const put = await page.request.put(`${apiBase}/api/Admin/Cube`, {
    data: model,
    ignoreHTTPSErrors: true,
  });
  expect(put.ok()).toBeTruthy();
}

async function deleteDirectory(request: APIRequestContext, name: string) {
  if (!name) return;
  await request
    .post(`${apiBase}/api/Admin/File/Delete`, {
      params: { r: name },
      ignoreHTTPSErrors: true,
    })
    .catch(() => undefined);
}

function escapeRegex(value: string) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function rowByName(page: Page, name: string) {
  return page.locator('.file-table .el-table__body tr').filter({ hasText: name }).first();
}

function treeLabel(page: Page, name: string) {
  return page
    .locator('.directory-node__label')
    .filter({ hasText: new RegExp(`^${escapeRegex(name)}$`) });
}

function treeNode(page: Page, name: string) {
  return treeLabel(page, name).locator('xpath=ancestor::div[contains(@class,"directory-node")][1]');
}

function isFileListRequest(request: Request) {
  return request.method() === 'GET' && /\/api\/Admin\/File(?:\?|$)/.test(request.url());
}

async function createFolder(page: Page, name: string) {
  await page.locator('[data-cy="file-mkdir"]').click();
  const box = page.locator('.el-message-box');
  await expect(box).toBeVisible();
  await box.locator('input').fill(name);
  await box.locator('.el-message-box__btns .el-button--primary').click();
  await expect(box).toBeHidden({ timeout: 10000 });
  await expect(rowByName(page, name)).toBeVisible({ timeout: 15000 });
}

test.describe.configure({ mode: 'serial' });

test.describe('文件管理页面体验', () => {
  test('进入页面只请求一次，目录带图标且列表完整适配桌面宽度', async ({ page }) => {
    const name = `E2E_FM_${Date.now()}_layout`;
    const requests: string[] = [];
    page.on('request', (req) => {
      if (isFileListRequest(req)) requests.push(req.url());
    });

    await setFileManager(page, true);
    try {
      await page.goto('/Admin/File');
      await expect(page.locator('.file-manager-page')).toBeVisible({ timeout: 20000 });
      await expect(page.locator('.file-list')).toBeVisible({ timeout: 20000 });
      await page.waitForTimeout(400);
      expect(requests).toHaveLength(1);

      const nodes = page.locator('.directory-node__label');
      expect(await nodes.count()).toBeGreaterThan(0);
      expect(await page.locator('.directory-node__icon svg').count()).toBe(await nodes.count());
      await expect(page.locator('.directory-node.is-current .directory-node__label')).toHaveCount(
        1,
      );

      const scroller = page.locator('.file-table .el-scrollbar__wrap');
      if (await scroller.count()) {
        const overflow = await scroller.first().evaluate((el) => el.scrollWidth - el.clientWidth);
        expect(overflow).toBeLessThanOrEqual(1);
      }
      await expect(page.locator('.file-table .el-table__header')).toContainText(/类型|Type/);

      await createFolder(page, name);
      const row = rowByName(page, name);
      await expect(row.locator('.file-name--dir .file-name__text')).toHaveText(name);
      await expect(row.locator('.el-table__cell').nth(1)).toHaveText('—');
      await expect(row.locator('[data-action="compress"]')).toHaveCount(0);
      await expect(row.locator('[data-action="copy"]')).toHaveCount(1);
      await expect(row.locator('[data-action="move"]')).toHaveCount(1);
      await expect(row.locator('[data-action="rename"]')).toHaveCount(1);
      await expect(row.locator('[data-action="delete"]')).toHaveCount(1);
      await expect(treeLabel(page, name)).toBeVisible();
    } finally {
      await deleteDirectory(page.request, name);
      await setFileManager(page, false);
    }
  });

  test('目录树按图标展开并在右侧浏览内容，目录内新建、上传、重命名、删除均可用', async ({
    page,
  }) => {
    const stamp = Date.now();
    const parent = `E2E_FM_${stamp}_tree`;
    const child = 'Child';
    const renamed = 'ChildRenamed';
    let parentCreated = false;

    await setFileManager(page, true);
    try {
      await page.goto('/Admin/File');
      await expect(page.locator('.file-manager-page')).toBeVisible({ timeout: 20000 });
      await expect(page.locator('.file-list')).toBeVisible({ timeout: 20000 });

      await createFolder(page, parent);
      parentCreated = true;

      // 点击右侧目录名进入目录，只更新本页状态；目录树同步高亮
      await rowByName(page, parent).locator('.file-name--dir').click();
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(parent);
      await expect(treeNode(page, parent)).toHaveClass(/is-current/);
      await expect(page.locator('button.file-name--parent')).toBeVisible();

      await createFolder(page, child);
      await expect(treeLabel(page, child)).toBeVisible();

      // 通过页面真实上传一个文件，验证上传对话框默认当前目录且刷新后文件出现
      await page.getByRole('button', { name: /上传文件|Upload file/ }).click();
      const dialog = page.locator('.el-dialog:visible');
      await expect(dialog).toBeVisible();
      await dialog.locator('input[type="file"]').setInputFiles({
        name: 'note.txt',
        mimeType: 'text/plain',
        buffer: Buffer.from('hello file manager'),
      });
      await dialog.locator('.el-dialog__footer .el-button--primary').click();
      await expect(dialog).toBeHidden({ timeout: 15000 });
      const fileRow = rowByName(page, 'note.txt');
      await expect(fileRow).toBeVisible({ timeout: 15000 });
      await expect(fileRow.locator('[data-action="download"]')).toHaveCount(1);
      await expect(fileRow.locator('[data-action="more"]')).toHaveCount(1);
      await expect(fileRow.locator('[data-action="compress"]')).toHaveCount(0);

      // 文件的附加动作收在“更多”中，且压缩仍可用
      await fileRow.locator('[data-action="more"]').click();
      const menu = page.locator('.el-dropdown-menu:visible');
      await expect(menu).toBeVisible();
      await expect(menu.locator('[data-action="compress"]')).toHaveCount(1);
      await expect(menu.locator('[data-action="copy"]')).toHaveCount(1);
      await expect(menu.locator('[data-action="move"]')).toHaveCount(1);
      await expect(menu.locator('[data-action="rename"]')).toHaveCount(1);
      await expect(menu.locator('[data-action="delete"]')).toHaveCount(1);
      await page.locator('.file-card .card-header').click();
      await expect(menu).toBeHidden();

      // 下载走真实二进制接口，内容与上传的一致
      const downloadPromise = page.waitForEvent('download', { timeout: 15000 });
      await fileRow.locator('[data-action="download"]').click();
      const download = await downloadPromise;
      expect(download.suggestedFilename()).toBe('note.txt');
      const downloadPath = await download.path();
      expect(downloadPath).toBeTruthy();
      expect(fs.readFileSync(downloadPath!, 'utf8')).toBe('hello file manager');

      // 复制到子目录：先去剪贴板，再进入子目录粘贴；子目录中能看到副本
      await fileRow.locator('[data-action="more"]').click();
      await page.locator('.el-dropdown-menu:visible [data-action="copy"]').click();
      await expect(page.locator('[data-cy="file-paste"]')).toBeVisible();
      await rowByName(page, child).locator('.file-name--dir').click();
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(child);
      await page.locator('[data-cy="file-paste"]').click();
      await expect(rowByName(page, 'note.txt')).toBeVisible({ timeout: 15000 });

      // 返回父目录，压缩刚上传的文件并验证归档重命名结果
      await page.locator('button.file-name--parent').click();
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(parent);
      await rowByName(page, 'note.txt').locator('[data-action="more"]').click();
      await page.locator('.el-dropdown-menu:visible [data-action="compress"]').click();
      const archiveRow = page
        .locator('.file-table .el-table__body tr')
        .filter({ hasText: /^note\.txt_\d{14}\.zip/ })
        .first();
      await expect(archiveRow).toBeVisible({ timeout: 15000 });
      await expect(archiveRow.locator('[data-action="decompress"]')).toHaveCount(1);

      // 回到根目录：树仍保留根目录的分支，不重建为当前目录的子项列表
      await page.locator('.directory-node.is-root .directory-node__label').click();
      await expect(page.locator('.directory-node.is-root')).toHaveClass(/is-current/);
      await expect(rowByName(page, parent)).toBeVisible();

      // 再点击根目录下已加载的父目录：只发一次列表请求，右侧切换为目录内容
      const treeRequests: string[] = [];
      const listener = (req: Request) => {
        if (isFileListRequest(req)) treeRequests.push(req.url());
      };
      page.on('request', listener);
      await treeLabel(page, parent).click();
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(parent);
      await expect(rowByName(page, 'note.txt')).toBeVisible();
      await page.waitForTimeout(300);
      page.off('request', listener);
      expect(treeRequests).toHaveLength(1);
      expect(treeRequests[0]).toContain(encodeURIComponent(parent));

      // 点击目录标签是展开并浏览，不是离开当前页面；根目录及兄弟目录仍保留在树中
      await expect(page).toHaveURL(/\/Admin\/File(?:\?|$)/);
      await expect(page.locator('.directory-node.is-root')).toBeVisible();
      await expect(treeLabel(page, parent)).toBeVisible();
      await expect(treeLabel(page, child)).toBeVisible();
      await expect(treeNode(page, parent)).toHaveClass(/is-current/);
      const parentItem = treeLabel(page, parent).locator('xpath=ancestor::li[@role="treeitem"]');
      await expect(parentItem).toHaveAttribute('aria-expanded', 'true');

      // 展开箭头可以单独收起/展开，不会改变右侧当前目录
      await treeNode(page, parent).locator('.directory-node__toggle').click();
      await expect(treeLabel(page, child)).toHaveCount(0);
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(parent);
      await treeNode(page, parent).locator('.directory-node__toggle').click();
      await expect(treeLabel(page, child)).toBeVisible();
      await expect(page.locator('.file-breadcrumb__current')).toHaveText(parent);

      // 重命名子目录：右侧列表与左侧树同时更新
      await rowByName(page, child).locator('[data-action="rename"]').click();
      const prompt = page.locator('.el-message-box');
      await expect(prompt).toBeVisible();
      await prompt.locator('input').fill(renamed);
      await prompt.locator('.el-message-box__btns .el-button--primary').click();
      await expect(prompt).toBeHidden({ timeout: 10000 });
      await expect(rowByName(page, renamed)).toBeVisible({ timeout: 15000 });
      await expect(treeLabel(page, renamed)).toBeVisible();
      await expect(treeLabel(page, child)).toHaveCount(0);

      // 删除子目录：目录树同步移除
      await rowByName(page, renamed).locator('[data-action="delete"]').click();
      const confirm = page.locator('.el-message-box');
      await expect(confirm).toBeVisible();
      await confirm.locator('.el-message-box__btns .el-button--primary').click();
      await expect(confirm).toBeHidden({ timeout: 10000 });
      await expect(treeLabel(page, renamed)).toHaveCount(0, { timeout: 15000 });
      await expect(rowByName(page, renamed)).toHaveCount(0);

      // 返回上级后删除根目录下的测试父目录，完成真实清理
      await page.locator('button.file-name--parent').click();
      await expect(page.locator('.directory-node.is-root')).toHaveClass(/is-current/);
      await rowByName(page, parent).locator('[data-action="delete"]').click();
      const parentConfirm = page.locator('.el-message-box');
      await expect(parentConfirm).toBeVisible();
      await parentConfirm.locator('.el-message-box__btns .el-button--primary').click();
      await expect(parentConfirm).toBeHidden({ timeout: 10000 });
      await expect(treeLabel(page, parent)).toHaveCount(0, { timeout: 15000 });
      parentCreated = false;
    } finally {
      if (parentCreated) await deleteDirectory(page.request, parent);
      await setFileManager(page, false);
    }
  });
});
