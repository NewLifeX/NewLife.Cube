const test = require('node:test');
const assert = require('node:assert/strict');

const {
  messages,
  normalizeLanguage,
  sourceAliases,
  supportedLanguages,
  translate,
  translateSource,
  tryNormalizeLanguage,
} = require('../dist/i18n.cjs');

test('支持 11 种语言，前三位固定中简/中繁/英文', () => {
  assert.equal(supportedLanguages.length, 11);
  assert.deepEqual(
    supportedLanguages.slice(0, 3).map((item) => item.value),
    ['zh-CN', 'zh-TW', 'en-US'],
  );
});

test('11 种语言键集合一致且无空值', () => {
  const reference = Object.keys(messages['en-US']).sort();
  assert.ok(reference.length > 1000);

  for (const { value } of supportedLanguages) {
    const table = messages[value];
    assert.deepEqual(Object.keys(table).sort(), reference, `${value} 键集合不一致`);
    const empty = Object.entries(table).filter(([, text]) => text == null || text === '');
    assert.deepEqual(empty, [], `${value} 存在空译文`);
  }
});

test('按规范键翻译', () => {
  assert.equal(translate('en-US', 'button.save'), 'Save');
  assert.equal(translate('zh-CN', 'button.save'), '保存');
  assert.equal(translate('de-DE', 'button.save'), 'Speichern');
});

test('按中文原文兼容翻译', () => {
  assert.equal(translateSource('en-US', '保存'), 'Save');
  assert.equal(translateSource('zh-CN', '保存'), '保存');
  assert.equal(translateSource('en-US', '未登记的原文'), '未登记的原文');
});

test('中文原文反查表可用', () => {
  assert.equal(sourceAliases['保存'], 'button.save');
  assert.equal(sourceAliases['取消'], 'button.cancel');
});

test('语言归一化', () => {
  assert.equal(tryNormalizeLanguage('en'), 'en-US');
  assert.equal(tryNormalizeLanguage('zh-Hant'), 'zh-TW');
  assert.equal(tryNormalizeLanguage('de-AT'), 'de-DE');
  assert.equal(tryNormalizeLanguage('sw-KE'), null);
  assert.equal(normalizeLanguage('sw-KE'), 'en-US');
});
