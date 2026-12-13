/**
 * API 调用层（框架无关）
 *
 * 统一 HTTP 客户端封装、Token 管理、错误处理、请求/响应拦截。
 * 所有皮肤包共享此模块，避免重复实现。
 */

// 核心工厂
export { createCubeApi, type CubeApi, type CubeApiOptions } from './cube';

// 服务接口识别与请求地址解析（/Auth /Sso /Cube 等不带 /api 前缀）
export { isServiceApiPath, getServiceBaseUrl, resolveRequestUrl } from './service-path';

// 底层构建块（高级用法）
export { createApiClient, createRequest, type ApiClientOptions, type TokenRefreshOptions, type ResponseErrorInfo } from './client';
export { TokenManager, type TokenStorage, extractTokenFromHash } from './token';
export {
  createUserApi,
  createMenuApi,
  createPageApi,
  createConfigApi,
  clearPageMetaCache,
  expandPageMeta,
  setMetaCacheTtl,
  MaxBatchDelete,
  passwordLoginWithChallenge,
  type PasswordLoginOptions,
} from './api';
export { createSiteApi } from './site';
export { createAreaApi, createAreaCascade, type AreaApi } from './area';

// 类型
export type {
  ApiResponse,
  FieldError,
  PageInfo,
  PageParams,
  DataField,
  PageSetting,
  RequiredPermissions,
  EntityMeta,
  PageMetaData,
  ToolbarItem,
  ToolbarKind,
  PageMeta,
  UserInfo,
  LoginResult,
  LoginConfig,
  TenantOption,
  SiteConfig,
  SiteLanguage,
  SiteLanguageInfo,
  SiteFeatures,
  SiteAiFeature,
  TenantItem,
  TenantMembership,
  TenantMembershipResult,
  ChallengeResult,
  CaptchaResult,
  ResetPasswordModel,
  OAuthProvider,
  MenuItem,
  RegisterModel,
  OAuthPendingInfo,
  AuthCategory,
  MfaVerifyResult,
  MfaSetupResult,
  ActivateModel,
  VerifyContactModel,
  VerifyStatus,
  UserBind,
  OAuthPlatform,
  BindsResult,
  ChangePasswordModel,
  ChangePasswordPolicy,
} from './types';
export { FieldKind, ApiError } from './types';

// 密码安全工具（RSA-OAEP 加密，配合 /Auth/Challenge 接口）
export { encryptPassword } from './crypto';
