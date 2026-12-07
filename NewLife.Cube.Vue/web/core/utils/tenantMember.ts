/** 租户成员行 */
export interface TenantMemberRow {
  id: number;
  userId: number;
  userName: string;
  roleNames: string;
  enable: boolean;
  joinedAt: string;
}

/** 角色选项 */
export interface TenantRoleOption {
  id: number;
  name: string;
}

/** 从入口 URL 读取租户编号。只认 tenantId / TenantId，0 表示没有入口 */
export function readTenantId(query: Record<string, unknown> | null | undefined): number {
  if (!query) return 0;
  const raw = query.tenantId ?? query.TenantId;
  const value = Array.isArray(raw) ? raw[0] : raw;
  const id = Number(value);
  return Number.isFinite(id) && id > 0 ? id : 0;
}

/** 解包列表响应。兼容信封、裸数组和再包一层 data */
export function readRecordList(payload: unknown): Record<string, unknown>[] {
  if (Array.isArray(payload)) return payload as Record<string, unknown>[];
  if (!payload || typeof payload !== 'object') return [];
  const data = (payload as { data?: unknown }).data;
  if (Array.isArray(data)) return data as Record<string, unknown>[];
  if (data && typeof data === 'object' && Array.isArray((data as { data?: unknown }).data)) {
    return (data as { data: Record<string, unknown>[] }).data;
  }
  return [];
}

/** 列表信封里的总条数。没有分页信息时返回 null */
export function readPageTotal(payload: unknown): number | null {
  if (!payload || typeof payload !== 'object') return null;
  const page = (payload as { page?: { totalCount?: number; total?: number } }).page;
  const total = page?.totalCount ?? page?.total;
  return typeof total === 'number' && Number.isFinite(total) && total >= 0 ? total : null;
}

/** 本页已满且还没拿完总数时继续翻页 */
export function shouldLoadNextMemberPage(loaded: number, pageCount: number, pageSize: number, total: number | null): boolean {
  if (pageCount < pageSize) return false;
  if (total == null) return false;
  return loaded < total;
}

/** 解包单对象响应 */
export function readRecord(payload: unknown): Record<string, unknown> {
  if (!payload || typeof payload !== 'object' || Array.isArray(payload)) return {};
  const data = (payload as { data?: unknown }).data;
  if (data && typeof data === 'object' && !Array.isArray(data)) return data as Record<string, unknown>;
  return payload as Record<string, unknown>;
}

function textOf(row: Record<string, unknown>, ...keys: string[]): string {
  for (const key of keys) {
    const value = row[key];
    if (value !== undefined && value !== null && String(value) !== '') return String(value);
  }
  return '';
}

function numberOf(row: Record<string, unknown>, ...keys: string[]): number {
  const value = Number(textOf(row, ...keys));
  return Number.isFinite(value) ? value : 0;
}

/** 成员行归一。展示名优先，没有名称时退回用户编号 */
export function toMemberRow(row: Record<string, unknown>): TenantMemberRow {
  const userId = numberOf(row, 'userId', 'UserId');
  const userName = textOf(row, 'userName', 'UserName') || (userId ? `#${userId}` : '');
  return {
    id: numberOf(row, 'id', 'Id'),
    userId,
    userName,
    roleNames: textOf(row, 'roleNames', 'RoleNames'),
    enable: row.enable === true || row.Enable === true || row.enable === 'true' || row.Enable === 'true',
    joinedAt: textOf(row, 'createTime', 'CreateTime'),
  };
}

/** 角色选项。按租户 RoleIds 过滤；租户没限制角色时保留全部 */
export function filterTenantRoles(
  rows: Record<string, unknown>[],
  roleIds: unknown,
): TenantRoleOption[] {
  const allow = new Set(
    String(roleIds ?? '')
      .split(/[,，]/)
      .map((item) => Number(item.trim()))
      .filter((id) => id > 0),
  );
  return rows
    .map((row) => ({ id: numberOf(row, 'id', 'Id'), name: textOf(row, 'name', 'Name') }))
    .filter((role) => role.id > 0 && (allow.size === 0 || allow.has(role.id)));
}

/** 停用和移除必须带关系编号。0 表示列表没下发 Id，不能当成成功提交 */
export function hasMemberId(row: { id: number } | null | undefined): boolean {
  return !!row && row.id > 0;
}

/** 加载序号。后一次开始后，先发出的响应必须丢掉 */
export function createRequestSerial(): { next(): number; isCurrent(token: number): boolean } {
  let current = 0;
  return {
    next(): number {
      current += 1;
      return current;
    },
    isCurrent(token: number): boolean {
      return token > 0 && token === current;
    },
  };
}

/** 成员是否受保护。管理员不可停用/移除，本人不可移除 */
export function memberGuard(memberUserId: number, managerId: number, selfId: number): 'admin' | 'self' | null {
  if (managerId > 0 && memberUserId === managerId) return 'admin';
  if (selfId > 0 && memberUserId === selfId) return 'self';
  return null;
}
