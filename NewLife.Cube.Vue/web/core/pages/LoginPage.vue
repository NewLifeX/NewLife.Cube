<!--
  登录页 SFC — 品牌级沉浸式登录界面

  设计参考：cube-vue-login-design/login-forest-green.html
  核心理念：使用 Element Plus CSS 变量驱动全部配色，自动适配多主题（cyber/forest/aurora/industrial）与黑白模式。

  功能：
  1. onMounted 并行加载站点配置（共享 store：/Cube/Site）与 /Auth/LoginConfig（透传 ?tenant=），分别获取站点品牌/语言与登录能力
  2. 根据配置渲染密码表单 / OAuth 入口 / 版权信息
  3. 密码登录成功后写入 token 并跳回 redirect 页面
  4. OAuth 跳转 URL 统一为 /Sso/Login/{name}?source=front-end&redirect_uri={redirect}
  5. 当 login.password === false 且 oauth.length === 1 时自动跳转
  6. 品牌区与登录区采用响应式双栏布局，视觉样式跟随 Element Plus 主题 token
  7. 登录前即可切换语言，偏好仅存浏览器，服务端文案随 Accept-Language 刷新

  依赖：
  - core/configure 的 getConfig() 获取 baseUrl
  - core/utils/token 的 setAccessToken() 写入 token
  - core/stores/site 的 useSiteStore 加载站点品牌/语言（标题、favicon 同步生效）
  - core/utils/loginApi 的 fetchLoginConfig / loginByPassword 调用后端
  - @newlifex/cube 的类型定义
-->
<template>
  <div class="login-page">
    <div class="bg-layer" :style="backgroundStyle"></div>
    <div class="bg-glow"></div>

    <!-- 语言切换：登录前也允许选择，偏好仅保存在浏览器；站点锁定或关闭入口时不显示 -->
    <LanguageSwitch
      v-if="!siteConfig?.language?.locked && siteConfig?.language?.allowSwitch !== false"
      class="login-language"
      @change="reloadSiteConfig"
    />

    <main class="login-wrapper" v-loading="loading">
      <div class="login-card" :class="{ 'has-custom-background': !!siteConfig?.loginBackground }">
        <section class="login-brand-panel">
          <div class="brand">
            <img v-if="logoSrc" :src="logoSrc" class="brand-logo" alt="logo" />
            <!-- 默认魔方 Logo（使用 CSS 变量，随主题变色） -->
            <svg
              v-else
              class="brand-logo brand-logo--default"
              viewBox="0 0 56 56"
              fill="none"
              xmlns="http://www.w3.org/2000/svg"
              aria-hidden="true"
            >
              <rect x="8" y="8" width="40" height="40" rx="12" class="logo-bg" />
              <rect x="8" y="8" width="40" height="40" rx="12" class="logo-border" stroke-width="1.5" />
              <line x1="8" y1="21.5" x2="48" y2="21.5" class="logo-line" stroke-width="1.5" />
              <line x1="8" y1="34.5" x2="48" y2="34.5" class="logo-line" stroke-width="1.5" />
              <line x1="21.5" y1="8" x2="21.5" y2="48" class="logo-line" stroke-width="1.5" />
              <line x1="34.5" y1="8" x2="34.5" y2="48" class="logo-line" stroke-width="1.5" />
              <rect x="21.5" y="21.5" width="13" height="13" rx="3" class="logo-core" />
            </svg>
            <div class="brand-copy">
              <span class="brand-eyebrow">{{ t('login.workspaceBadge') }}</span>
              <p class="brand-name">{{ systemName }}</p>
              <p v-if="siteConfig?.loginTip" class="brand-hint">
                {{ siteConfig.loginTip }}
              </p>
            </div>
          </div>

          <div class="brand-showcase" aria-hidden="true">
            <div class="showcase-orbit showcase-orbit--outer"></div>
            <div class="showcase-orbit showcase-orbit--inner"></div>
            <div class="showcase-cube">
              <span></span>
              <span></span>
              <span></span>
              <span></span>
            </div>
            <span class="showcase-dot showcase-dot--one"></span>
            <span class="showcase-dot showcase-dot--two"></span>
            <span class="showcase-dot showcase-dot--three"></span>
          </div>
          <p class="brand-footnote">{{ t('login.brandTagline') }}</p>
        </section>

        <section class="login-form-panel" aria-labelledby="login-form-heading">
          <!-- 租户提示：登录前明确告知当前在哪个租户下，避免"登进去了才发现进错租户" -->
          <div v-if="showTenantBanner" class="tenant-context" data-cy="login-tenant-context">
            <span class="tenant-context-text">{{ t('login.tenantBanner', { name: currentTenantName }) }}</span>
            <el-select
              v-if="showTenantSwitch && tenantOptions.length > 0"
              :model-value="currentTenantId ?? undefined"
              class="tenant-context-switch"
              size="small"
              data-cy="login-tenant-switch"
              @update:model-value="handleTenantSwitch"
            >
              <el-option v-for="item in tenantOptions" :key="item.id" :label="item.name || item.code || String(item.id)" :value="item.id" />
            </el-select>
          </div>

          <header class="login-heading">
            <span class="heading-eyebrow">{{ t('login.welcomeEyebrow') }}</span>
            <h1 id="login-form-heading">{{ activeTab === 'register' ? t('login.tabRegister') : t('login.formHeading') }}</h1>
            <p>{{ t('login.formDescription') }}</p>
          </header>

          <!-- 登录/注册页签：未开放注册时只剩登录，不画页签 -->
          <div v-if="showRegister" class="login-tabs">
            <button
              type="button"
              class="login-tab"
              :class="{ active: activeTab === 'login' }"
              data-tab="Login"
              @click="switchTab('login')"
            >
              {{ t('login.tabLogin') }}
            </button>
            <button
              v-if="showRegister"
              type="button"
              class="login-tab"
              :class="{ active: activeTab === 'register' }"
              data-tab="Register"
              @click="switchTab('register')"
            >
              {{ t('login.tabRegister') }}
            </button>
          </div>

          <!-- 注册成功待激活提示（开启邮箱/手机验证时注册后进入） -->
          <div v-if="pendingActivation" class="pending-card">
            <div class="pending-icon">✉</div>
            <div class="pending-title">{{ t('login.pendingTitle') }}</div>
            <div class="pending-desc">
              {{ t('login.pendingDesc', {
                channel: pendingActivation.channels?.includes('mail') ? t('login.channelMail') : t('login.channelSms'),
                targets: pendingActivation.targets?.join(', ') ?? '',
              }) }}
            </div>
            <div class="pending-actions">
              <button type="button" class="login-btn pending-btn" @click="backToLogin">{{ t('login.backToLogin') }}</button>
              <button
                v-if="pendingActivation.targets?.length"
                type="button"
                class="link-btn"
                @click="resendPending"
              >
                {{ t('login.resend') }}
              </button>
            </div>
          </div>

          <!-- 登录 -->
          <template v-else-if="activeTab === 'login'">
            <!-- MFA 二步验证：账密通过后要求输入 Authenticator 动态码 -->
            <div v-if="mfaToken" class="login-form mfa-panel" data-cy="mfa-panel">
              <div class="mfa-hint">{{ t('login.mfaRequired') }}</div>
              <div class="input-group">
                <label class="input-label" for="login-mfa-code">{{ t('login.mfaCode') }}</label>
                <el-input
                  id="login-mfa-code"
                  v-model="mfaCode"
                  data-cy="mfa-code"
                  :placeholder="t('login.mfaCodePlaceholder')"
                  maxlength="6"
                  size="large"
                  @keyup.enter="handleMfaVerify"
                />
              </div>
              <button type="button" class="login-btn" :disabled="mfaSubmitting" @click="handleMfaVerify">
                <span class="login-btn-text">{{ mfaSubmitting ? t('login.verifying') : t('login.verify') }}</span>
              </button>
              <a class="forgot-link" @click="switchLoginMode(loginMode)">{{ t('login.backToLogin') }}</a>
            </div>

            <template v-else>
              <!-- 登录方式切换：密码 / 短信 / 邮箱 -->
              <div v-if="showModeSwitch" class="login-modes" data-cy="login-modes">
                <button
                  type="button"
                  class="login-mode-btn"
                  :class="{ active: loginMode === 'password' }"
                  data-cy="login-mode-password"
                  @click="switchLoginMode('password')"
                >
                  {{ t('login.passwordLogin') }}
                </button>
                <button
                  v-if="loginConfig?.login?.sms"
                  type="button"
                  class="login-mode-btn"
                  :class="{ active: loginMode === 'sms' }"
                  data-cy="login-mode-sms"
                  @click="switchLoginMode('sms')"
                >
                  {{ t('login.smsLogin') }}
                </button>
                <button
                  v-if="loginConfig?.login?.mail"
                  type="button"
                  class="login-mode-btn"
                  :class="{ active: loginMode === 'mail' }"
                  data-cy="login-mode-mail"
                  @click="switchLoginMode('mail')"
                >
                  {{ t('login.mailLogin') }}
                </button>
              </div>

              <!-- 密码登录表单（抽为独立展示组件，loginConfig 通过 prop 传入） -->
              <LoginForm
                v-if="loginMode === 'password' && showPasswordForm"
                :login-config="loginConfig ?? undefined"
                :submitting="submitting"
                :remember-enabled="config.auth.tokenRefresh?.enabled === true"
                @submit="handleLogin"
              />

              <!-- 短信/邮箱验证码登录 -->
              <form
                v-else-if="showCodeLogin && codeModeAvailable"
                class="login-form"
                data-cy="code-login-form"
                @submit.prevent="handleCodeLogin"
              >
                <div class="input-group">
                  <label class="input-label" for="login-code-account">
                    {{ loginMode === 'sms' ? t('security.mobile') : t('security.mail') }}
                  </label>
                  <el-input
                    id="login-code-account"
                    v-model="codeForm.account"
                    data-cy="code-account"
                    :placeholder="loginMode === 'sms' ? t('security.accountPlaceholderMobile') : t('security.accountPlaceholderMail')"
                    size="large"
                  />
                </div>
                <div class="input-group">
                  <label class="input-label" for="login-code-value">{{ t('security.code') }}</label>
                  <div class="code-row">
                    <el-input
                      id="login-code-value"
                      v-model="codeForm.code"
                      data-cy="code-value"
                      :placeholder="t('security.codePlaceholder')"
                      maxlength="6"
                      size="large"
                      @keyup.enter="handleCodeLogin"
                    />
                    <el-button :disabled="codeSending" size="large" @click="sendLoginCode">
                      {{ codeSending ? t('security.sending') : t('security.sendCode') }}
                    </el-button>
                  </div>
                </div>
                <div v-if="captcha" class="captcha-row">
                  <el-input
                    v-model="captchaCode"
                    data-cy="captcha-code"
                    :placeholder="t('login.captchaPlaceholder')"
                    size="large"
                  />
                  <img
                    v-if="captchaImageSrc"
                    :src="captchaImageSrc"
                    class="captcha-image"
                    :alt="t('login.captcha')"
                    @click="loadCaptcha"
                  />
                </div>
                <button type="submit" class="login-btn" :disabled="submitting">
                  <span class="login-btn-text">{{ submitting ? t('login.submitting') : t('login.tabLogin') }}</span>
                </button>
              </form>

              <!-- 密码登录需要图片验证码：登录接口返回 -6 后展示 -->
              <div v-if="loginMode === 'password' && showPasswordForm && captcha" class="captcha-row">
                <el-input
                  v-model="captchaCode"
                  data-cy="captcha-code"
                  :placeholder="t('login.captchaPlaceholder')"
                  size="large"
                />
                <img
                  v-if="captchaImageSrc"
                  :src="captchaImageSrc"
                  class="captcha-image"
                  :alt="t('login.captcha')"
                  @click="loadCaptcha"
                />
              </div>

              <!-- 忘记密码入口：走验证码重置，仅当站点开启短信/邮件通道时展示 -->
              <div v-if="loginMode === 'password' && showPasswordForm && showForgotPassword" class="forgot-row">
                <a class="forgot-link" data-cy="forgot-entry" @click="goForgotPassword">{{ t('login.forgotPassword') }}</a>
              </div>

              <!-- 未激活账号：重发激活入口 -->
              <div v-if="notActivated" class="resend-row">
                <span class="resend-text">{{ t('login.notActivated') }}</span>
                <a class="resend-link" @click="openResend">{{ t('login.resendActivation') }}</a>
              </div>

              <!-- OAuth / SSO 第三方登录入口 -->
              <div v-if="oauthProviders.length > 0" class="oauth-section">
                <div v-if="showPasswordForm || showCodeLogin" class="oauth-divider">
                  <div class="divider-line"></div>
                  <span class="divider-text">{{ t('login.otherMethods') }}</span>
                  <div class="divider-line"></div>
                </div>
                <div class="oauth-buttons">
                  <button
                    v-for="item in oauthProviders"
                    :key="item.name"
                    type="button"
                    class="oauth-btn"
                    :data-cy="`oauth-${item.name}`"
                    :title="oauthLabel(item)"
                    @click="handleOAuth(item.name)"
                  >
                    <span class="oauth-icon" aria-hidden="true">
                      <img
                        v-if="item.logo && !failedOAuthLogos.includes(item.name)"
                        :src="resolveLogo(item.logo)"
                        class="oauth-logo"
                        alt=""
                        @error="markOAuthLogoFailed(item.name)"
                      />
                      <span v-else class="oauth-fallback">{{ oauthLabel(item).slice(0, 1).toUpperCase() }}</span>
                    </span>
                    <span class="oauth-name">{{ oauthLabel(item) }}</span>
                  </button>
                </div>
              </div>
            </template>
          </template>

          <!-- 注册 -->
          <RegisterForm
            v-else
            :login-config="loginConfig ?? undefined"
            :submitting="submitting"
            :oauth-token="oauthToken || undefined"
            :oauth="oauthPending ?? undefined"
            @submit="handleRegister"
            @send-code="handleSendCode"
          />

          <!-- 配置加载失败提示 -->
          <div v-if="configError" class="config-error">
            {{ configError }}
          </div>

          <!-- 底部版权信息 -->
          <footer v-if="siteConfig?.copyright || siteConfig?.registration" class="login-footer">
            <div
              v-if="sanitizedCopyright"
              class="footer-copy"
              v-html="sanitizedCopyright"
            ></div>
            <div v-if="siteConfig?.registration" class="footer-registration">
              {{ siteConfig.registration }}
            </div>
          </footer>
        </section>
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox, ElOption, ElSelect } from 'element-plus';
import { getConfig } from '../configure';
import { setAccessToken, setRefreshToken, removeRefreshToken } from '../utils/token';
import { rememberLoginSession } from '../utils/tokenRefresh';
import {
  fetchLoginConfig,
  getCaptcha,
  getOAuthPendingInfo,
  loginByCode,
  loginByPassword,
  mfaVerify,
  registerByForm,
  sendCode,
  sendActivateCode,
} from '../utils/loginApi';
import { sanitizeHtml } from '../utils/sanitize';
import LoginForm from './LoginForm.vue';
import RegisterForm from './RegisterForm.vue';
import LanguageSwitch from '../components/LanguageSwitch.vue';
import { useSiteStore } from '../stores/site';
import type { LoginConfig, LoginResult, OAuthPendingInfo, OAuthProvider } from '@newlifex/cube';

// ── 路由与配置 ──────────────────────────────────────────────────────
const route = useRoute();
const router = useRouter();
const config = getConfig();
const siteStore = useSiteStore();
const { t } = useI18n();

/** 租户标识：登录链接可通过 ?tenant={id|code|name} 指定，未指定时由服务端按当前上下文解析 */
const tenant = computed<string | undefined>(() => {
  const value = route.query.tenant;
  const text = Array.isArray(value) ? value[0] : value;
  return text || undefined;
});

/** 登录页当前选中的租户编号。切换下拉后据此重新拉取登录配置 */
const selectedTenantId = ref<number | null>(null);

/** 是否显示当前租户提示。由服务端开关与当前租户名共同决定 */
const showTenantBanner = computed<boolean>(() => {
  const cfg = loginConfig.value;
  return cfg?.loginShowTenant === true && !!cfg.tenantName;
});

/** 是否显示登录页租户切换下拉 */
const showTenantSwitch = computed<boolean>(() => loginConfig.value?.loginTenantSwitch === true);

/** 可切换租户列表 */
const tenantOptions = computed(() => loginConfig.value?.tenants ?? []);

/** 当前租户名称。未解析到租户时回退编号，避免提示为空 */
const currentTenantName = computed<string>(() => {
  const cfg = loginConfig.value;
  if (cfg?.tenantName) return cfg.tenantName;
  const hit = tenantOptions.value.find((item) => item.id === selectedTenantId.value);
  return hit?.name || hit?.code || '';
});

/** 当前租户编号。服务端回传 Code 时按列表反查，保证下拉显示正确项 */
const currentTenantId = computed<number | null>(() => {
  if (selectedTenantId.value != null) return selectedTenantId.value;
  const code = loginConfig.value?.code;
  if (!code) return null;
  const hit = tenantOptions.value.find((item) => item.code === code);
  return hit?.id ?? null;
});

// ── 响应式状态 ──────────────────────────────────────────────────────
/** 配置加载中 */
const loading = ref<boolean>(true);
/** 表单提交中 */
const submitting = ref<boolean>(false);
/** 后端返回的登录配置 */
const loginConfig = ref<LoginConfig | null>(null);
/** 站点配置（品牌、语言、功能开关），由共享 store 统一缓存并写入标题/图标 */
const siteConfig = computed(() => siteStore.config);
/** 配置加载错误信息 */
const configError = ref<string>('');
/** 当前 Tab：login / register */
const activeTab = ref<'login' | 'register'>('login');
/** 记录图标加载失败的提供商，回退为仅显示文字。 */
const failedOAuthLogos = ref<string[]>([]);
/** 注册成功待激活信息（开启邮箱/手机验证时） */
const pendingActivation = ref<LoginResult | null>(null);
/** 登录时账号未激活（展示重发激活入口） */
const notActivated = ref<boolean>(false);
/** 未激活登录时记录的用户名，用于重发激活 */
const notActivatedAccount = ref<string>('');
/** 登录方式：密码 / 短信验证码 / 邮箱验证码 */
const loginMode = ref<'password' | 'sms' | 'mail'>('password');
/** 验证码登录表单 */
const codeForm = ref({ account: '', code: '' });
/** 正在发送验证码 */
const codeSending = ref(false);
/** 图片验证码（登录或发码需要时展示） */
const captcha = ref<{ captchaId: string; image: string } | null>(null);
const captchaCode = ref('');
/** MFA 挂起令牌（登录接口返回 449 时进入二步验证） */
const mfaToken = ref('');
const mfaCode = ref('');
const mfaSubmitting = ref(false);
/** OAuth 回跳注册临时令牌与预填信息 */
const oauthToken = ref('');
const oauthPending = ref<OAuthPendingInfo | null>(null);

// ── 计算属性 ────────────────────────────────────────────────────────
/** 是否显示密码表单 */
const showPasswordForm = computed<boolean>(() => loginConfig.value?.login?.password === true);

/** 是否允许任一验证码登录 */
const showCodeLogin = computed<boolean>(
  () => loginConfig.value?.login?.sms === true || loginConfig.value?.login?.mail === true,
);

/** 是否需要展示登录方式切换（密码与验证码至少各有一种可用） */
const showModeSwitch = computed<boolean>(() => showPasswordForm.value && showCodeLogin.value);

/** 当前验证码登录渠道是否可用 */
const codeModeAvailable = computed<boolean>(() =>
  loginMode.value === 'sms'
    ? loginConfig.value?.login?.sms === true
    : loginConfig.value?.login?.mail === true,
);

/** 版权 HTML 清洗后再渲染，避免站点配置被注入脚本 */
const sanitizedCopyright = computed<string>(() => sanitizeHtml(siteConfig.value?.copyright || ''));

/** 图片验证码地址：兼容 SVG 文本、data URI 与普通 URL */
const captchaImageSrc = computed<string>(() => {
  const image = captcha.value?.image ?? '';
  if (image.trimStart().startsWith('<svg')) return `data:image/svg+xml;charset=utf-8,${encodeURIComponent(image)}`;
  return image;
});

/**
 * 是否展示「忘记密码」入口
 *
 * 重置密码依赖通知通道，与后端约定一致：短信或邮件通道至少有一个开启才展示；
 * 两个都关时即便展示也无法收码，反而增加无效入口。
 */
const showForgotPassword = computed<boolean>(
  () => loginConfig.value?.login?.sms === true || loginConfig.value?.login?.mail === true,
);

/** 是否允许注册（显示注册 Tab） */
const showRegister = computed<boolean>(() => loginConfig.value?.register?.enabled === true);

/** OAuth 提供商列表 */
const oauthProviders = computed<OAuthProvider[]>(() => {
  return loginConfig.value?.oauth ?? [];
});

/** 系统名称 */
const systemName = computed<string>(() => {
  return siteConfig.value?.name || t('login.defaultSystemName');
});

/** 提供商显示名优先取昵称，为空时回退标识。 */
function oauthLabel(item: OAuthProvider): string {
  return item.nickName?.trim() || item.name;
}

function markOAuthLogoFailed(name: string): void {
  if (!failedOAuthLogos.value.includes(name)) failedOAuthLogos.value.push(name);
}

/** 登录页 Logo 地址。服务端未配置时兜底前端 config.base.logo，与导航栏 LogoBrand 口径一致 */
const logoSrc = computed<string>(() => {
  const logo = siteConfig.value?.logo || config.base.logo;
  if (!logo) return '';
  return resolveLogo(logo);
});

/** 背景样式（支持自定义背景图） */
const backgroundStyle = computed<Record<string, string>>(() => {
  const style: Record<string, string> = {};
  const bg = siteConfig.value?.loginBackground;
  if (bg) {
    style.backgroundImage = `url(${resolveLogo(bg)})`;
    style.backgroundSize = 'cover';
    style.backgroundPosition = 'center';
  }
  return style;
});

// 密码强度校验逻辑已抽到 LoginForm.vue（通过 prop 传入 loginConfig），本容器不再持有。

// ── 工具方法 ────────────────────────────────────────────────────────

/**
 * 解析 Logo / 背景图 URL
 * 后端返回的路径可能是相对路径（如 /sso/github.png）或绝对 URL
 *
 * 静态资源与 Sso 服务接口均在根路径（无 /api 前缀），故不拼接实体 baseUrl。
 * @param logo 后端返回的资源路径
 * @returns 完整 URL
 */
function resolveLogo(logo: string): string {
  if (!logo) return '';
  if (/^https?:\/\//i.test(logo)) return logo;
  if (logo.startsWith('//')) return `${window.location.protocol}${logo}`;
  return logo;
}

/**
 * 构建 OAuth 跳转 URL
 * 统一格式：/Sso/Login/{name}?source=front-end&redirect_uri={encodedRedirect}
 */
function buildOAuthUrl(name: string, redirectUri: string): string {
  return `/Sso/Login/${name}?source=front-end&redirect_uri=${encodeURIComponent(redirectUri)}`;
}

/**
 * 判断是否应自动跳转
 * 当密码登录被禁用且只有一个 OAuth 提供商时，直接跳转避免空白页
 */
function shouldAutoRedirect(): boolean {
  const cfg = loginConfig.value;
  if (!cfg) return false;
  const passwordEnabled = cfg.login?.password === true;
  const oauthCount = cfg.oauth?.length ?? 0;
  return !passwordEnabled && oauthCount === 1;
}

/** 清除指定字段的错误提示 */
// ── 事件处理 ────────────────────────────────────────────────────────

/**
 * 处理 OAuth 第三方登录跳转
 */
function handleOAuth(name: string): void {
  const redirectPath = (route.query.redirect as string) || '/';
  const redirectUri = `${window.location.origin}${redirectPath}`;
  window.location.href = buildOAuthUrl(name, redirectUri);
}

/** 切换登录方式 */
function switchLoginMode(mode: 'password' | 'sms' | 'mail'): void {
  loginMode.value = mode;
  codeForm.value.code = '';
  captchaCode.value = '';
  captcha.value = null;
  mfaToken.value = '';
  mfaCode.value = '';
}

/** 加载图片验证码（登录/发码前需要时） */
async function loadCaptcha(): Promise<void> {
  try {
    const res = await getCaptcha();
    if (res.code === 0 && res.data) captcha.value = res.data;
  } catch {
    // 验证码加载失败不阻塞用户重试
  }
}

/** 校验验证码登录账号格式 */
function validateCodeAccount(): boolean {
  const account = codeForm.value.account.trim();
  if (!account) {
    ElMessage.warning(loginMode.value === 'sms' ? t('security.enterMobile') : t('security.enterMail'));
    return false;
  }
  const valid = loginMode.value === 'sms'
    ? /^1[3-9]\d{9}$/.test(account)
    : /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(account);
  if (!valid) {
    ElMessage.warning(loginMode.value === 'sms' ? t('security.invalidMobile') : t('security.invalidMail'));
    return false;
  }
  return true;
}

/** 发送验证码登录验证码 */
async function sendLoginCode(): Promise<void> {
  if (!validateCodeAccount()) return;
  if ((loginConfig.value?.login?.captcha || loginConfig.value?.login?.sendCode) && !captcha.value) {
    await loadCaptcha();
  }
  if (loginConfig.value?.login?.sendCode && !captchaCode.value.trim()) {
    ElMessage.warning(t('login.captchaRequired'));
    return;
  }

  codeSending.value = true;
  try {
    const res = await sendCode(
      loginMode.value === 'sms' ? 'Sms' : 'Mail',
      codeForm.value.account.trim(),
      'login',
      captcha.value?.captchaId,
      captchaCode.value.trim() || undefined,
    );
    if (res.code === 0) {
      ElMessage.success(t('security.codeSent'));
      captchaCode.value = '';
      captcha.value = null;
    } else {
      ElMessage.error(res.message || t('security.codeSendFailed'));
      await loadCaptcha();
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('security.codeSendFailed'));
  } finally {
    codeSending.value = false;
  }
}

/**
 * 统一处理登录响应
 *
 * 覆盖成功、图片验证码（-6）、MFA（449）与账号未激活四类分支。
 */
async function applyLoginResult(
  res: Awaited<ReturnType<typeof loginByPassword>>,
  account: string,
  remember = false,
): Promise<void> {
  // 图片验证码：后端返回 -6 + captchaId/image，重新提交时携带
  if (res.code === -6) {
    const data = res.data as unknown as { captchaId?: string; captchaImage?: string; captchaUrl?: string } | null;
    if (data?.captchaId) {
      captcha.value = { captchaId: data.captchaId, image: data.captchaImage || data.captchaUrl || '' };
    } else {
      await loadCaptcha();
    }
    ElMessage.warning(res.message || t('login.captchaRequired'));
    return;
  }

  // MFA：账密通过但需要二次验证，挂起令牌放 data.mfaToken，兼容旧版 message=mfa_required:xxx
  const mfa = (res.data as unknown as { mfaToken?: string } | null)?.mfaToken
    || res.message?.match(/mfa_required:(\S+)/)?.[1];
  if (res.code === 449 || mfa) {
    mfaToken.value = mfa || '';
    mfaCode.value = '';
    ElMessage.info(t('login.mfaRequired'));
    return;
  }

  if (res.code === 0 && res.data?.accessToken) {
    setAccessToken(res.data.accessToken);
    if (res.data.refreshToken) {
      setRefreshToken(res.data.refreshToken);
    } else if (config.auth.tokenRefresh?.enabled) {
      removeRefreshToken();
    }
    if (config.auth.tokenRefresh?.enabled) {
      rememberLoginSession(remember, account);
    }
    ElMessage.success(t('login.loginSuccess'));
    const redirect = (route.query.redirect as string) || '/';
    router.push(redirect);
    return;
  }

  // 账号未激活（需邮箱/手机验证）：展示重发激活入口
  if (res.message?.includes('未激活')) {
    notActivated.value = true;
    notActivatedAccount.value = account;
  }
  ElMessage.error(res.message || t('login.loginFailed'));
}

/**
 * 处理密码登录提交（容器层：仅负责与服务端交互）。
 * 客户端校验已前置到 LoginForm，校验通过才会 emit('submit')。
 */
async function handleLogin(payload: { username: string; password: string; remember?: boolean }): Promise<void> {
  submitting.value = true;
  try {
    const res = config.auth.tokenRefresh?.enabled
      ? await loginByPassword(
          payload.username,
          payload.password,
          captcha.value?.captchaId,
          captchaCode.value.trim() || undefined,
          payload.remember === true,
        )
      : await loginByPassword(
          payload.username,
          payload.password,
          captcha.value?.captchaId,
          captchaCode.value.trim() || undefined,
        );

    await applyLoginResult(res, payload.username, payload.remember === true);
    captchaCode.value = '';
    if (res.code === 0) captcha.value = null;
  } catch (err: unknown) {
    const message = err instanceof Error ? err.message : t('login.networkError');
    ElMessage.error(message);
  } finally {
    submitting.value = false;
  }
}

/** 短信/邮箱验证码登录 */
async function handleCodeLogin(): Promise<void> {
  if (!validateCodeAccount()) return;
  if (!codeForm.value.code.trim()) {
    ElMessage.warning(t('security.enterCode'));
    return;
  }

  submitting.value = true;
  try {
    const res = await loginByCode(
      codeForm.value.account.trim(),
      codeForm.value.code.trim(),
      loginMode.value === 'sms' ? 'mobile' : 'mail',
      config.auth.tokenRefresh?.enabled === true,
    );
    await applyLoginResult(res, codeForm.value.account.trim(), config.auth.tokenRefresh?.enabled === true);
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('login.networkError'));
  } finally {
    submitting.value = false;
  }
}

/** 完成 MFA 二步验证 */
async function handleMfaVerify(): Promise<void> {
  if (!mfaCode.value.trim()) {
    ElMessage.warning(t('login.mfaCodeRequired'));
    return;
  }
  mfaSubmitting.value = true;
  try {
    const res = await mfaVerify(mfaToken.value, mfaCode.value.trim());
    if (res.code === 0 && res.data?.accessToken) {
      setAccessToken(res.data.accessToken);
      if (res.data.refreshToken) setRefreshToken(res.data.refreshToken);
      ElMessage.success(t('login.loginSuccess'));
      const redirect = (route.query.redirect as string) || '/';
      router.push(redirect);
    } else {
      ElMessage.error(res.message || t('login.mfaFailed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('login.mfaFailed'));
  } finally {
    mfaSubmitting.value = false;
  }
}

// ── 注册 / 激活 / 重发 ──────────────────────────────────────────────

/** 切换登录/注册 Tab */
function switchTab(tab: 'login' | 'register'): void {
  activeTab.value = tab;
  notActivated.value = false;
}

/** 注册待激活后返回登录 */
function backToLogin(): void {
  pendingActivation.value = null;
  activeTab.value = 'login';
}

/** 判断账号是邮箱还是手机号 */
function detectChannel(account: string): 'mail' | 'sms' {
  return /^1[3-9]\d{9}$/.test(account) ? 'sms' : 'mail';
}

/**
 * 处理注册提交（容器层：仅负责与服务端交互）。
 * 开启邮箱/手机验证时，注册成功返回 pendingActivation，展示待激活提示。
 */
async function handleRegister(payload: {
  category: string;
  username?: string;
  email?: string;
  mobile?: string;
  password: string;
  confirmPassword: string;
  code?: string;
  oauthToken?: string;
}): Promise<void> {
  submitting.value = true;
  notActivated.value = false;
  try {
    // password 注册即默认用户名密码注册（category 缺省），邮箱/手机验证码注册传 mobile/mail，OAuth 回跳传 oauth
    const category =
      payload.category === 'password' ? undefined : (payload.category as 'mobile' | 'mail' | 'oauth');
    const res = await registerByForm({
      category,
      username: payload.username,
      email: payload.email,
      mobile: payload.mobile,
      password: payload.password,
      confirmPassword: payload.confirmPassword,
      code: payload.code,
      oauthToken: payload.oauthToken || oauthToken.value || undefined,
    });

    if (res.code === 0) {
      if (res.data?.pendingActivation) {
        // 待激活：展示激活邮件/短信已发送
        pendingActivation.value = res.data;
      } else if (res.data?.accessToken) {
        // 注册成功已登录
        setAccessToken(res.data.accessToken);
        if (res.data.refreshToken) {
          setRefreshToken(res.data.refreshToken);
        }
        ElMessage.success(t('login.registerSuccessRedirect'));
        const redirect = (route.query.redirect as string) || '/';
        router.push(redirect);
      } else {
        ElMessage.success(res.message || t('login.registerSuccess'));
        activeTab.value = 'login';
      }
    } else {
      ElMessage.error(res.message || t('login.registerFailed'));
    }
  } catch (err: unknown) {
    const message = err instanceof Error ? err.message : t('login.networkError');
    ElMessage.error(message);
  } finally {
    submitting.value = false;
  }
}

/**
 * 处理注册表单发码（channel: mail/sms）
 */
async function handleSendCode(channel: 'mail' | 'sms', account: string): Promise<void> {
  try {
    const res = await sendCode(channel === 'mail' ? 'Mail' : 'Sms', account, 'register');
    if (res.code === 0) {
      ElMessage.success(t('security.codeSent'));
    } else {
      ElMessage.error(res.message || t('security.codeSendFailed'));
    }
  } catch (err: unknown) {
    const message = err instanceof Error ? err.message : t('security.codeSendFailed');
    ElMessage.error(message);
  }
}

/**
 * 未激活登录后「重新发送激活」：弹出输入框填写邮箱/手机号
 */
async function openResend(): Promise<void> {
  try {
    const { value } = await ElMessageBox.prompt(
      t('login.resendPrompt'),
      t('login.resendActivation'),
      {
        inputValue: notActivatedAccount.value || '',
        inputPattern: /^([\w.+-]+@[\w-]+(\.[\w-]+)+|1[3-9]\d{9})$/,
        inputErrorMessage: t('login.resendPromptInvalid'),
        confirmButtonText: t('login.send'),
        cancelButtonText: t('button.cancel'),
      },
    );
    if (value) {
      await doResend(detectChannel(value), value.trim());
    }
  } catch {
    // 用户取消
  }
}

/** 注册待激活后「重新发送」 */
async function resendPending(): Promise<void> {
  const targets = pendingActivation.value?.targets ?? [];
  if (targets.length === 0) return;
  const account = targets[0];
  await doResend(detectChannel(account), account);
}

/**
 * 前往忘记密码页（验证码重置，走匿名接口）
 *
 * 重置成功后由找回密码页自行跳回登录页，这里不额外记录状态。
 */
function goForgotPassword(): void {
  router.push('/forgot-password');
}

/** 调用重发激活接口 */
async function doResend(channel: 'mail' | 'sms', account: string): Promise<void> {
  try {
    const res = await sendActivateCode(channel === 'mail' ? 'Mail' : 'Sms', account);
    if (res.code === 0) {
      ElMessage.success(res.message || t('login.activationResent'));
    } else {
      ElMessage.error(res.message || t('login.resendFailed'));
    }
  } catch (err: unknown) {
    const message = err instanceof Error ? err.message : t('login.resendFailed');
    ElMessage.error(message);
  }
}

// ── 生命周期 ────────────────────────────────────────────────────────

/**
 * 重新获取站点配置
 *
 * 语言切换后服务端可能返回不同语言的站点文案，需要重新拉取；失败时保留当前品牌信息。
 */
async function reloadSiteConfig(): Promise<void> {
  try {
    await siteStore.load(tenant.value, true);
  } catch {
    // 站点配置是可选增强，失败不阻塞登录页
  }
}

onMounted(async () => {
  // OAuth 回跳未绑定：后端重定向到 /register?oauthToken=xxx，进入注册页并拉取预填信息
  const token = typeof route.query.oauthToken === 'string' ? route.query.oauthToken : '';
  if (token) {
    oauthToken.value = token;
    activeTab.value = 'register';
    try {
      const pending = await getOAuthPendingInfo(token);
      if (pending.code === 0 && pending.data) oauthPending.value = pending.data;
    } catch {
      // 预填信息过期不阻塞手动注册
    }
  } else if (route.path === '/register') {
    activeTab.value = 'register';
  }

  const [, loginResult] = await Promise.allSettled([siteStore.load(tenant.value, true), fetchLoginConfig(tenant.value)]);

  if (loginResult.status === 'fulfilled') {
    const res = loginResult.value;
    if (res.code === 0 && res.data) {
      loginConfig.value = res.data;

      // 未开放密码登录时，自动切到可用的验证码登录
      if (res.data.login?.password !== true) {
        loginMode.value = res.data.login?.sms === true ? 'sms' : res.data.login?.mail === true ? 'mail' : 'password';
      }

      // 自动跳转：禁用密码 + 单第三方
      if (shouldAutoRedirect() && loginConfig.value.oauth?.[0]) {
        loading.value = false;
        handleOAuth(loginConfig.value.oauth[0].name);
        return;
      }

      // 登录需要图片验证码时提前加载，避免用户提交后才看到验证码
      if (loginConfig.value.login?.captcha) await loadCaptcha();
    } else {
      configError.value = res.message || t('login.configLoadFailed');
    }
  } else {
    const reason = loginResult.reason;
    configError.value = reason instanceof Error ? reason.message : t('login.configLoadFailed');
  }

  loading.value = false;
});

/** 切换登录页租户：只更新本地选择并重新拉取登录配置，未登录因此不刷新页面 */
async function handleTenantSwitch(tenantId: number | null) {
  if (tenantId == null) return;

  selectedTenantId.value = tenantId;
  const target = tenantOptions.value.find((item) => item.id === tenantId);
  const key = target?.code || String(tenantId);

  try {
    const res = await fetchLoginConfig(key);
    if (res.code === 0 && res.data) {
      loginConfig.value = res.data;
      // 换租户后验证码策略、OAuth 列表都可能变化，重新评估验证码
      if (res.data.login?.captcha) await loadCaptcha();
    }
  } catch {
    // 切换失败保留原配置，避免登录页整体不可用
  }
}
</script>

<style scoped>
/* 登录页采用独立的双栏外壳，配色继承所在站点主题；服务端上传的品牌资源优先。 */
.login-page {
  position: relative;
  isolation: isolate;
  display: grid;
  place-items: center;
  min-height: 100vh;
  min-height: 100dvh;
  overflow-x: hidden;
  overflow-y: auto;
  color: var(--el-text-color-primary);
  background: var(--el-bg-color-page);
}

.login-language {
  position: absolute;
  inset-block-start: 24px;
  inset-inline-end: 32px;
  z-index: 20;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 999px;
  color: var(--el-text-color-regular);
  background: var(--el-bg-color-overlay);
  box-shadow: var(--el-box-shadow-lighter);
}

.login-language:hover {
  border-color: var(--el-color-primary-light-5);
  color: var(--el-text-color-primary);
}

.login-language :deep(.el-dropdown-link) {
  gap: 4px;
  font-size: 13px;
  font-weight: 500;
}

.bg-layer,
.bg-glow {
  position: fixed;
  inset: 0;
  pointer-events: none;
}

.bg-layer {
  z-index: 0;
  background: linear-gradient(
    135deg,
    color-mix(in srgb, var(--el-color-primary-light-8) 72%, var(--el-bg-color-page)) 0%,
    var(--el-bg-color-page) 48%,
    color-mix(in srgb, var(--el-color-primary-light-9) 80%, var(--el-bg-color-page)) 100%
  );
}

.bg-layer[style*='background-image'] {
  background-size: cover;
  background-position: center;
}

.bg-glow {
  z-index: 1;
  background-image:
    radial-gradient(ellipse at 9% 18%, var(--el-color-primary-light-7) 0%, transparent 43%),
    radial-gradient(ellipse at 95% 88%, var(--el-color-primary-light-8) 0%, transparent 44%);
  opacity: 0.7;
}

.login-wrapper {
  position: relative;
  z-index: 10;
  width: min(100% - 48px, 1080px);
  margin-inline: auto;
  padding-block: 64px 32px;
}

.login-card {
  position: relative;
  display: grid;
  grid-template-columns: minmax(0, 0.94fr) minmax(0, 1.06fr);
  min-width: 0;
  overflow: hidden;
  border: 1px solid var(--el-border-color-light);
  border-radius: 28px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--el-box-shadow);
  animation: login-appear 0.42s cubic-bezier(0.16, 1, 0.3, 1) both;
}

.login-card.has-custom-background {
  box-shadow: var(--el-box-shadow-dark);
}

.login-brand-panel {
  position: relative;
  isolation: isolate;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 32px;
  min-width: 0;
  overflow: hidden;
  padding: 46px 42px 36px;
  border-inline-end: 1px solid var(--el-color-primary-light-8);
  background:
    radial-gradient(circle at 105% 22%, var(--el-color-primary-light-7), transparent 55%),
    linear-gradient(145deg, var(--el-color-primary-light-9), var(--el-fill-color-light));
}

.login-brand-panel::before {
  content: '';
  position: absolute;
  inset-block-start: 0;
  inset-inline: 0;
  height: 4px;
  background: linear-gradient(90deg, var(--el-color-primary), var(--el-color-primary-light-5));
}

.brand,
.brand-copy {
  min-width: 0;
}

.brand {
  position: relative;
  z-index: 2;
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 8px;
}

.brand-logo {
  width: 56px;
  height: 56px;
  margin-bottom: 22px;
  border-radius: 16px;
  object-fit: contain;
  box-shadow: var(--el-box-shadow-lighter);
}

.brand-logo--default {
  background: var(--el-color-primary-light-9);
  box-shadow: none;
}

.brand-logo--default .logo-bg {
  fill: var(--el-color-primary);
  opacity: 0.1;
}

.brand-logo--default .logo-border {
  stroke: var(--el-color-primary);
  fill: none;
}

.brand-logo--default .logo-line {
  stroke: var(--el-color-primary);
  opacity: 0.5;
}

.brand-logo--default .logo-core {
  fill: var(--el-color-primary);
}

.brand-eyebrow,
.heading-eyebrow {
  display: block;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 600;
  line-height: 1.5;
  letter-spacing: 0.09em;
}

.brand-name {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: clamp(28px, 3vw, 40px);
  font-weight: 700;
  line-height: 1.25;
  letter-spacing: -0.035em;
  overflow-wrap: anywhere;
}

.brand-hint {
  max-width: 38ch;
  margin: 14px 0 0;
  color: var(--el-text-color-regular);
  font-size: 15px;
  line-height: 1.8;
  overflow-wrap: anywhere;
}

.brand-showcase {
  position: relative;
  align-self: center;
  width: min(100%, 272px);
  aspect-ratio: 1.5;
  color: var(--el-color-primary);
}

.showcase-orbit {
  position: absolute;
  top: 50%;
  left: 50%;
  border: 1px solid var(--el-color-primary-light-5);
  border-radius: 50%;
  transform: translate(-50%, -50%) rotate(-17deg);
}

.showcase-orbit--outer {
  width: 87%;
  aspect-ratio: 1.7;
}

.showcase-orbit--inner {
  width: 65%;
  aspect-ratio: 1.7;
  border-color: var(--el-color-primary-light-7);
  transform: translate(-50%, -50%) rotate(32deg);
}

.showcase-cube {
  position: absolute;
  top: 50%;
  left: 50%;
  display: grid;
  grid-template-columns: repeat(2, 35px);
  gap: 11px;
  padding: 18px;
  border: 1px solid var(--el-color-primary-light-5);
  border-radius: 25px;
  background: color-mix(in srgb, var(--el-bg-color-overlay) 86%, transparent);
  box-shadow: var(--el-box-shadow);
  transform: translate(-50%, -50%) rotate(-9deg);
}

.showcase-cube span {
  height: 35px;
  border-radius: 10px;
  background: var(--el-color-primary-light-7);
}

.showcase-cube span:nth-child(2),
.showcase-cube span:nth-child(3) {
  background: var(--el-color-primary);
}

.showcase-dot {
  position: absolute;
  border-radius: 50%;
  background: var(--el-color-primary);
}

.showcase-dot--one {
  top: 16%;
  right: 13%;
  width: 12px;
  height: 12px;
}

.showcase-dot--two {
  bottom: 15%;
  left: 10%;
  width: 8px;
  height: 8px;
  opacity: 0.55;
}

.showcase-dot--three {
  right: 20%;
  bottom: 25%;
  width: 5px;
  height: 5px;
  opacity: 0.32;
}

.brand-footnote {
  position: relative;
  z-index: 2;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.6;
}

.login-form-panel {
  display: flex;
  flex-direction: column;
  justify-content: center;
  gap: 22px;
  min-width: 0;
  width: 100%;
  max-width: 516px;
  margin-inline: auto;
  padding: 42px 46px 32px;
}

.login-heading {
  margin-bottom: 2px;
}

.login-heading h1 {
  margin: 6px 0 10px;
  color: var(--el-text-color-primary);
  font-size: clamp(25px, 2.4vw, 30px);
  font-weight: 650;
  line-height: 1.35;
  letter-spacing: -0.025em;
  overflow-wrap: anywhere;
}

.login-heading p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 14px;
  line-height: 1.7;
}

.tenant-context {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-width: 0;
  padding: 10px 12px;
  border: 1px solid var(--el-color-primary-light-8);
  border-radius: 12px;
  background: var(--el-color-primary-light-9);
  color: var(--el-text-color-regular);
  font-size: 13px;
}

.tenant-context-text {
  line-height: 1.6;
  overflow-wrap: anywhere;
}

.tenant-context-switch {
  flex-shrink: 0;
  width: 160px;
}

.login-tabs,
.login-modes {
  display: flex;
  gap: 4px;
  padding: 4px;
  border-radius: 12px;
  background: var(--el-fill-color-light);
}

.login-tab,
.login-mode-btn {
  height: 36px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: inherit;
  font-size: 13px;
  cursor: pointer;
  transition: color 0.15s ease, background 0.15s ease, box-shadow 0.15s ease;
}

.login-tab {
  flex: 1;
  font-weight: 500;
}

.login-mode-btn {
  flex: 1;
  padding-inline: 8px;
}

.login-tab:hover:not(.active),
.login-mode-btn:hover:not(.active) {
  color: var(--el-text-color-primary);
}

.login-tab.active,
.login-mode-btn.active {
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-primary);
  font-weight: 600;
  box-shadow: var(--el-box-shadow-lighter);
}

.login-tabs:focus-within,
.login-modes:focus-within {
  box-shadow: 0 0 0 2px var(--el-color-primary-light-8);
}

.login-tab:focus-visible,
.login-mode-btn:focus-visible,
.login-btn:focus-visible,
.pending-btn:focus-visible,
.link-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 3px;
}

.login-form {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.input-group {
  display: flex;
  flex-direction: column;
  gap: 7px;
}

.input-label {
  color: var(--el-text-color-regular);
  font-size: 13px;
  font-weight: 500;
}

.login-form :deep(.el-input__wrapper),
.captcha-row :deep(.el-input__wrapper) {
  height: 46px;
  min-height: 46px;
  padding-inline: 13px;
  border: 1px solid var(--el-border-color);
  border-radius: 10px;
  background: var(--el-fill-color-blank);
  box-shadow: none;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.login-form :deep(.el-input__wrapper:hover),
.captcha-row :deep(.el-input__wrapper:hover) {
  border-color: var(--el-color-primary-light-5);
}

.login-form :deep(.el-input__wrapper.is-focus),
.captcha-row :deep(.el-input__wrapper.is-focus) {
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 3px var(--el-color-primary-light-8);
}

.login-form :deep(.el-input__prefix-inner) {
  color: var(--el-text-color-placeholder);
  transition: color 0.15s ease;
}

.login-form :deep(.el-input__wrapper.is-focus .el-input__prefix-inner) {
  color: var(--el-color-primary);
}

.login-form :deep(.el-input__inner) {
  color: var(--el-text-color-primary);
}

.login-form :deep(.el-input__inner::placeholder) {
  color: var(--el-text-color-placeholder);
}

.login-form :deep(.el-input.is-error .el-input__wrapper) {
  border-color: var(--el-color-danger);
  box-shadow: 0 0 0 3px var(--el-color-danger-light-8);
}

.input-error {
  color: var(--el-color-danger);
  font-size: 12px;
  line-height: 1.5;
}

.login-btn {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  width: 100%;
  min-height: 46px;
  padding: 0 18px;
  border: 0;
  border-radius: 10px;
  background: var(--el-color-primary);
  color: var(--el-color-white);
  font-family: inherit;
  font-size: 14px;
  font-weight: 600;
  letter-spacing: 0.02em;
  cursor: pointer;
  transition: transform 0.15s ease, box-shadow 0.15s ease, background 0.15s ease;
}

.login-btn:hover:not(:disabled) {
  background: var(--el-color-primary-light-3);
  box-shadow: 0 6px 18px var(--el-color-primary-light-7);
  transform: translateY(-1px);
}

.login-btn:active:not(:disabled) {
  transform: translateY(0);
}

.login-btn:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}

.login-btn.loading .login-btn-text {
  opacity: 0;
}

.login-btn-spinner {
  display: none;
  position: absolute;
  width: 20px;
  height: 20px;
  border: 2px solid var(--el-color-white);
  border-top-color: transparent;
  border-radius: 50%;
  animation: login-spin 0.7s linear infinite;
}

.login-btn.loading .login-btn-spinner {
  display: block;
}

.pending-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 10px;
  padding-block: 8px;
  text-align: center;
}

.pending-icon {
  display: grid;
  place-items: center;
  width: 52px;
  height: 52px;
  border-radius: 16px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 26px;
}

.pending-title {
  font-size: 18px;
  font-weight: 600;
}

.pending-desc {
  color: var(--el-text-color-regular);
  font-size: 14px;
  line-height: 1.8;
  overflow-wrap: anywhere;
}

.pending-desc strong {
  color: var(--el-color-primary);
  word-break: break-all;
}

.pending-actions {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 10px;
  width: 100%;
  margin-top: 4px;
}

.link-btn {
  padding: 4px 8px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--el-color-primary);
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.link-btn:hover {
  text-decoration: underline;
}

.forgot-row {
  display: flex;
  justify-content: flex-end;
  margin-top: -4px;
  font-size: 13px;
}

.forgot-link,
.resend-link {
  color: var(--el-color-primary);
  cursor: pointer;
  text-decoration: none;
  border-radius: 4px;
}

.forgot-link:hover,
.resend-link:hover {
  text-decoration: underline;
}

.resend-row {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  font-size: 13px;
  line-height: 1.6;
}

.resend-text {
  color: var(--el-text-color-secondary);
}

.code-row,
.captcha-row {
  display: flex;
  align-items: center;
  gap: 8px;
}

.code-row .el-input,
.captcha-row .el-input {
  flex: 1;
  min-width: 0;
}

.captcha-image {
  width: 128px;
  height: 46px;
  border: 1px solid var(--el-border-color);
  border-radius: 10px;
  object-fit: contain;
  cursor: pointer;
}

.mfa-hint {
  color: var(--el-text-color-regular);
  font-size: 13px;
  line-height: 1.7;
}

.oauth-section {
  margin-top: 4px;
}

.oauth-divider {
  display: flex;
  align-items: center;
  gap: 12px;
  margin-bottom: 16px;
}

.divider-line {
  flex: 1;
  height: 1px;
  background: var(--el-border-color-lighter);
}

.divider-text {
  color: var(--el-text-color-secondary);
  font-size: 12px;
  white-space: nowrap;
}

.oauth-buttons {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 6px 4px;
  padding: 6px 0 2px;
}

.oauth-btn {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 7px;
  min-width: 0;
  padding: 8px 4px;
  border: 0;
  border-radius: 12px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: inherit;
  cursor: pointer;
  transition: background 0.15s ease, color 0.15s ease;
}

.oauth-btn:hover {
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
}

.oauth-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 2px;
}

.oauth-icon {
  display: grid;
  place-items: center;
  width: 44px;
  height: 44px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color-overlay);
  transition: border-color 0.15s ease, background 0.15s ease, box-shadow 0.15s ease;
}

.oauth-btn:hover .oauth-icon {
  border-color: var(--el-color-primary-light-5);
  background: var(--el-color-primary-light-9);
  box-shadow: var(--el-box-shadow-lighter);
}

.oauth-logo {
  width: 24px;
  height: 24px;
  object-fit: contain;
}

.oauth-fallback {
  color: var(--el-color-primary);
  font-size: 16px;
  font-weight: 600;
  line-height: 1;
}

.oauth-name {
  width: 100%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  text-align: center;
  font-size: 12px;
  font-weight: 400;
  line-height: 1.35;
}

.config-error {
  padding: 10px 14px;
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 10px;
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
  font-size: 13px;
  line-height: 1.6;
  text-align: center;
}

.login-form :deep(.el-checkbox__label) {
  color: var(--el-text-color-regular);
  font-size: 13px;
}

.login-footer {
  padding-top: 18px;
  border-top: 1px solid var(--el-border-color-lighter);
  text-align: center;
}

.footer-copy {
  max-width: 100%;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.6;
  overflow-wrap: anywhere;
}

/* 版权 HTML 来自后端配置：图片与表格不得撑破表单区。 */
.footer-copy :deep(img) {
  max-width: 100%;
  max-height: 160px;
  object-fit: contain;
}

.footer-copy :deep(table) {
  max-width: 100%;
}

.footer-copy :deep(a) {
  color: var(--el-color-primary);
  text-decoration: none;
}

.footer-registration {
  margin-top: 4px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.6;
}

@keyframes login-appear {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

@keyframes login-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 900px) {
  .login-wrapper {
    width: min(100% - 32px, 560px);
    padding-block: 64px 24px;
  }

  .login-card {
    grid-template-columns: minmax(0, 1fr);
    border-radius: 22px;
  }

  .login-brand-panel {
    gap: 20px;
    padding: 30px 32px 24px;
    border-inline-end: 0;
    border-block-end: 1px solid var(--el-color-primary-light-8);
  }

  .brand {
    gap: 6px;
  }

  .brand-logo {
    width: 44px;
    height: 44px;
    margin-bottom: 10px;
    border-radius: 12px;
  }

  .brand-name {
    font-size: 26px;
  }

  .brand-hint {
    margin-top: 8px;
    font-size: 14px;
    line-height: 1.65;
  }

  .brand-showcase,
  .brand-footnote {
    display: none;
  }

  .login-form-panel {
    max-width: 516px;
    padding: 28px 32px;
  }
}

@media (max-width: 520px) {
  .oauth-buttons {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }

  .login-page {
    display: block;
  }

  .login-language {
    position: fixed;
    inset-block-start: 12px;
    inset-inline-end: 12px;
  }

  .login-wrapper {
    width: 100%;
    padding: 56px 12px 16px;
  }

  .login-card {
    border-radius: 18px;
  }

  .login-brand-panel {
    padding: 24px 22px 20px;
  }

  .login-form-panel {
    gap: 18px;
    padding: 24px 22px;
  }

  .login-heading h1 {
    font-size: 24px;
  }

  .tenant-context {
    flex-wrap: wrap;
  }

  .tenant-context-switch {
    width: 100%;
  }

  .captcha-row {
    flex-wrap: wrap;
  }

  .captcha-image {
    margin-inline: auto;
  }
}

@media (prefers-reduced-motion: reduce) {
  .login-card {
    animation: none;
  }

  .login-tab,
  .login-mode-btn,
  .login-btn,
  .oauth-btn,
  .oauth-icon {
    transition: none;
  }
}
</style>