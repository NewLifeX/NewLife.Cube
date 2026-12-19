/**
 * 安全中心展示层纯函数。
 *
 * 安全评分与密码强度仅由现有 `/Auth/Info`、MFA 状态与输入的密码派生；
 * 绑定列表整理与第三方绑定接口返回结构对齐，不伪造设备/会话能力。
 */

/** 计算安全评分所需的现状输入 */
export interface SecurityPosture {
  enable?: boolean;
  mailVerified?: boolean;
  mobileVerified?: boolean;
  mfaEnabled?: boolean;
  mfaAvailable?: boolean;
}

/** 密码强度条档位上限（4 档） */
export const PASSWORD_STRENGTH_MAX = 4;

/**
 * 为密码输入的强度打分（0-4）。
 *
 * 空串为 0；非空至少 1。长度、大小写混用、数字、特殊字符越多分越高，
 * 仅用于即时强度条展示，不改变服务端/既有提交校验。
 */
export function scorePasswordStrength(password: string): number {
  if (!password) return 0;

  let points = 0;
  if (password.length >= 8) points++;
  if (password.length >= 12) points++;
  if (/[a-z]/.test(password) && /[A-Z]/.test(password)) points++;
  if (/\d/.test(password)) points++;
  if (/[^a-zA-Z0-9]/.test(password)) points++;

  return Math.max(1, Math.min(PASSWORD_STRENGTH_MAX, Math.ceil((points / 5) * PASSWORD_STRENGTH_MAX)));
}

/**
 * 根据账号真实保护状态计算 0-100 的安全评分。
 *
 * 权重：账号启用 20、邮箱验证 20、手机验证 20、MFA 40；
 * 后端未提供 MFA 能力时不把该项计入分母，避免无端扣分。
 */
export function computeSecurityScore(posture: SecurityPosture): number {
  const factors: Array<{ weight: number; earned: boolean }> = [
    { weight: 20, earned: posture.enable === true },
    { weight: 20, earned: posture.mailVerified === true },
    { weight: 20, earned: posture.mobileVerified === true },
  ];
  if (posture.mfaAvailable) {
    factors.push({ weight: 40, earned: posture.mfaEnabled === true });
  }

  const total = factors.reduce((sum, item) => sum + item.weight, 0);
  if (total <= 0) return 0;
  const earned = factors.reduce((sum, item) => sum + (item.earned ? item.weight : 0), 0);
  return Math.round((earned / total) * 100);
}

/** OAuth 提供商元数据（/Auth/Binds 的 oAuthItems） */
export interface OAuthProviderInfo {
  name: string;
  nickName?: string;
  logo?: string;
}

/** 已建立的第三方连接（/Auth/Binds 的 connects） */
export interface OAuthConnectInfo {
  provider?: string;
  nickName?: string;
  name?: string;
}

/** 绑定列表的一行展示模型 */
export interface BindingViewItem {
  name: string;
  nickName?: string;
  logo?: string;
  bound: boolean;
  account?: string;
}

/** 把 OAuth 提供商与已连接账号按 provider 名称（忽略大小写）配对。 */
export function buildBindingItems(
  providers: OAuthProviderInfo[],
  connects: OAuthConnectInfo[],
): BindingViewItem[] {
  return providers.map((item) => {
    const connect = connects.find(
      (candidate) => (candidate.provider || '').toLowerCase() === item.name.toLowerCase(),
    );
    return {
      name: item.name,
      nickName: item.nickName,
      logo: item.logo,
      bound: !!connect,
      account: connect?.nickName || connect?.name,
    };
  });
}

/** 汇总手机、邮箱与第三方账号的已绑定数（用于卡片头部的 x / y 已绑定）。 */
export function countBoundAccounts(input: {
  mailVerified?: boolean;
  mobileVerified?: boolean;
  bindItems: BindingViewItem[];
}): { bound: number; total: number } {
  return {
    bound:
      (input.mailVerified ? 1 : 0) +
      (input.mobileVerified ? 1 : 0) +
      input.bindItems.filter((item) => item.bound).length,
    total: 2 + input.bindItems.length,
  };
}
