/**
 * 个人中心展示层纯函数。
 *
 * 只整理 `/Auth/Info` 已有数据，不虚构活动或设备接口；可独立单测，不依赖 Vue/DOM。
 */

/** 个人中心展示所需的用户信息子集（对齐 /Auth/Info 返回的 UserInfo） */
export interface ProfileInfo {
  id?: number;
  name?: string;
  displayName?: string;
  roleNames?: string;
  online?: boolean;
  enable?: boolean;
  mail?: string;
  mobile?: string;
  mailVerified?: boolean;
  mobileVerified?: boolean;
  logins?: number;
  lastLogin?: string;
  lastLoginIP?: string;
  registerTime?: string;
  registerIP?: string;
  /** 是否启用多租户 */
  enableTenant?: boolean;
  /** 当前租户编号。0=管理后台 */
  tenantId?: number;
  /** 当前租户名称 */
  tenantName?: string;
  /** 是否系统管理员 */
  isSystemAdmin?: boolean;
  /** 当前用户所属有效租户列表 */
  tenants?: Array<{ id: number; name?: string; code?: string }>;
}

/** 真实登录时间线条目（只来自 /Auth/Info 已有的登录/注册字段） */
export interface ProfileLoginEntry {
  kind: 'login' | 'register';
  time: string;
  ip: string;
}

/** 后端未填写的日期返回 0001-01-01，统一显示为占位符。 */
export function formatProfileDate(value?: string): string {
  return !value || value.startsWith('0001-01-01') ? '-' : value;
}

/** 取显示名的首字符作为头像回退。 */
export function profileInitial(displayName?: string): string {
  return Array.from((displayName || '').trim())[0]?.toUpperCase() || '?';
}

/** 拆分后端以中英文逗号拼接的角色名。 */
export function splitRoleNames(roleNames?: string): string[] {
  if (!roleNames) return [];
  return roleNames
    .split(/[,，]/)
    .map((item) => item.trim())
    .filter(Boolean);
}

/**
 * 生成个人中心的搜索/摘要文案片段：角色、当前租户、注册日期。
 * 值为空时对应项直接省略，不输出空白分隔符。
 */
export function buildProfileSubtitleParts(input: {
  roleNames?: string;
  enableTenant?: boolean;
  tenantName?: string;
  systemConsoleName: string;
  registerTime?: string;
  registerLabel: string;
}): string[] {
  const parts: string[] = [];
  if (input.roleNames) parts.push(input.roleNames);
  if (input.enableTenant) parts.push(input.tenantName || input.systemConsoleName);
  const registered = formatProfileDate(input.registerTime);
  if (registered !== '-') parts.push(`${input.registerLabel} ${registered}`);
  return parts;
}

/** 最近活动只用真实登录/注册字段，避免伪造操作日志。 */
export function buildProfileTimeline(
  info: Pick<ProfileInfo, 'lastLogin' | 'lastLoginIP' | 'registerTime' | 'registerIP'> | null | undefined,
): ProfileLoginEntry[] {
  if (!info) return [];
  return [
    { kind: 'login', time: formatProfileDate(info.lastLogin), ip: info.lastLoginIP || '-' },
    { kind: 'register', time: formatProfileDate(info.registerTime), ip: info.registerIP || '-' },
  ];
}
