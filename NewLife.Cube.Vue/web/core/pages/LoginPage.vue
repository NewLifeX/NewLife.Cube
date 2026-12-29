<!--
  登录页 SFC — Vue 设计稿 47 / 53 对开认证页

  设计参考：Doc/UI设计/设计稿/Vue（Vue-设计稿.html 的登录画面）
  核心理念：AuthShell 统一认证壳层；配色全部来自 --el-* / --wb-* 主题令牌，
  自动适配六套主题与深浅色，不改变布局与控件位置。

  功能：
  1. onMounted 并行加载站点配置（共享 store：/Cube/Site）与 /Auth/LoginConfig（透传 ?tenant=），分别获取站点品牌/语言与登录能力
  2. 根据配置渲染密码表单 / OAuth 入口 / 版权信息
  3. 密码登录成功后写入 token 并跳回 redirect 页面
  4. OAuth 跳转 URL 统一为 /Sso/Login/{name}?source=front-end&redirect_uri={redirect}
  5. 当 login.password === false 且 oauth.length === 1 时自动跳转
  6. 品牌区与登录区采用响应式 47 / 53 双栏布局，≤992px 收为单列
  7. 登录前即可切换语言，偏好仅存浏览器，服务端文案随 Accept-Language 刷新
  8. 登录背景从 /api/Cube/Vue/LoginBackground 读取（仅 HTTPS 或站内地址），失败回退内置山水
  9. 忘记密码、账号激活页共用 AuthShell 登录壳层

  依赖：
  - core/configure 的 getConfig() 获取 baseUrl
  - core/utils/token 的 setAccessToken() 写入 token
  - core/stores/site 的 useSiteStore 加载站点品牌/语言（标题、favicon 同步生效）
  - core/utils/loginApi 的 fetchLoginConfig / loginByPassword 调用后端
  - @newlifex/cube 的类型定义
-->
<template>
  <component
    :is="shellComponent"
    :title="activeTab === 'register' ? t('login.tabRegister') : t('login.formHeading')"
    :description="t('login.formDescription')"
    :eyebrow="t('login.welcomeEyebrow')"
    :brand-description="siteStore.config?.loginTip || ''"
    heading-id="login-form-heading"
    :background-image="backgroundImage"
    :loading="loading"
    :showcase-class="showcaseClass"
    :panel-class="panelClass"
    :body-class="bodyClass"
    :body-style="bodyStyle"
    @language-change="reloadSiteConfig"
  >
    <template #top>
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
    </template>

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
              >
                <template v-if="captcha" #captcha>
                  <div class="captcha-row">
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
                </template>
                <template v-if="showForgotPassword" #password-extra>
                  <a class="forgot-link" data-cy="forgot-entry" @click="goForgotPassword">{{ t('login.forgotPassword') }}</a>
                </template>
              </LoginForm>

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
                    :aria-label="oauthLabel(item)"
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

          <p v-if="showRegister && activeTab === 'login'" class="login-note">
            {{ t('login.noAccount') }}
            <button type="button" class="text-link" @click="switchTab('register')">{{ t('login.registerNow') }}</button>
          </p>

          <!-- 配置加载失败提示 -->
          <div v-if="configError" class="config-error">
            {{ configError }}
          </div>

  </component>
</template>

<script setup lang="ts">
import { ref, computed, onMounted } from 'vue';
import type { Component, CSSProperties } from 'vue';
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
import LoginForm from './LoginForm.vue';
import RegisterForm from './RegisterForm.vue';
import AuthShell from './login/AuthShell.vue';
import { fetchLoginBackground, sanitizeLoginBackground } from './login/loginBackground';
import { useSiteStore } from '../stores/site';
import type { LoginConfig, LoginResult, OAuthPendingInfo, OAuthProvider } from '@newlifex/cube';

// ── 路由与配置 ──────────────────────────────────────────────────────
const route = useRoute();
const router = useRouter();
const config = getConfig();
const siteStore = useSiteStore();
const { t, locale } = useI18n();

const props = defineProps<{
  /** 自定义认证壳层组件；登录、注册及提交逻辑仍由本组件统一持有 */
  shellComponent?: Component;
  /** 自定义左侧品牌区 class */
  showcaseClass?: string | string[] | Record<string, boolean>;
  /** 自定义右侧表单面板 class */
  panelClass?: string | string[] | Record<string, boolean>;
  /** 自定义 div.login-body class */
  bodyClass?: string | string[] | Record<string, boolean>;
  /** 自定义 div.login-body 内联样式 */
  bodyStyle?: CSSProperties;
}>();

const shellComponent = computed<Component>(() => props.shellComponent || AuthShell);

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
/** 配置加载错误信息 */
const configError = ref<string>('');
/** 当前 Tab：login / register */
const activeTab = ref<'login' | 'register'>('login');
/** 记录图标加载失败的提供商，回退为仅显示文字。 */
const failedOAuthLogos = ref<string[]>([]);
/** 注册成功待激活信息（开启邮箱/手机验证时） */
const pendingActivation = ref<LoginResult | null>(null);
/** 注册待激活对应的完整联系方式，仅用于重发，页面展示仍使用脱敏 targets */
const pendingActivationAccounts = ref<{ mail?: string; sms?: string }>({});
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
/** MFA 挂起令牌（登录接口返回 code=-7 时进入二步验证） */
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

/** 提供商显示名优先取昵称，为空时回退标识。 */
function oauthLabel(item: OAuthProvider): string {
  return item.nickName?.trim() || item.name;
}

function markOAuthLogoFailed(name: string): void {
  if (!failedOAuthLogos.value.includes(name)) failedOAuthLogos.value.push(name);
}

/**
 * Vue 皮肤登录背景（`GET /api/Cube/Vue/LoginBackground`）
 *
 * 只接受 HTTPS 或站内绝对路径；请求失败、接口未安装或地址非法时为空，
 * 由 AuthShell 回退内置山水渐变。旧站点配置里的 loginBackground 作为兼容兜底，
 * 同样经过安全校验。
 */
const vueSkinBackground = ref('');
const backgroundImage = computed<string>(() => {
  return (
    sanitizeLoginBackground(vueSkinBackground.value) ||
    sanitizeLoginBackground(siteStore.config?.loginBackground)
  );
});

/** 读取 Vue 皮肤登录背景；不阻塞登录表单显示，失败时静默回退内置背景 */
async function loadVueSkinBackground(): Promise<void> {
  vueSkinBackground.value = await fetchLoginBackground({
    baseUrl: String(config.request?.baseUrl || ''),
    locale: locale.value,
  });
}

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
  notActivated.value = false;
}

/** 加载图片验证码（登录/发码前需要时） */
async function loadCaptcha(): Promise<void> {
  try {
    const res = await getCaptcha();
    if (res.code === 0 && res.data) {
      captcha.value = {
        captchaId: res.data.captchaId,
        image: res.data.image || res.data.captchaImage || '',
      };
    }
  } catch {
    // 验证码接口的业务/网络错误由请求层统一提示。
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
 * 覆盖成功、图片验证码（-6）、MFA（-7）与账号禁用（-8）四类返回分支。
 */
async function applyLoginResult(
  res: Awaited<ReturnType<typeof loginByPassword>>,
  account: string,
  remember = false,
): Promise<void> {
  // 图片验证码：后端返回 -6 + captchaId/image，重新提交时携带
  if (res.code === -6) {
    const data = res.data as unknown as {
      captchaId?: string;
      image?: string;
      captchaImage?: string;
      captchaUrl?: string;
    } | null;
    const captchaId = typeof data?.captchaId === 'string' ? data.captchaId.trim() : '';
    const captchaImage = data?.image || data?.captchaImage || data?.captchaUrl || '';
    if (captchaId && captchaImage) {
      // Cube 标准字段为 image，兼容历史 captchaImage；captchaUrl 仅作旧后端兜底地址。
      captcha.value = { captchaId, image: captchaImage };
    } else {
      // 部分旧接口可能只返回 code=-6，没有验证码载荷；补取一次验证码，避免登录页无验证码可输入。
      await loadCaptcha();
    }
    ElMessage.warning(res.message || t('login.captchaRequired'));
    return;
  }

  // 账号待激活：进入公开激活页；仅联系方式登录时透传完整账号，用户名不泄露或预填无效内容
  if (res.code === -9) {
    notActivated.value = true;
    notActivatedAccount.value = account;
    ElMessage.warning(t('login.notActivated'));
    const contact = /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(account) || /^1[3-9]\d{9}$/.test(account);
    await router.push({ path: '/activate', query: contact ? { account } : {} });
    return;
  }

  // 账号已禁用：按业务码走前端词表，不依赖后端 message 或关键词。
  if (res.code === -8) {
    ElMessage.error(t('login.accountDisabled'));
    return;
  }

  // MFA：账密通过但需要二次验证，挂起令牌放 data.mfaToken，兼容旧版 message=mfa_required:xxx
  const mfa = (res.data as unknown as { mfaToken?: string } | null)?.mfaToken
    || res.message?.match(/mfa_required:(\S+)/)?.[1];
  if (res.code === -7 || res.code === 449 || mfa) {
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
}

/**
 * 处理密码登录提交（容器层：仅负责与服务端交互）。
 * 客户端校验已前置到 LoginForm，校验通过才会 emit('submit')。
 */
async function handleLogin(payload: { username: string; password: string; remember?: boolean }): Promise<void> {
  submitting.value = true;
  notActivated.value = false;
  notActivatedAccount.value = payload.username;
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
    const error = err as {
      code?: number;
      data?: unknown;
      message?: string;
      response?: { code?: number; data?: unknown; message?: string };
    } | null;
    const axiosResponse = error?.response;
    const axiosData = axiosResponse?.data;
    const response = axiosResponse?.code !== undefined
      ? axiosResponse
      : axiosData && typeof axiosData === 'object' && 'code' in axiosData
        ? axiosData as { code?: number; data?: unknown; message?: string }
        : error?.code !== undefined
          ? error
          : undefined;
    if (response?.code === -6 || response?.code === 449) {
      await applyLoginResult(
        response as Awaited<ReturnType<typeof loginByPassword>>,
        payload.username,
        payload.remember === true,
      );
    }
    // 业务/网络错误均由请求层统一提示，登录页不重复 toast。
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
  pendingActivationAccounts.value = {};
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
        pendingActivationAccounts.value = {
          mail: payload.email,
          sms: payload.mobile,
        };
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
  const channels = pendingActivation.value?.channels ?? [];
  const channel = channels.find(item => {
    if (item === 'mail') return !!pendingActivationAccounts.value.mail;
    if (item === 'sms') return !!pendingActivationAccounts.value.sms;
    return false;
  });
  if (channel !== 'mail' && channel !== 'sms') return;
  const account = pendingActivationAccounts.value[channel];
  if (account) await doResend(channel, account);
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
    await loadVueSkinBackground();
  } catch {
    // 站点配置是可选增强，失败不阻塞登录页
  }
}

onMounted(async () => {
  // 背景读取不阻塞登录表单；失败或非法时回退内置山水背景
  void loadVueSkinBackground();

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
/* 登录主体内容；页面外壳（品牌山水区、表单卡片、页脚）由 AuthShell 提供。 */

.tenant-context {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-width: 0;
  margin-bottom: 16px;
  padding: 9px 12px;
  border: 1px solid var(--el-color-primary-light-8);
  border-radius: 10px;
  background: var(--el-color-primary-light-9);
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.6;
}

.tenant-context-text {
  overflow-wrap: anywhere;
}

.tenant-context-switch {
  flex-shrink: 0;
  width: 160px;
}

/* 登录 / 注册页签：下划线式，与设计稿一致 */
.login-tabs {
  display: flex;
  align-items: center;
  gap: 24px;
  margin-bottom: 17px;
  border-bottom: 1px solid var(--el-border-color);
}

.login-tab {
  position: relative;
  flex: none;
  padding: 0 0 10px;
  border: 0;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: inherit;
  font-size: 13px;
  font-weight: 500;
  line-height: 1.4;
  cursor: pointer;
  transition: color 0.15s ease;
}

.login-tab:hover:not(.active) {
  color: var(--el-text-color-primary);
}

.login-tab.active {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.login-tab.active::after {
  content: '';
  position: absolute;
  right: 0;
  bottom: -1px;
  left: 0;
  height: 2px;
  border-radius: 2px 2px 0 0;
  background: var(--el-color-primary);
}

.login-tab:focus-visible,
.login-mode-btn:focus-visible,
.login-btn:focus-visible,
.link-btn:focus-visible,
.forgot-link:focus-visible,
.resend-link:focus-visible,
.oauth-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 3px;
}

/* 登录方式切换：密码 / 短信 / 邮箱 */
.login-modes {
  display: flex;
  gap: 4px;
  margin-bottom: 14px;
  padding: 4px;
  border-radius: 10px;
  background: var(--el-fill-color-light);
}

.login-mode-btn {
  flex: 1;
  height: 32px;
  padding-inline: 8px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: inherit;
  font-size: 12.5px;
  line-height: 1.4;
  cursor: pointer;
  transition: color 0.15s ease, background-color 0.15s ease, box-shadow 0.15s ease;
}

.login-mode-btn:hover:not(.active) {
  color: var(--el-text-color-primary);
}

.login-mode-btn.active {
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-primary);
  font-weight: 600;
  box-shadow: var(--el-box-shadow-lighter);
}

.login-form {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.input-group {
  display: flex;
  flex-direction: column;
  gap: 7px;
}

.input-label {
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 500;
  line-height: 1.5;
}

/* 表单输入：43px 高度、10px 圆角，与设计稿比例一致（LoginForm 内同样适用）。 */
.login-form :deep(.el-input__wrapper),
.captcha-row :deep(.el-input__wrapper) {
  height: 43px;
  min-height: 43px;
  padding-inline: 12px;
  border: 1px solid var(--el-border-color-dark);
  border-radius: 10px;
  background-color: var(--el-fill-color-blank);
  box-shadow: none;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.login-form :deep(.el-input__wrapper:hover),
.captcha-row :deep(.el-input__wrapper:hover) {
  border-color: var(--el-border-color-darker);
}

.login-form :deep(.el-input__wrapper.is-focus),
.captcha-row :deep(.el-input__wrapper.is-focus) {
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 3px var(--wb-focus-ring, var(--el-color-primary-light-8));
}

.login-form :deep(.el-input__prefix-inner) {
  color: var(--el-text-color-placeholder);
  transition: color 0.15s ease;
}

.login-form :deep(.el-input__wrapper.is-focus .el-input__prefix-inner) {
  color: var(--el-color-primary);
}

.login-form :deep(.el-input__inner) {
  font-size: 13.5px;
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

/* 主按钮：43px 高度；深色主题主色为浅色，前景改用深墨色保证对比度。 */
.login-btn {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  width: 100%;
  min-height: 43px;
  padding: 0 18px;
  border: 0;
  border-radius: 10px;
  background: var(--el-color-primary);
  color: var(--el-color-white);
  font-family: inherit;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.4;
  letter-spacing: 0.06em;
  cursor: pointer;
  transition: background-color 0.15s ease, box-shadow 0.15s ease;
}

html.dark .login-btn {
  color: var(--el-color-black);
}

.login-btn:hover:not(:disabled) {
  background: var(--el-color-primary-light-3);
  box-shadow: var(--wb-shadow-btn, var(--el-box-shadow-lighter));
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
  width: 18px;
  height: 18px;
  border: 2px solid currentColor;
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
  border-radius: 14px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 24px;
}

.pending-title {
  color: var(--el-text-color-primary);
  font-size: 17px;
  font-weight: 600;
}

.pending-desc {
  color: var(--el-text-color-regular);
  font-size: 13px;
  line-height: 1.8;
  overflow-wrap: anywhere;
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
  font-size: 12.5px;
  cursor: pointer;
}

.link-btn:hover {
  text-decoration: underline;
}

.login-note {
  margin: 16px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  text-align: center;
}

.login-note .text-link {
  margin-left: 4px;
  padding: 0;
  border: 0;
  background: transparent;
  color: var(--el-color-primary);
  font: inherit;
  cursor: pointer;
}

.forgot-link,
.resend-link {
  border-radius: 4px;
  color: var(--el-color-primary);
  font-size: 12px;
  line-height: 1.5;
  text-decoration: none;
  cursor: pointer;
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
  margin-top: 2px;
  font-size: 12.5px;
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
  height: 43px;
  border: 1px solid var(--el-border-color);
  border-radius: 10px;
  object-fit: contain;
  cursor: pointer;
}

.mfa-hint {
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.7;
}

/* 第三方登录：紧凑图标按钮，名称通过 title / aria-label 与视觉隐藏文本保留。 */
.oauth-section {
  margin-top: 4px;
}

.oauth-divider {
  display: flex;
  align-items: center;
  gap: 12px;
  margin: 17px 0 12px;
}

.divider-line {
  flex: 1;
  height: 1px;
  background: var(--el-border-color);
}

.divider-text {
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.5;
  white-space: nowrap;
}

.oauth-buttons {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}

.oauth-btn {
  display: grid;
  place-items: center;
  width: 44px;
  height: 40px;
  padding: 0;
  border: 1px solid var(--el-border-color);
  border-radius: 10px;
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-secondary);
  font-family: inherit;
  cursor: pointer;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}

.oauth-btn:hover {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.oauth-icon {
  display: grid;
  place-items: center;
  width: 24px;
  height: 24px;
}

.oauth-logo {
  width: 22px;
  height: 22px;
  object-fit: contain;
}

.oauth-fallback {
  color: var(--el-color-primary);
  font-size: 14px;
  font-weight: 600;
  line-height: 1;
}

.oauth-name {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip: rect(0 0 0 0);
  white-space: nowrap;
  border: 0;
}

.config-error {
  margin-top: 14px;
  padding: 10px 14px;
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 10px;
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
  font-size: 12.5px;
  line-height: 1.6;
  text-align: center;
}

@keyframes login-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 520px) {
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
  .login-tab,
  .login-mode-btn,
  .login-btn,
  .oauth-btn,
  .link-btn {
    transition: none;
  }

  .login-btn-spinner {
    animation: none;
  }
}
</style>

\n