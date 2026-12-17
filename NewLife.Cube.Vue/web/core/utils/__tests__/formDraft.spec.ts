import { describe, expect, it } from 'vitest';
import { draftPayload, formDraftScope, readDraft, removeSavedDraft, writeDraft } from '../formDraft';

function storage() {
  const values = new Map<string, string>();
  return {
    values,
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string): void => { values.set(key, String(value)); },
    removeItem: (key: string): void => { values.delete(key); },
  };
}

describe('表单草稿', () => {
  it('同一对象的新建和编辑分开，项目及路径不拼成同一个键', () => {
    expect(formDraftScope({ namespace: 'a', collection: '/A/B', key: 1 })).not.toBe(formDraftScope({ namespace: 'a', collection: '/A/B', key: 1, mode: 'add' }));
    expect(formDraftScope({ namespace: 'a', collection: '/A', key: 1 })).not.toBe(formDraftScope({ namespace: 'b', collection: '/A', key: 1 }));
    expect(formDraftScope({ namespace: 'a', collection: '/A', key: 1 })).not.toBe(formDraftScope({ namespace: 'a', collection: '/A', key: '1' }));
  });
  it('恢复仅接受当前服务和可写的字段', () => {
    const s = storage();
    const saved = writeDraft(s, 'x', { Name: '草稿', Accept: false, Tags: ['a'], Enabled: true, Staff: 2, Amount: 0, Extra: { x: 1 } });
    const draft = readDraft(s, 'x')!;
    expect(s.values.has('cube-form-draft:x')).toBe(true);
    expect(draft).not.toBeNull();
    expect(draft.revision).toBe(saved.revision);
    expect(draftPayload(draft, [
      { name: 'Name' }, { name: 'Accept' }, { name: 'Tags' }, { name: 'Staff' }, { name: 'Amount' },
      { name: 'Enabled', hidden: true }, { name: 'Missing' },
    ])).toEqual({ Name: '草稿', Accept: false, Tags: ['a'], Staff: 2, Amount: 0 });
    expect(draftPayload(draft, [{ name: 'Name', visibleWhen: () => false }])).toEqual({});
    expect(draftPayload(draft, [{ name: 'Name', isReadOnly: true }])).toEqual({});
  });
  it('损坏值不能恢复，其他对象或替代修订不会被清掉', () => {
    const s = storage();
    s.setItem('cube-form-draft:x', JSON.stringify({ revision: 'r1', values: { Name: '旧值' } }));
    expect(readDraft(s, 'y')).toBeNull();
    expect(removeSavedDraft(s, 'y', 'r1')).toBe(false);
    expect(removeSavedDraft(s, 'x', 'older-revision')).toBe(false);
    expect(readDraft(s, 'x')?.values.Name).toBe('旧值');
    expect(removeSavedDraft(s, 'x', 'r1')).toBe(true);
    expect(readDraft(s, 'x')).toBeNull();
    for (const raw of ['bad json', '[]', '{"values":{"Name":{}}}', '{"values":[]}', '{"values":{"Name":NaN}}']) {
      s.setItem('cube-form-draft:x', raw);
      expect(readDraft(s, 'x')).toBeNull();
    }
  });
});
