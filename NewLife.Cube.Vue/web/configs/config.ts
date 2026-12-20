import type { EnvConfig } from '../core/configure/types';

/**
 * 通用配置（所有环境共享）
 */
export const config: EnvConfig = {
  base: {
    // title 留空时使用当前语言的品牌兜底文案（topBar.brandFallback），不要写死中文
    footer: '版权所有 © 2025',
    logo: 'https://sso.newlifex.com/favicon.ico',
  },
  auth: {
    // 官方 Vue 皮肤启用访问令牌过期后的自动续期；SSO 回跳与勾选“记住我”的密码登录具备刷新资格。
    tokenRefresh: { enabled: true },
  },
  ui: {
    theme: {
      primaryColor: '#1890ff',
    },
  },
  request: {
    // 多租户：不建议用 additionalRequestHeaders 注入 X-Tenant。
    // 租户归属由后端登录流程确定并写入 HttpOnly Cookie（/Auth/SwitchTenant 切换），
    // 前端再注入一份请求头会在「切换租户」时被头覆盖，导致切换不生效或切回管理后台失败。
  },
};
