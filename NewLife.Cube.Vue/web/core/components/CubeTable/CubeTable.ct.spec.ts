/**
 * CubeTable 组件视觉回归（CT）
 *
 * 走共享 gallery：`?story=<id>` 深链挂载变体，`toHaveScreenshot()` 做像素基线。
 * 基线目录 `*-snapshots/` 已被 .gitignore 忽略（本机首次运行自动生成并通过）。
 *
 * 每个变体除了截图，还钉一句「用户能不能做成这件事」的行为断言，
 * 避免只有像素、没有语义。
 *
 * 运行：pnpm test:ct   或   npx playwright test --config playwright-ct.config.ts CubeTable
 * 更新基线：pnpm test:ct:update
 */
import { test, expect, type Page } from '@playwright/test';

const GALLERY = process.env.CT_BASE_URL || `http://127.0.0.1:${process.env.CT_PORT || 5190}/`;

declare global {
  interface Window {
    mountStory: (id: string, props?: Record<string, unknown>) => void;
    setStoryProps: (patch: Record<string, unknown>) => void;
    unmountStory: () => void;
  }
}

/** 打开变体并等首查落地（表体出现行 / 或空态出现），避免截到 loading 中间帧 */
async function openStory(page: import('@playwright/test').Page, id: string) {
  await page.goto(`${GALLERY}?story=${encodeURIComponent(id)}`);
  // gallery 的 #gallery-nav 在 ?story= 深链下是空壳，但样式仍占位并拦截指针事件，
  // 组件区域在它下面 → 点击全部超时。它不属于被测组件，直接摘掉。
  await page.evaluate(() => document.getElementById('gallery-nav')?.remove());
  await page.waitForSelector('.cube-table');
  await page.waitForFunction(() => {
    const root = document.querySelector('.cube-table');
    if (!root) return false;
    // 首查完成=遮罩消失；有数据看表体行，没数据/失败看空态文案
    if (root.querySelector('.el-loading-mask')) return false;
    return (
      !!root.querySelector('.el-table__row') ||
      !!root.querySelector('.el-table__empty-text') ||
      !!root.querySelector('.ctp-total')
    );
  });
  await page.waitForTimeout(250);
}

const table = (page: import('@playwright/test').Page) => page.locator('.cube-table');

test('默认态-完整列表页结构', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  // 自上而下：独立筛选卡 → 表格卡内「工具栏 → 表格 → 分页」
  await expect(page.locator('.cube-table > .ct-panel')).toBeVisible();
  // 筛选卡独立在表格卡上方，不再和工具栏/表格共用外框
  await expect(page.locator('.cube-table > .ct-filter > .cts-wrap')).toBeVisible();
  await expect(page.locator('.ct-panel .cts-wrap')).toHaveCount(0);
  await expect(page.locator('.ct-filter .ctt')).toHaveCount(0);
  // 操作栏已合并进工具栏，不再是独立一行
  await expect(page.locator('.ct-panel .ctt .cta.cta--inline')).toBeVisible();
  await expect(page.locator('.ct-panel .ctt [data-role="advanced"]')).toBeVisible();
  // 导入导出只收在高级菜单里，页头和工具栏不另摆常驻按钮
  await expect(page.locator('[data-role="header-import"]')).toHaveCount(0);
  await expect(page.locator('[data-role="toolbar-import"]')).toHaveCount(0);
  await expect(page.locator('[data-role="toolbar-export"]')).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '导入', exact: true })).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '导出', exact: true })).toHaveCount(0);
  // 未勾选时不渲染批量条
  await expect(page.locator('[data-role="batch-bar"]')).toHaveCount(0);

  // 值集列翻成标签（不是码值）、布尔列是开关、日期列已格式化、空值给占位
  const firstRow = table(page).locator('.el-table__row').first();
  await expect(firstRow).toContainText('注塑机 A');
  // Status=1 → 值集标签「启用」必须出现在这一行（只写 toContainText 会被同名列头混过去）
  // 断言取中文标签：ct/mocks/lovStore.ts 的值集桩是 草稿/启用/禁用（与 ct/main.ts 钉 zh-CN 一致），
  // 显示标签而非码值 '1' 才证明「码值→标签」这条翻译链路真的走了。
  await expect(firstRow).toContainText('启用');
  await expect(table(page).locator('.el-table__row').nth(1)).toContainText('禁用');
  await expect(table(page).locator('.el-table__row').nth(2)).toContainText('草稿');
  await expect(firstRow).toContainText('2026-10-19 08:30:00');
  await expect(firstRow).toContainText('2026-10-18');
  await expect(firstRow).toContainText('—');
  // 数值 0 必须显示成 0，不能当空值吞掉
  await expect(table(page).locator('.el-table__row').nth(1)).toContainText('0');
  // 分页栏口径：左「共 N 条」，右分页器 + 每页条数
  await expect(page.locator('.ctp-total')).toHaveText('共 3 条');
  await expect(page.locator('.ctp-group .el-pagination')).toBeVisible();
  await expect(table(page)).toHaveScreenshot();
});

test('只读态-写入口全部消失', async ({ page }) => {
  await openStory(page, 'CubeTable/ReadOnly');

  await expect(table(page).getByRole('button', { name: '新增' })).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: /批量删除/ })).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '导入' })).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '导出' })).toHaveCount(0);
  await expect(table(page).locator('.el-table__row').first().getByRole('button', { name: '删除' })).toHaveCount(0);
  // 查询类动作不受只读影响：导出收在高级菜单里
  await page.locator('[data-role="advanced"]').click();
  await expect(page.getByRole('menuitem', { name: /导出 Excel/ })).toBeVisible();
  await expect(page.getByRole('menuitem', { name: '导入', exact: true })).toHaveCount(0);
  await expect(table(page)).toHaveScreenshot();
});

test('空态-暂无数据且操作栏仍在', async ({ page }) => {
  await openStory(page, 'CubeTable/Empty');

  await expect(table(page)).toContainText('暂无数据');
  await expect(table(page).locator('.el-table__row')).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '新增' })).toBeVisible();
  await expect(table(page)).toHaveScreenshot();
});

test('失败态-原因就地显示在空表格里', async ({ page }) => {
  await openStory(page, 'CubeTable/LoadFail');

  // 不再顶部弹错误条：失败原因直接落在表格空态里，用户不必在两处之间对号
  await expect(table(page).locator('.el-table__empty-text')).toContainText('元数据接口不可用（CT 桩）');
  await expect(page.locator('.ct-error')).toHaveCount(0);
  await expect(table(page)).toHaveScreenshot();
});

test('指标行-图标/环比/设置列齿轮与刷新', async ({ page }) => {
  await openStory(page, 'CubeTable/Metrics');

  const bar = page.locator('.ctt');
  await expect(bar.locator('.ctm-item')).toHaveCount(3);
  await expect(bar.locator('.ctm-item').nth(1)).toContainText('运行中');
  await expect(bar.locator('.ctm-item').nth(1)).toContainText('↑1');
  await expect(bar.locator('.ctm-divider')).toHaveCount(2);
  await expect(bar.locator('.ctm-icon')).toHaveCount(3);
  await expect(bar.locator('.ctcs-trigger')).toBeVisible();
  await expect(bar.locator('.ctt-controls .el-button').last()).toBeVisible();
  await expect(bar).toHaveScreenshot();
});

test('选中态-批量操作条出现', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await expect(page.locator('[data-role="batch-enable"]')).toHaveCount(0);
  await page.locator('.el-table__body .el-checkbox').first().click();
  const bar = page.locator('[data-role="batch-bar"]');
  await expect(bar).toBeVisible();
  await expect(bar).toContainText('已选 1 项');
  await expect(bar.locator('[data-role="batch-enable"]')).toBeVisible();
  await expect(bar.locator('[data-role="batch-disable"]')).toBeVisible();
  await expect(bar.locator('[data-role="batch-delete"]')).toBeVisible();
});

test('高级菜单-作为导入导出唯一入口，导出在前导入在后，删除全部无查询条件时置灰', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await expect(table(page).getByRole('button', { name: '导入', exact: true })).toHaveCount(0);
  await expect(table(page).getByRole('button', { name: '导出', exact: true })).toHaveCount(0);
  await page.locator('[data-role="advanced"]').click();
  const menu = page.getByRole('menu');
  const items = menu.getByRole('menuitem');
  // 导出最常用，Excel 排第一；导入在导出之后
  await expect(items.first()).toContainText('导出 Excel');
  await expect(menu.getByRole('menuitem', { name: '导入' })).toBeVisible();
  await expect(menu.getByRole('menuitem', { name: /导出 Csv/ })).toBeVisible();
  // 有数据时出现「删除全部」，但无查询条件时置灰（引擎与后端都会拒绝无条件删除）
  await expect(menu.getByRole('menuitem', { name: /删除全部/ })).toBeDisabled();
  // 未勾选时不出现「删除选中」
  await expect(menu.getByRole('menuitem', { name: /批量删除/ })).toHaveCount(0);
});

test('高级菜单-导出按所选格式下载，用户不必离开高级入口', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await page.locator('[data-role="advanced"]').click();
  const [excelDownload] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('menuitem', { name: '导出 Excel' }).click(),
  ]);
  expect(excelDownload.suggestedFilename()).toMatch(/\.xlsx$/);

  await page.locator('[data-role="advanced"]').click();
  const [csvDownload] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('menuitem', { name: '导出 Csv' }).click(),
  ]);
  expect(csvDownload.suggestedFilename()).toMatch(/\.csv$/);
});

test('搜索-收起态出前两个条件与动作格，展开后四列栅格', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  const search = page.locator('.cts-wrap');
  // 收起态：关键字 + 前两个条件 + 末尾动作格（查询/重置/更多）
  await expect(search.locator('.cts-item')).toHaveCount(2);
  await expect(search.locator('.cts-toggle')).toContainText('更多');
  await expect(search.locator('.cts-actions')).toHaveCount(1);
  await expect(search.locator('.cts-keyword-cell .cts-keyword')).toHaveCount(1);
  await expect(search).toHaveScreenshot();

  await search.locator('.cts-toggle').click();
  await expect(search.locator('.cts-item')).toHaveCount(6);
  await expect(search.locator('.cts-toggle')).toContainText('收起');
  // 四列栅格：DOM 格序 = 关键字 → 条件×N → 动作格
  const grid = search.locator('.cts-grid');
  // 中文 locale 下 getComputedStyle 用全角逗号分隔列表值，正则分隔符无关
  await expect(grid).toHaveCSS('grid-template-columns', /^\d+(\.\d+)?px[ ,，]*\d+(\.\d+)?px[ ,，]*\d+(\.\d+)?px[ ,，]*\d+(\.\d+)?px$/);
  await expect(grid.locator('> *').first()).toHaveClass(/cts-keyword-cell/);
  await expect(grid.locator('> *').last()).toHaveClass(/cts-cell--end/);
  await expect(grid.locator('> .cts-keyword-cell .cts-keyword')).toBeVisible();
  await expect(grid.locator('> .cts-cell--end').getByRole('button', { name: '查询' })).toBeVisible();
  // 关键字在最左、条件居中、动作格在最右
  const box = (sel: string) => grid.locator(sel).boundingBox().then((b) => ({ x: b!.x, y: Math.round(b!.y), width: b!.width }));
  const keywordBox = await box('> .cts-keyword-cell');
  const endBox = await box('> .cts-cell--end');
  const firstItemBox = await box('> .cts-item >> nth=0');
  expect(endBox.y).toBeGreaterThanOrEqual(firstItemBox.y);
  expect(keywordBox.x).toBeLessThan(firstItemBox.x);
  expect(endBox.x + endBox.width).toBeGreaterThan(firstItemBox.x + firstItemBox.width);
  await expect(search).toHaveScreenshot();
});

test('搜索-只有一个条件时也是同一套一体式栏', async ({ page }) => {
  await openStory(page, 'CubeTable/OneFilter');

  const search = page.locator('.cts-wrap');
  // 收起态就把唯一条件露在第一行
  await expect(search.locator('.cts-item')).toHaveCount(1);
  await search.locator('.cts-toggle').click();
  await expect(search.locator('.cts-item')).toHaveCount(1);
  await expect(search).toHaveScreenshot();
});

test('新增弹窗-字段控件与必填标记', async ({ page }) => {
  await openStory(page, 'CubeTable/FormDialog');

  const dialog = page.locator('.cube-form-surface');
  await expect(dialog).toBeVisible();
  await expect(dialog).toContainText('新增');
  await expect(dialog).toContainText('名称');
  // 必填口径来自 fieldControl.isRequiredField：名称 required:true → 带星号（FormContent 的 .fmc-required）
  const nameItem = dialog.locator('.fmc-field').filter({ hasText: '名称' }).first();
  await expect(nameItem.locator('.fmc-required')).toHaveCount(1);
  await expect(dialog.getByRole('button', { name: '保存' })).toBeVisible();
  await expect(dialog).toHaveScreenshot();
});

test('行为-勾选后批量条出现且删除可用', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  // 未勾选时批量条不渲染
  await expect(page.locator('[data-role="batch-bar"]')).toHaveCount(0);

  await table(page).locator('.el-table__row').first().locator('.el-checkbox').click();
  const bar = page.locator('[data-role="batch-bar"]');
  await expect(bar).toBeVisible();
  await expect(bar).toContainText('已选 1 项');
  const batch = bar.locator('[data-role="batch-delete"]');
  await expect(batch).toBeEnabled();

  await batch.click();
  const confirmBox = page.locator('.el-message-box');
  await expect(confirmBox).toContainText('1 条');
  await confirmBox.getByRole('button', { name: '删除' }).click();
  await expect(table(page).locator('.el-table__row')).toHaveCount(2);
});

test('行为-关键字回车即查并收窄结果', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await page.locator('.cts-keyword input').fill('注塑机 B');
  await page.locator('.cts-keyword input').press('Enter');
  await expect(table(page).locator('.el-table__row')).toHaveCount(1);
  await expect(table(page)).toContainText('注塑机 B');

  // 展开后用重置清空关键字，回到三条
  await page.locator('.cts-toggle').click();
  await page.locator('.cts-actions').getByRole('button', { name: '重置' }).click();
  await expect(table(page).locator('.el-table__row')).toHaveCount(3);
});

test('行为-设置列可隐藏列并记住选择', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  const remarkHeader = page.getByRole('columnheader', { name: '备注' });
  await expect(remarkHeader).toBeVisible();

  await page.locator('.ctcs-trigger').click();
  // EP 的 el-checkbox 原生 input 是隐藏的，点 input 会「element is not visible」——点 label 文本
  await page.locator('.el-popover').filter({ hasText: '展示列' }).getByText('备注', { exact: true }).click();
  await expect(remarkHeader).toHaveCount(0);

  // localStorage 记忆（键按实体前缀分桶）
  const stored = await page.evaluate(() => localStorage.getItem('cube-table:columns:/api/Demo/Device'));
  expect(stored).toContain('"Remark":false');
});

test('行为-每页条数换档走独立下拉并回第 1 页', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await expect(page.locator('.ctp-total')).toHaveText('共 3 条');
  // 每页条数是独立下拉（与 MES 分页栏一致），不在 el-pagination 的 layout 里
  await expect(page.locator('.ctp-group .el-pagination .sizes')).toHaveCount(0);

  await page.locator('.ctp-size').click();
  await page.locator('.el-select-dropdown__item').filter({ hasText: '10 条/页' }).last().click();
  // EP 单选把选中文本渲染在 span 里（input 是搜索框，值为空），断言可见文本而不是 input value
  await expect(page.locator('.ctp-size')).toContainText('10 条/页');
  // 换档后引擎回第 1 页：页码高亮仍是第一页，三条数据也仍在一页内
  await expect(page.locator('.ctp-group .el-pager li.is-active')).toHaveText('1');
  await expect(table(page).locator('.el-table__row')).toHaveCount(3);
});

test('行为-行内删除先确认，取消不动数据', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await table(page).locator('.el-table__row').first().getByRole('button', { name: '删除' }).click();
  const confirmBox = page.locator('.el-message-box');
  await expect(confirmBox).toBeVisible();
  await confirmBox.getByRole('button', { name: '取消' }).click();
  await expect(table(page).locator('.el-table__row')).toHaveCount(3);

  await table(page).locator('.el-table__row').first().getByRole('button', { name: '删除' }).click();
  await confirmBox.getByRole('button', { name: '删除' }).click();
  await expect(table(page).locator('.el-table__row')).toHaveCount(2);
});

test('行为-行内编辑先取详情再回显', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');

  await table(page).locator('.el-table__row').first().getByRole('button', { name: '编辑' }).click();
  const dialog = page.locator('.cube-form-surface');
  await expect(dialog).toContainText('编辑');
  await expect(dialog.locator('input').first()).not.toHaveValue('');
});

test('行为-操作列超过 3 个动作收进更多', async ({ page }) => {
  await openStory(page, 'CubeTable/RowActions');

  const firstRow = table(page).locator('.el-table__row').first();
  // 内置两键 + 首个业务动作直接显示，第 4 个位置是「更多」；「复制」不铺在行里
  await expect(firstRow.getByRole('button', { name: '查看' })).toHaveCount(0);
  await expect(firstRow.getByRole('button', { name: '编辑' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '删除' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '归档' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '更多' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '复制' })).toHaveCount(0);
  await expect(table(page)).toHaveScreenshot();

  // 点开「更多」出现被收起的动作；点「复制」真触发回调（借新增弹窗作证）
  await firstRow.getByRole('button', { name: '更多' }).click();
  // 每行都挂了一个 popper（未展开的也在 DOM 里），必须限定到当前可见的那份
  const popper = page.locator('.el-dropdown__popper:visible');
  const menu = popper.locator('.el-dropdown-menu__item');
  await expect(menu.filter({ hasText: '复制' })).toBeVisible();
  await expect(popper).toHaveScreenshot();
  await menu.filter({ hasText: '复制' }).click();
  await expect(page.locator('.cube-form-surface')).toContainText('新增');
});

/** 操作列单元格的横向溢出量：>0 就是被 el-table 的 `.cell` 省略号吃掉了 */
async function actionCellOverflow(page: import('@playwright/test').Page, row = 0) {
  const cell = table(page).locator('.el-table__row').nth(row).locator('td').last().locator('.cell');
  return cell.evaluate((el) => el.scrollWidth - el.clientWidth);
}

/** 「操作」列表头宽度（fixed="right" 后仍是同一个表头行） */
async function actionColumnWidth(page: import('@playwright/test').Page) {
  return table(page)
    .locator('thead th')
    .last()
    .evaluate((el) => Math.round(el.getBoundingClientRect().width));
}

test('插槽动作-文字+图标：前 3 个直显，第 4 个进更多且回调可用', async ({ page }) => {
  await openStory(page, 'CubeTable/RowActionsSlotTextIcon');

  const firstRow = table(page).locator('.el-table__row').first();
  await expect(firstRow.getByRole('button', { name: '查看' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '编辑' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '复制' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '更多' })).toBeVisible();
  // 第 4 个不铺在行里
  await expect(firstRow.getByRole('button', { name: '归档' })).toHaveCount(0);
  // 实测宽度定列宽：内容不被裁成省略号
  expect(await actionCellOverflow(page)).toBeLessThanOrEqual(0);
  await expect(table(page)).toHaveScreenshot();

  await firstRow.getByRole('button', { name: '更多' }).click();
  const popper = page.locator('.el-dropdown__popper:visible');
  await expect(popper.getByRole('button', { name: '归档' })).toBeVisible();
  await expect(popper).toHaveScreenshot();
  // 下拉项是原按钮本体：点它仍走页面自己的回调（借新增弹窗作证）
  await popper.getByRole('button', { name: '归档' }).click();
  await expect(page.locator('.cube-form-surface')).toContainText('新增');
});

test('插槽动作-纯文字：显式 actionWidth 150 只作下限，实测更宽则撑开', async ({ page }) => {
  await openStory(page, 'CubeTable/RowActionsSlotText');

  // 复刻业务列表页：页面写死 150，列宽必须被撑到装得下 3 个文字按钮 + 「更多」
  const width = await actionColumnWidth(page);
  expect(width).toBeGreaterThan(150);
  expect(await actionCellOverflow(page)).toBeLessThanOrEqual(0);

  const firstRow = table(page).locator('.el-table__row').first();
  await expect(firstRow.getByRole('button', { name: '编辑' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '停用' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '删除' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '更多' })).toBeVisible();
  await expect(table(page)).toHaveScreenshot();

  await firstRow.getByRole('button', { name: '更多' }).click();
  await expect(page.locator('.el-dropdown__popper:visible').getByRole('button', { name: '归档' })).toBeVisible();
});

test('插槽动作-纯图标：无文字也能量宽，5 个收 2 个', async ({ page }) => {
  await openStory(page, 'CubeTable/RowActionsSlotIcon');

  const firstRow = table(page).locator('.el-table__row').first();
  await expect(firstRow.getByRole('button', { name: '查看' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '编辑' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '复制' })).toBeVisible();
  await expect(firstRow.getByRole('button', { name: '更多' })).toBeVisible();
  expect(await actionCellOverflow(page)).toBeLessThanOrEqual(0);
  await expect(table(page)).toHaveScreenshot();

  await firstRow.getByRole('button', { name: '更多' }).click();
  const popper = page.locator('.el-dropdown__popper:visible');
  await expect(popper.locator('.el-dropdown-menu__item')).toHaveCount(2);
  await expect(popper.getByRole('button', { name: '归档' })).toBeVisible();
  await expect(popper.getByRole('button', { name: '停用' })).toBeVisible();
});

test('滚动模型-表格填满宿主视口且只有表体内滚，展开筛选自适应', async ({ page }) => {
  await openStory(page, 'CubeTable/Default');
  // 较矮视口让 3 行数据溢出，从而能观测到「表体内滚」
  await page.setViewportSize({ width: 1280, height: 360 });
  // 模拟兑现契约的宿主：给挂载容器确定高度（真实由 WorkOrderLayout / TopMenu 提供）
  await page.evaluate(() => {
    const host = document.querySelector('.gal-preview') as HTMLElement | null;
    if (host) {
      host.style.height = '100vh';
      host.style.overflow = 'hidden';
    }
  });
  await page.waitForTimeout(300);

  const root = table(page);
  const vh = 360;

  // 页面不滚：文档滚动高度不超过视口
  await expect
    .poll(() => page.evaluate(() => document.documentElement.scrollHeight - window.innerHeight))
    .toBeLessThanOrEqual(1);

  // 表格填满：分页条底边落在视口内
  const ctBottom = await root.locator('.ctp').evaluate((el) => el.getBoundingClientRect().bottom);
  expect(ctBottom).toBeLessThanOrEqual(vh + 1);

  // 只有表体内滚：数据区内容高于可视区
  const overflow = await root
    .locator('.el-table__body-wrapper .el-scrollbar__wrap')
    .evaluate((el) => el.scrollHeight - el.clientHeight);
  expect(overflow).toBeGreaterThan(0);

  // 展开筛选：搜索在面板内变高 → 表格区变矮，分页仍在视口内（自适应）
  const tableBefore = await root.locator('.ct-table-wrap').evaluate((el) => el.clientHeight);
  await root.locator('.cts-toggle').click();
  await expect(root.locator('.cts-item')).not.toHaveCount(1);
  const tableAfter = await root.locator('.ct-table-wrap').evaluate((el) => el.clientHeight);
  const bottomAfter = await root.locator('.ctp').evaluate((el) => el.getBoundingClientRect().bottom);
  expect(tableAfter).toBeLessThan(tableBefore);
  expect(bottomAfter).toBeLessThanOrEqual(vh + 1);
});


test('标准列表演练-统计与分页使用同一查询，失败不把旧统计显示为零', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', error => errors.push(error.message));
  await openStory(page, 'CubeTable/Guide');
  const table = page.locator('.cube-table');
  await expect(table.locator('.ctm-list-caption').first()).toContainText('状态');
  await expect(table.locator('.ctm-value').first()).toHaveText('3');
  await expect(table.locator('.ctm-list-note').first()).toContainText('截至');
  await table.locator('.cts-keyword input').fill('示例任务 1');
  await page.getByRole('button', { name: /查询/ }).click();
  await expect(table.locator('.ctm-value').first()).toHaveText('1');
  await expect(table.locator('.el-table__body .el-table__row')).toHaveCount(1);
  await page.getByRole('button', { name: /重置/ }).click();
  await expect(table.locator('.ctm-value').first()).toHaveText('3');
  await expect(table.locator('.el-table__body .el-table__row')).toHaveCount(2);
  expect(errors).toEqual([]);
});

test('标准列表演练-列推荐与真实个人设置有区别，重置不改变查询结果', async ({ page }) => {
  await openStory(page, 'CubeTable/Guide');
  const table = page.locator('.cube-table');
  await expect(table.locator('.cte-view-recommendation')).toHaveCount(0);
  await table.getByTitle(/设置列/).click();
  const panel = page.locator('.el-popover:visible');
  await panel.locator('.ctcs-item').filter({ hasText: '编号' }).locator('input').click();
  await expect(table.locator('.cte-view-recommendation')).toBeVisible();
  await expect(table.locator('.el-table__body').first()).not.toContainText('编号');
  await panel.getByRole('button', { name: /恢复/ }).click();
  await expect(table.locator('.cte-view-recommendation')).toHaveCount(0);
  await page.getByTitle(/设置列/).click();
  await expect(table.locator('.ctm-value').first()).toHaveText('3');
});

test('标准列表演练-无写入角色无新增/复核入口，业务查询可用', async ({ page }) => {
  await openStory(page, 'CubeTable/Guide');
  const table = page.locator('.cube-table');
  const roles = page.getByRole('switch');
  await expect(table.getByRole('button', { name: /新增/ })).toBeVisible();
  await expect(table.getByRole('button', { name: '复核' }).first()).toBeVisible();
  await roles.click();
  await expect(table.getByRole('button', { name: /新增/ })).toHaveCount(0);
  await expect(table.getByRole('button', { name: '复核' })).toHaveCount(0);
  await expect(table.locator('.ctm-value').first()).toHaveText('3');
});

test('标准列表演练-三档密度作用于真实行高，刷新复用个人设置', async ({ page }) => {
  await openStory(page, 'CubeTable/Guide');
  const table = page.locator('.cube-table');
  const row = table.locator('.el-table__body .el-table__row').first();
  const density = page.locator('.gallery-density');
  await expect(row).toBeVisible();
  expect(await row.evaluate(el => el.getBoundingClientRect().height)).toBe(58);
  await density.click();
  expect(await row.evaluate(el => el.getBoundingClientRect().height)).toBe(44);
  await density.click();
  expect(await row.evaluate(el => el.getBoundingClientRect().height)).toBe(72);
  await density.click();
  await density.click();
  await density.click();
  await density.click();
  await page.reload();
  await expect(table.locator('.ctm-value').first()).toBeVisible();
  expect(await row.evaluate(el => el.getBoundingClientRect().height)).toBe(44);
});
