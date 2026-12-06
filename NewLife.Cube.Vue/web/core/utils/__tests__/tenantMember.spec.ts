import { describe, expect, it } from 'vitest';
import {
  filterTenantRoles,
  memberGuard,
  readRecordList,
  readTenantId,
  toMemberRow,
} from '../tenantMember';

describe('tenantMember', () => {
  it('应该只接受正整数租户编号', () => {
    expect(readTenantId({ tenantId: '6' })).toBe(6);
    expect(readTenantId({ TenantId: ['0'] })).toBe(0);
    expect(readTenantId(null)).toBe(0);
  });

  it('应该解包列表并识别管理员', () => {
    const rows = readRecordList({ data: [{ id: 1, userId: 9, userName: 'Ada', enable: true }] });
    expect(toMemberRow(rows[0])).toMatchObject({ id: 1, userId: 9, userName: 'Ada', enable: true });
    expect(memberGuard(9, 9, 3)).toBe('admin');
    expect(memberGuard(3, 9, 3)).toBe('self');
    expect(memberGuard(4, 9, 3)).toBeNull();
  });

  it('应该按租户角色范围过滤', () => {
    const roles = filterTenantRoles(
      [{ id: 1, name: '管理员' }, { id: 2, name: '成员' }],
      '2',
    );
    expect(roles).toEqual([{ id: 2, name: '成员' }]);
  });
});
