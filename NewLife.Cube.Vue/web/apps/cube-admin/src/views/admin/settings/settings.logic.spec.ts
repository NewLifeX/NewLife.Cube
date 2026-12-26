import { describe, expect, it } from 'vitest';
import type { FieldMeta } from '@newlifex/cube-vue/core/types/field';
import {
  cloneSettingsModel,
  isActiveSettingsController,
  isSettingsModelDirty,
  withMapKeyVisibility,
} from './settings.logic';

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

describe('settings.logic 地图密钥显隐', () => {
  const fields: FieldMeta[] = [
    { name: 'MapProvider', typeName: 'String' },
    { name: 'BaiduMapKey', typeName: 'String' },
    { name: 'TiandituMapKey', typeName: 'String' },
    { name: 'SiteName', typeName: 'String' },
  ];

  it('只给地图密钥字段挂 visibleWhen，保留字段顺序且不修改入参', () => {
    const result = withMapKeyVisibility(fields);

    expect(result.map((field) => field.name)).toEqual(fields.map((field) => field.name));
    expect(result[0].visibleWhen).toBeUndefined();
    expect(result[3].visibleWhen).toBeUndefined();
    expect(typeof result[1].visibleWhen).toBe('function');
    expect(typeof result[2].visibleWhen).toBe('function');
    // 入参字段保持原样，显隐只在返回的新字段对象上生效
    expect(fields[1].visibleWhen).toBeUndefined();
    expect(fields[2].visibleWhen).toBeUndefined();
    expect(result[1]).not.toBe(fields[1]);
  });

  it('按服务商只显示自己的密钥，Offline、缺省与未知值都不显示', () => {
    const result = withMapKeyVisibility(fields);
    const baidu = result.find((field) => field.name === 'BaiduMapKey')!;
    const tianditu = result.find((field) => field.name === 'TiandituMapKey')!;

    expect(baidu.visibleWhen!({ mapProvider: 'Baidu' })).toBe(true);
    expect(tianditu.visibleWhen!({ mapProvider: 'Baidu' })).toBe(false);
    expect(baidu.visibleWhen!({ mapProvider: 'Tianditu' })).toBe(false);
    expect(tianditu.visibleWhen!({ mapProvider: 'Tianditu' })).toBe(true);
    expect(baidu.visibleWhen!({ mapProvider: 'Offline' })).toBe(false);
    expect(tianditu.visibleWhen!({ mapProvider: 'Offline' })).toBe(false);
    expect(baidu.visibleWhen!({})).toBe(false);
    expect(tianditu.visibleWhen!({})).toBe(false);
    expect(baidu.visibleWhen!({ mapProvider: 'Unknown' })).toBe(false);
    expect(tianditu.visibleWhen!({ mapProvider: 'Unknown' })).toBe(false);
  });

  it('兼容模型键的 PascalCase，并与字段原有 visibleWhen 同时生效', () => {
    const [baidu] = withMapKeyVisibility([
      { name: 'BaiduMapKey', typeName: 'String', visibleWhen: () => false },
    ]);
    expect(baidu.visibleWhen!({ MapProvider: 'Baidu' })).toBe(false);

    const [visibleKey] = withMapKeyVisibility([
      { name: 'TiandituMapKey', typeName: 'String', visibleWhen: () => true },
    ]);
    expect(visibleKey.visibleWhen!({ MapProvider: 'Tianditu' })).toBe(true);
    expect(visibleKey.visibleWhen!({ MapProvider: 'Baidu' })).toBe(false);
  });
});
