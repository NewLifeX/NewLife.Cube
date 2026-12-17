import { describe, expect, it } from 'vitest';
import { ref } from 'vue';
import { useCubeTableColumns } from '../useCubeTableColumns';
import { readColumnPreferences } from '../columnPreferences';
import { FIELDS } from './fakeCtx';
import type { ColumnRecommendation } from '../columnPreferences';

function memory(initial: Record<string, string> = {}) {
  const values = new Map(Object.entries(initial));
  return { values, getItem: (key: string) => values.get(key) ?? null, setItem: (key: string, value: string) => values.set(key, value) };
}

describe('推荐列与个人布局', () => {
  const fields = ref([FIELDS.id, FIELDS.name, { ...FIELDS.name, name: 'State', displayName: '状态' }]);
  const rec = ref<ColumnRecommendation>({ owner: 'test', version: '1', order: ['Name'], fixed: { Id: 'left' } });

  it('更换推荐方案后保留原数据，用户恢复推荐再落盘', () => {
    const defaults = ['Name', 'Id', 'State'];
    const storage = memory();
    const options = { prefix: () => '/api/Test/Order', enabled: true, recommendation: () => rec.value, resetToRecommended: true, storage };
    const columns = useCubeTableColumns(fields, { ...options, prefix: () => `/api/Test/Order/${Math.random()}`, storage: memory() });
    expect(columns.recommended()).toBe(true);
    columns.setVisible('Name', false);
    expect(columns.recommended()).toBe(false);
    columns.reset();
    expect(columns.visibility.value.Name).toBe(true);
    expect(columns.fixed.value.Id).toBe('left');
    rec.value.version = '2';
    columns.setVisible('Name', false);
    expect(columns.recommended()).toBe(false);
    const loaded = useCubeTableColumns(fields, options);
    expect(loaded.visibility.value.Name).toBe(true);
    expect(loaded.fixed.value.Id).toBe('left');
    expect(loaded.items.value.map(item => item.key)).toEqual(defaults);
    loaded.setOrder(['Id', 'Name']);
    loaded.setFixed('Id', 'right');
    expect(loaded.recommended()).toBe(false);
    loaded.reset();
    expect(loaded.recommended()).toBe(true);
    expect(loaded.fixed.value.Id).toBe('left');
    expect(loaded.items.value.map(item => item.key)).toEqual(defaults);
  });

  it('默认方案没有推荐列设置时仍可持久化未知和损坏的偏好', () => {
    const storage = memory({ '/k:recommendation': '{"visible":{"Name":"yes"}}' });
    expect(readColumnPreferences('bad json')).toEqual({});
    const loaded = useCubeTableColumns(fields, { prefix: () => '/k', enabled: true, storage });
    expect(loaded.visibility.value).toEqual({ Id: true, Name: true, State: true });
    expect(loaded.visibility.value.Name).toBe(true);
    expect(loaded.recommended()).toBe(true);
    expect(() => loaded.setVisible('Name', 'invalid' as unknown as boolean)).not.toThrow();
  });

  it('存储读取出错仍应用推荐，旧个人固定可被清除且再次读取正常', () => {
    const store = memory();
    let fail = false;
    const storage = { getItem(key: string) { if (fail) throw new Error('denied'); return store.getItem(key); }, setItem: store.setItem };
    const columns = useCubeTableColumns(fields, { prefix: () => '/denied', enabled: true, storage, recommendation: () => rec.value, resetToRecommended: true });
    columns.setFixed('Id', 'right');
    fail = true;
    columns.reset();
    expect(columns.recommended()).toBe(true);
    expect(columns.items.value.map(item => item.key)).toEqual(['Name', 'Id', 'State']);
  });

  it('非布尔历史显隐值不覆盖默认显示', () => {
    const storage = memory({ 'cube-table:columns:/old': '{"Name":"false","State":false}' });
    const columns = useCubeTableColumns(fields, { prefix: () => '/old', enabled: true, storage });
    expect(columns.visibility.value.Name).toBe(true);
    expect(columns.visibility.value.State).toBe(false);
  });

  it('普通列只按自身内容排序，不混入其它历史字段', () => {
    const storage = memory({ 'cube-table:columns:/plain:recommendation': '{"schema":[]}', 'cube-table:columns:/plain:order': '["Name"]' });
    const columns = useCubeTableColumns(fields, { prefix: () => '/plain', enabled: true, storage });
    expect(columns.order.value).toEqual(['Name', 'Id', 'State']);
    expect(readColumnPreferences('null')).toEqual({});
    expect(readColumnPreferences('{"order":["Name", "Name", 2]}').order).toEqual(['Name']);

  });

});
