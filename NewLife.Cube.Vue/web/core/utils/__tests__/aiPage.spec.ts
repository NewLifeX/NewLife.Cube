import { describe, expect, it } from 'vitest';
import { classifyAiPage } from '../aiPage';

describe('classifyAiPage', () => {
  it('应该把新增和详情从列表里分开', () => {
    expect(classifyAiPage('/Admin/User')).toEqual({ page: 'list', mode: 'add' });
    expect(classifyAiPage('/Admin/User/Add')).toEqual({ page: 'form', mode: 'add' });
    expect(classifyAiPage('/Admin/User/Edit', true)).toEqual({ page: 'form', mode: 'edit' });
    expect(classifyAiPage('/Admin/User/Detail')).toEqual({ page: 'detail', mode: 'view' });
  });
});
