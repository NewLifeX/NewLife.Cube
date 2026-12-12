// 可视化区（图表 / 数字卡片）纯逻辑单测：地址推导、参数合并、栅格布局、分区与解包
// 这一份逻辑由 Vue 与 React 皮肤共用，双端行为一致性靠这里的断言兜住。
const { test } = require('node:test');
const assert = require('node:assert/strict');
const {
  chartUrl,
  cardUrl,
  mergeQuery,
  stripQuery,
  layoutStyle,
  splitCharts,
  pickZone,
  unwrapData,
  resolveCardLink,
} = require('../dist/index.cjs');

test('chartUrl: 缺省按 chart/{key} 推导', () => {
  assert.equal(chartUrl('Admin/User', { key: 'trend' }), 'Admin/User/chart/trend');
});

test('chartUrl: 显式 url 带 segment 时不重复前缀', () => {
  assert.equal(chartUrl('Admin/User', { key: 'trend', url: 'chart/other' }), 'Admin/User/chart/other');
});

test('chartUrl: 绝对地址与绝对路径原样返回', () => {
  assert.equal(chartUrl('Admin/User', { key: 'a', url: 'https://x.com/a' }), 'https://x.com/a');
  assert.equal(chartUrl('Admin/User', { key: 'a', url: '/api/other/chart/a' }), '/api/other/chart/a');
});

test('chartUrl: 声明 renderer 时带上 renderer 查询参数', () => {
  assert.equal(chartUrl('Admin/User', { key: 'a', renderer: 'antv' }), 'Admin/User/chart/a?renderer=antv');
});

test('chartUrl: url 已有查询串时用 & 追加 renderer', () => {
  assert.equal(chartUrl('Admin/User', { key: 'a', url: 'chart/a?x=1', renderer: 'chartjs' }), 'Admin/User/chart/a?x=1&renderer=chartjs');
});

test('chartUrl: 未声明 renderer 时不加参数', () => {
  assert.equal(chartUrl('Admin/User', { key: 'a' }), 'Admin/User/chart/a');
});

test('cardUrl: 缺省按 stats/{key} 推导', () => {
  assert.equal(cardUrl('Admin/User', { key: 'total' }), 'Admin/User/stats/total');
});

test('mergeQuery: 页面查询为底，url 内固定参数覆盖', () => {
  const merged = mergeQuery({ Q: 'abc', page: 2 }, 'stats/overview?page=5&status=1');
  assert.deepEqual(merged, { Q: 'abc', page: '5', status: '1' });
});

test('mergeQuery: url 无查询串时原样返回页面查询', () => {
  assert.deepEqual(mergeQuery({ Q: 'x' }, 'stats/overview'), { Q: 'x' });
  assert.deepEqual(mergeQuery(undefined, 'stats/overview'), {});
});

test('stripQuery: 去掉查询串', () => {
  assert.equal(stripQuery('stats/overview?a=1'), 'stats/overview');
  assert.equal(stripQuery('stats/overview'), 'stats/overview');
});

test('layoutStyle: span 缺省 8，越界收敛到 1~24', () => {
  assert.equal(layoutStyle(undefined).gridColumn, 'span 8');
  assert.equal(layoutStyle({ span: 0 }).gridColumn, 'span 1');
  assert.equal(layoutStyle({ span: 99 }).gridColumn, 'span 24');
  assert.equal(layoutStyle({ span: 12 }).gridColumn, 'span 12');
});

test('layoutStyle: 未声明 row/col 时不写字号，交给自动流式', () => {
  const style = layoutStyle({ span: 6 });
  assert.equal(style.gridRow, undefined);
  assert.equal(style.height, undefined);
});

test('layoutStyle: 声明 row/col 时按 0 基转 1 基', () => {
  const style = layoutStyle({ row: 0, col: 2, span: 6, height: 300 });
  assert.equal(style.gridRow, '1');
  assert.equal(style.gridColumn, '3 / span 6');
  assert.equal(style.height, '300px');
});

test('splitCharts: 未声明 mode 视为 dialog', () => {
  const { dialogs, cards } = splitCharts([{ key: 'a' }, { key: 'b', mode: 'card' }, { key: 'c', mode: 'dialog' }]);
  assert.deepEqual(dialogs.map((e) => e.key), ['a', 'c']);
  assert.deepEqual(cards.map((e) => e.key), ['b']);
});

test('splitCharts: 空声明返回空数组', () => {
  assert.deepEqual(splitCharts(undefined), { dialogs: [], cards: [] });
});

test('pickZone: 未声明视为 top，bottom 单独成组', () => {
  const items = [{ key: 'a' }, { key: 'b', zone: 'top' }, { key: 'c', zone: 'bottom' }];
  assert.deepEqual(pickZone(items, 'top').map((e) => e.key), ['a', 'b']);
  assert.deepEqual(pickZone(items, 'bottom').map((e) => e.key), ['c']);
});

test('pickZone: 空值兜底', () => {
  assert.deepEqual(pickZone(undefined, 'top'), []);
});

test('unwrapData: 解统一业务体，兼容已解包与 null', () => {
  assert.deepEqual(unwrapData({ code: 0, data: { total: 1 } }), { total: 1 });
  assert.deepEqual(unwrapData({ total: 1 }), { total: 1 });
  assert.equal(unwrapData(null), null);
});

test('resolveCardLink: 支持 id 与卡片值占位符', () => {
  const values = { total: { value: '1,280' }, fail: { value: 12, change: '+3' } };
  assert.equal(resolveCardLink('/A?f={cards.total.value}', values), '/A?f=1,280');
  assert.equal(resolveCardLink('/A?c={cards.fail.change}', values), '/A?c=+3');
  assert.equal(resolveCardLink('/A?id={id}', values, { id: 7 }), '/A?id=7');
  assert.equal(resolveCardLink(undefined, values), undefined);
});

test('resolveCardLink: 缺失占位符替换为空串而不是原样保留', () => {
  assert.equal(resolveCardLink('/A?f={cards.none.value}', {}), '/A?f=');
});
