/**
 * 登录页 API 封装（兼容层）
 *
 * 本文件仅作为皮肤兼容壳：保留原有导出函数名与签名，供 LoginPage / ActivatePage /
 * ProfileSecurity 等业务页零改动调用；绝大多数请求委托 @newlifex/cube 的
 * user 认证 API（注册 / 发码 / 验证码 / 激活 / 验证联系方式等），不重复实现基础库已有功能。
 * 例外：工作区已安装的 @newlifex/cube 构建产物仍按 JSON 请求体发送 switchTenant，
 * 这里按后端 [ApiController] 的查询参数契约直连 request，避免依赖尚未重建的 dist。
 *
 * 基础库已下沉的能力（不再在此处实现）：
 * - 请求层（host 拼接、/api 前缀、Token 头、204 处理、错误归一化、401 跳转）见 core/utils/request；
 * - 登录结果字段归一化（access_token / Token → accessToken）由 api-core 响应拦截器统一处理
 *   （LOGIN_RESULT_PATHS 含 /Auth/Login、/Auth/Register、/Auth/Refresh 等），皮肤无需重复归一化。
 *
 * 类型定义复用 @newlifex/cube 的 LoginConfig、SiteConfig、LoginResult、ApiResponse 等。
 *
 * 注意：基础库的响应拦截器会在 code !== 0/200 时自动弹出错误提示并抛异常，
 * 业务调用方在 catch 中处理失败即可（无需自行弹错，避免重复提示）。
 */
import request, { user, site } from './request';
import type {
  ApiResponse,
  BindsResult,
  ChangePasswordModel,
  ChangePasswordPolicy,
  LoginConfig,
  LoginResult,
  MfaSetupResult,
  MfaVerifyResult,
  OAuthPendingInfo,
  RegisterModel,
  ResetPasswordModel,
  SiteConfig,
  VerifyStatus,
} from '@newlifex/cube';

// ── API 函数（全部委托 @newlifex/cube 的 user 认证 API） ─────────

/**
 * 获取登录配置
 *
 * 委托 user.getLoginConfig 调用 GET /Auth/LoginConfig，返回登录/注册能力、
 * OAuth 提供商列表、安全策略等。品牌、版权等站点信息由 /Cube/Site 返回。
 *
 * @param tenant 租户标识（编号/编码/名称），为空时取当前请求上下文
 * @returns 登录配置响应
 * @throws 网络错误或 HTTP 状态码非 200 时抛出异常
 */
export async function fetchLoginConfig(tenant?: string): Promise<ApiResponse<LoginConfig>> {
  return user.getLoginConfig(tenant);
}

/**
 * 获取站点配置
 *
 * 委托 site.getSite 调用 GET /Cube/Site，返回站点名称、Logo、版权、语言与功能开关。
 * 该接口匿名可访问，供登录页和前台页面使用。
 *
 * @param tenant 租户标识（编号/编码/名称），为空时取当前请求上下文
 * @returns 站点配置响应
 * @throws 网络错误或 HTTP 状态码非 200 时抛出异常
 */
export async function fetchSiteConfig(tenant?: string): Promise<ApiResponse<SiteConfig>> {
  return site.getSite(tenant);
}

/**
 * 密码登录
 *
 * @deprecated 通用登录逻辑已下沉到 @newlifex/cube（user.loginWithPassword，皮肤共用），
 * 本函数仅保留骨架兼容旧调用方式，勿再在核心逻辑处使用。新代码请直接调
 * cubeApi.user.loginWithPassword(username, password, { captchaId, captchaCode, remember })。
 *
 * 登录逻辑跟随后端设置：先 GET /Auth/Challenge 获取 RSA 公钥加密密码并携带 challengeId 登录，
 * 服务端不支持 / 不可达 / 加密失败时降级为明文传输（由 api-core 统一处理）。
 *
 * @param username 用户名
 * @param password 密码（明文，内部按需 RSA 加密后传输）
 * @param captchaId 图片验证码 ID（LoginConfig.login.captcha 为 true 时需传入）
 * @param captchaCode 图片验证码输入（LoginConfig.login.captcha 为 true 时需传入）
 * @param remember 记住登录状态（true 时后端把令牌有效期延长到 365 天）
 * @returns 登录结果 ApiResponse，data 含 accessToken（已由 api-core 归一化 camelCase）
 */
export async function loginByPassword(
  username: string,
  password: string,
  captchaId?: string,
  captchaCode?: string,
  remember?: boolean,
): Promise<ApiResponse<LoginResult>> {
  return user.loginWithPassword(username, password, { captchaId, captchaCode, remember });
}

// ── 注册 / 验证码 / 激活 / 安全中心 ─────────────────────────────────

/**
 * 注册新用户
 *
 * 委托 user.register 调用 POST /Auth/Register。开启邮箱/手机验证时，
 * 成功返回 data.pendingActivation=true（待激活），不返回 token。
 *
 * 注册结果字段归一化（access_token / Token → accessToken）已由 api-core 响应拦截器统一处理，
 * 此处不再重复归一化。
 *
 * @param data 注册参数（category/username/email/mobile/password/confirmPassword/code/captchaId/captchaCode）
 * @returns 注册结果：data.accessToken 表示已登录；data.pendingActivation 表示待激活
 */
export async function registerByForm(data: RegisterModel): Promise<ApiResponse<LoginResult>> {
  return user.register(data);
}

/**
 * 发送验证码（注册/绑定等场景）
 *
 * 委托 user.sendCode 调用 POST /Auth/SendCode。
 *
 * @param channel 渠道：Sms / Mail
 * @param username 手机号或邮箱
 * @param action 场景：register / bind / reset / login
 * @param captchaId 图片验证码 ID（LoginConfig.register.captcha / login.sendCode 为 true 时必填）
 * @param captchaCode 图片验证码输入
 */
export async function sendCode(
  channel: string,
  username: string,
  action: string,
  captchaId?: string,
  captchaCode?: string,
): Promise<ApiResponse<number>> {
  return user.sendCode({ channel, username, action, captchaId, captchaCode });
}

/**
 * 获取图片验证码（SVG 算数题）
 *
 * 委托 user.getCaptcha 调用 GET /Auth/Captcha，返回 captchaId 与 SVG 文本。
 * 注册/发码需要图片验证码时（LoginConfig.register.captcha / login.sendCode），
 * 先调用本接口获取 captchaId 与 SVG 文本，随提交请求一并回传。
 */
export async function fetchCaptcha(): Promise<ApiResponse<{ captchaId: string; image: string }>> {
  return user.getCaptcha();
}

/**
 * 邮箱激活链接直达（激活邮件中的链接指向 /activate?token=&account=，激活页解析后调用）
 */
export async function activateByLink(
  token: string,
  account: string,
): Promise<ApiResponse<{ activated: boolean }>> {
  return user.activateByLink(token, account);
}

/**
 * 验证码激活（邮箱验证码/手机短信验证码）
 */
export async function activateByCode(
  channel: string,
  account: string,
  code: string,
): Promise<ApiResponse<{ activated: boolean }>> {
  return user.activateByCode({ channel, account, code });
}

/**
 * 重发激活。未激活账号重新发送激活邮件/短信（登录页「未激活？重新发送」）
 */
export async function sendActivateCode(
  channel: string,
  account: string,
): Promise<ApiResponse<{ target: string }>> {
  return user.sendActivateCode(channel, account);
}

/**
 * 已登录用户验证/更换邮箱或手机（安全中心）。验证码经 sendCode(action=bind) 发送
 */
export async function verifyContact(
  channel: string,
  account: string,
  code: string,
): Promise<ApiResponse<VerifyStatus>> {
  return user.verifyContact({ channel, account, code });
}

/**
 * 通过验证码重置密码（忘记密码流程）
 *
 * 委托 user.resetPassword 调用 POST /Auth/ResetPassword；新密码由 @newlifex/cube
 * 先 GET /Auth/Challenge 取公钥加密后提交（服务端禁止明文密码时必需），Challenge 不可达时降级明文。
 *
 * @param data 重置参数（手机号或邮箱 / 验证码 / 新密码 / 确认密码）
 * @returns 重置结果，code 为 0 表示成功
 */
export async function resetPassword(data: ResetPasswordModel): Promise<ApiResponse<boolean>> {
  return user.resetPassword(data);
}

/**
 * 修改当前登录用户密码（安全中心）
 *
 * 委托 user.changePassword 调用 POST /Admin/User/ChangePassword；三个密码字段由 @newlifex/cube
 * 先 GET /Auth/Challenge 取公钥加密后提交（服务端禁止明文密码时必需），Challenge 不可达时降级明文。
 *
 * @param data 改密参数（旧密码 / 新密码 / 确认密码）。SSO 登录可省略旧密码
 * @returns 修改结果，code 为 0 表示成功
 */
export async function changePassword(data: ChangePasswordModel): Promise<ApiResponse<boolean>> {
  return user.changePassword(data);
}

/**
 * 改密前置条件：是否需要校验旧密码
 *
 * SSO 登录免旧密码，普通登录必须校验。前端据此决定是否显示旧密码输入框。
 *
 * @returns requireOldPass 为 true 时必须填写旧密码
 */
export async function changePasswordPolicy(): Promise<ApiResponse<ChangePasswordPolicy>> {
  return user.changePasswordPolicy();
}

/**
 * 短信/邮箱验证码登录
 *
 * 验证码通过 `sendCode(channel, account, 'login')` 获取，提交时放在 password 字段，
 * category 为 mobile/mail。
 *
 * @param account 手机号或邮箱
 * @param code 验证码
 * @param category 登录方式：mobile/mail
 * @param remember 记住登录状态
 */
export async function loginByCode(
  account: string,
  code: string,
  category: 'mobile' | 'mail',
  remember?: boolean,
): Promise<ApiResponse<LoginResult>> {
  return user.login({ username: account, password: code, category, remember });
}

/**
 * 完成 MFA 二步验证登录
 *
 * @param mfaToken 登录接口返回的挂起令牌
 * @param code Authenticator App 动态验证码
 */
export async function mfaVerify(mfaToken: string, code: string): Promise<ApiResponse<MfaVerifyResult>> {
  return user.mfaVerify({ mfaToken, code });
}

/** 查询 MFA 开启状态 */
export async function mfaStatus(): Promise<ApiResponse<{ enabled: boolean; available: boolean }>> {
  return user.mfaStatus();
}

/** 初始化 MFA，返回二维码 URI 与密钥 */
export async function mfaSetup(): Promise<ApiResponse<MfaSetupResult>> {
  return user.mfaSetup();
}

/** 激活 MFA，返回备用码 */
export async function mfaActivate(code: string): Promise<ApiResponse<{ backupCodes: string[] }>> {
  return user.mfaActivate(code);
}

/** 关闭 MFA */
export async function mfaDisable(code: string): Promise<ApiResponse<void>> {
  return user.mfaDisable(code);
}

/** 注销账号（不可恢复） */
export async function closeAccount(): Promise<ApiResponse<void>> {
  return user.closeAccount();
}

/** 获取第三方绑定列表 */
export async function getBinds(): Promise<ApiResponse<BindsResult>> {
  return user.binds();
}

/**
 * 解绑第三方平台
 *
 * @param provider OAuth 提供商名称
 */
export async function unbind(provider: string): Promise<ApiResponse<boolean>> {
  return user.unbind(provider);
}

/**
 * 获取 OAuth 回跳待注册预填信息
 *
 * @param token 后端回跳时携带的临时令牌
 */
export async function getOAuthPendingInfo(token: string): Promise<ApiResponse<OAuthPendingInfo>> {
  return user.getOAuthPendingInfo(token);
}

/**
 * 获取图片验证码（SVG 算数题）
 *
 * @returns captchaId 与 SVG 图片文本
 */
export async function getCaptcha(): Promise<ApiResponse<{ captchaId: string; image: string }>> {
  return user.getCaptcha();
}

/**
 * 切换当前租户
 *
 * 后端 [ApiController] 的 SwitchTenant(Int32 tenantId) 是简单参数，按查询字符串绑定；
 * tenantId=0（管理后台）是合法值，必须原样下发，不能改放 JSON 请求体或按真值过滤。
 * 同时清空可能由站点配置注入的租户头，避免旧租户的 X-Tenant 在服务端优先于 tenantId 查询参数。
 *
 * @param tenantId 0=管理后台，>0=租户编号
 * @returns 切换结果
 */
export async function switchTenant(tenantId: number): Promise<ApiResponse<boolean>> {
  return (await request.post('/Auth/SwitchTenant', undefined, {
    params: { tenantId },
    // 清空站点配置注入的租户头：服务端解析租户时优先信任头而非 Cookie，不清空会切换失败
    headers: { 'X-Tenant': '', 'X-Tenant-Id': '' },
  })) as unknown as ApiResponse<boolean>;
}

/**
 * 判断错误是否已由统一请求层提示过（业务错误走 onBusinessError，网络/HTTP 错误走 onResponseError）。
 * 页面 catch 中据此避免重复弹窗，仅在请求层没有消息可提示时才显示兜底文案。
 *
 * @param error 捕获到的异常
 * @returns 请求层已处理并展示错误时为 true
 */
export function isRequestLayerError(error: unknown): boolean {
  const e = error as { isAxiosError?: boolean; response?: { message?: string; }; } | null;
  return e?.isAxiosError === true || !!e?.response?.message;
}
