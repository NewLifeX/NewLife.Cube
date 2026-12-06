// JSON 工具单元测试（node:test + 已构建 dist，零额外依赖）
// 运行：在 packages/cube 目录 `pnpm build && node --test tests/json.test.cjs`
const { test } = require('node:test');
const assert = require('node:assert/strict');
const {
  parseJsonText,
  isValidJsonText,
  formatJsonText,
  compactJsonText,
  jsonPreview,
  jsonErrorMessage,
} = require('../dist/index.cjs');

test('parseJsonText：合法对象、空值与字面量 null', () => {
  assert.deepEqual(parseJsonText('{"a":1}'), { ok: true, value: { a: 1 } });
  assert.deepEqual(parseJsonText(''), { ok: true, value: undefined });
  assert.deepEqual(parseJsonText('   '), { ok: true, value: undefined });
  assert.deepEqual(parseJsonText('null'), { ok: true, value: null });
});

test('parseJsonText：非法文本返回错误与行列', () => {
  const result = parseJsonText('{\n  "a": 1,\n}');
  assert.equal(result.ok, false);
  assert.ok(result.message);
  assert.equal(result.line, 3);
});

test('formatJsonText：两空格缩进，保留中文', () => {
  assert.equal(formatJsonText('{"name":"魔方"}'), '{\n  "name": "魔方"\n}');
  assert.equal(formatJsonText(''), '');
});

test('formatJsonText / compactJsonText：非法文本原样返回', () => {
  const text = '{"name": "魔方",}';
  assert.equal(formatJsonText(text), text);
  assert.equal(compactJsonText(text), text);
  assert.equal(isValidJsonText(text), false);
});

test('compactJsonText：去掉无意义空白', () => {
  assert.equal(compactJsonText('{\n  "name": "魔方",\n  "items": [1, 2]\n}'), '{"name":"魔方","items":[1,2]}');
});

test('jsonPreview：压缩并截断', () => {
  assert.equal(jsonPreview('{"name":"魔方","items":[1,2]}', 10), '{"name":"魔…');
  assert.equal(jsonPreview('{\n"a":1\n}'), '{"a":1}');
});

test('jsonErrorMessage：合法返回 null，非法返回带 JSON 前缀的提示', () => {
  assert.equal(jsonErrorMessage('{"a":1}'), null);
  const message = jsonErrorMessage('{"a":');
  assert.ok(message.startsWith('JSON'));
});
