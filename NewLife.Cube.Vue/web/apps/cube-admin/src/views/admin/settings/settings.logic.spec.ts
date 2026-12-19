import { describe, expect, it } from 'vitest';
import { cloneSettingsModel, isActiveSettingsController, isSettingsModelDirty } from './settings.logic';

describe('settings.logic 设置表单草稿', () => {
  it('快照应深拷贝，修改副本不影响原模型', () => {
    const source = { siteName: '新生命', nested: { enabled: true }, list: [1, 2] };
    const copy = cloneSettingsModel(source);
    copy.siteName = '改名';
    (copy.nested as { enabled: boolean }).enabled = false;
    (copy.list as number[]).push(3);

    expect(source).toEqual({ siteName: '新生命', nested: { enabled: true }, list: [1, 2] });
  });

  it('字段顺序不同、缺省 undefined 不应判脏；真实改动应判脏', () => {
    expect(isSettingsModelDirty({ a: 1, b: 'x' }, { b: 'x', a: 1 })).toBe(false);
    expect(isSettingsModelDirty({ a: 1, b: undefined }, { a: 1 })).toBe(false);
    expect(isSettingsModelDirty({ a: 1 }, { a: 2 })).toBe(true);
    expect(isSettingsModelDirty({ list: [1, 2] }, { list: [2, 1] })).toBe(true);
    expect(isSettingsModelDirty({ nested: { a: 1, b: 2 } }, { nested: { b: 2, a: 1 } })).toBe(false);
  });

  it('应正确判断当前设置分类', () => {
    expect(isActiveSettingsController('Cube', 'Cube')).toBe(true);
    expect(isActiveSettingsController('Core', 'Cube')).toBe(false);
    expect(isActiveSettingsController('', '')).toBe(false);
  });
});
