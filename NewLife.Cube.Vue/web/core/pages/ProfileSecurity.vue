<!--
  安全中心 — 账号保护状态、密码、两步验证与账号绑定

  展示当前用户邮箱/手机验证状态（/Auth/Info 的 mailVerified/mobileVerified），
  支持已验证用户验证/更换联系方式（发码走 /Auth/SendCode action=bind，提交走 /Auth/VerifyContact）。
  安全评分与密码强度只由现有状态与输入派生；设计稿的「登录设备」没有对应接口，
  这里用登录信息卡片展示 /Auth/Info 已有的登录/注册事实，不提供伪造的下线能力。
-->
<template>
  <div class="account-page security-page">
    <header class="page-heading">
      <div class="page-heading-copy">
        <div class="page-kicker">{{ t('notify.categorySecurity') }}</div>
        <h1 class="page-title">{{ t('security.title') }}</h1>
      </div>
    </header>

    <!-- 保护状态 banner + 真实状态评分 -->
    <section class="security-banner">
      <span class="security-emblem">
        <el-icon><Lock /></el-icon>
      </span>
      <div class="security-banner-copy">
        <span class="security-kicker">{{ t('notify.categorySecurity') }}</span>
        <h2 v-if="postureTitle">{{ postureTitle }}</h2>
        <p v-if="postureSummary">{{ postureSummary }}</p>
      </div>
      <div
        class="security-score"
        role="img"
        :aria-label="scoreLabel"
        :style="scoreRingStyle"
      >
        <strong>{{ securityScore }}</strong>
        <span>{{ t('notify.categorySecurity') }}</span>
      </div>
    </section>

    <div class="security-grid">
      <!-- 登录密码 -->
      <section class="account-card security-card password-card">
        <header class="security-card-head">
          <div class="security-card-title">
            <span class="security-card-icon tone-blue">
              <el-icon><Lock /></el-icon>
            </span>
            <div>
              <h2>{{ t('user.changePassword') }}</h2>
              <p>{{ t('security.changePasswordHint') }}</p>
            </div>
          </div>
          <el-button
            class="card-toggle"
            :type="passwordOpen ? 'default' : 'primary'"
            plain
            data-cy="password-toggle"
            @click="togglePasswordPanel"
          >
            {{ passwordOpen ? t('security.collapse') : t('security.change') }}
          </el-button>
        </header>

        <template v-if="passwordOpen">
          <el-form class="password-form-grid" label-position="top" @submit.prevent>
            <el-form-item v-if="requireOldPass" :label="t('user.oldPassword')" required>
              <el-input
                v-model="passwordForm.OldPassword"
                type="password"
                show-password
                autocomplete="current-password"
                :placeholder="t('security.enterOldPassword')"
                data-cy="password-old"
              />
            </el-form-item>
            <el-form-item v-else :label="t('user.oldPassword')">
              <span class="form-note">{{ t('security.oldPasswordNotNeeded') }}</span>
            </el-form-item>
            <el-form-item :label="t('user.newPassword')" required>
              <el-input
                v-model="passwordForm.NewPassword"
                type="password"
                show-password
                autocomplete="new-password"
                :placeholder="t('security.enterPassword')"
                data-cy="password-new"
              />
            </el-form-item>
            <el-form-item :label="t('user.confirmPassword')" required>
              <el-input
                v-model="passwordForm.NewPassword2"
                type="password"
                show-password
                autocomplete="new-password"
                :placeholder="t('register.confirmPasswordPlaceholder')"
                data-cy="password-confirm"
              />
            </el-form-item>
            <div
              class="password-strength"
              role="meter"
              :aria-label="t('user.newPassword')"
              :aria-valuemin="0"
              :aria-valuemax="PASSWORD_STRENGTH_MAX"
              :aria-valuenow="passwordStrength"
            >
              <span class="strength-bars" aria-hidden="true">
                <i
                  v-for="bar in PASSWORD_STRENGTH_MAX"
                  :key="bar"
                  :class="{ on: bar <= passwordStrength }"
                ></i>
              </span>
              <strong>{{ passwordStrength }} / {{ PASSWORD_STRENGTH_MAX }}</strong>
            </div>
          </el-form>
          <div class="security-card-foot end">
            <el-button
              type="primary"
              :loading="passwordSubmitting"
              data-cy="password-submit"
              @click="handleChangePassword"
            >
              {{ t('user.changePassword') }}
            </el-button>
          </div>
        </template>
      </section>

      <!-- 二次验证（MFA） -->
      <section v-if="mfa.available" class="account-card security-card mfa-card" data-cy="mfa-card">
        <header class="security-card-head">
          <div class="security-card-title">
            <span class="security-card-icon tone-jade">
              <el-icon><Key /></el-icon>
            </span>
            <div>
              <h2>{{ t('security.mfaTitle') }}</h2>
              <p>{{ mfa.enabled ? t('security.mfaEnabledHint') : t('security.mfaDisabledHint') }}</p>
            </div>
          </div>
          <span class="account-pill" :class="mfa.enabled ? 'success' : 'pending'">
            <i></i>{{ mfa.enabled ? t('security.mfaEnabled') : t('security.mfaDisabled') }}
          </span>
        </header>

        <div class="mfa-methods">
          <span class="is-selected">
            <el-icon><Key /></el-icon>
            {{ t('security.mfaCodePlaceholder') }}
          </span>
        </div>

        <div v-if="mfaSetupData" class="mfa-setup">
          <p class="mfa-tip">{{ t('security.mfaScanHint') }}</p>
          <div class="mfa-secret">
            <span class="mfa-secret-label">{{ t('security.mfaSecret') }}</span>
            <code>{{ mfaSetupData.secret }}</code>
          </div>
          <div class="mfa-uri">{{ mfaSetupData.qrCodeUri }}</div>
          <el-input
            v-model="mfaSetupCode"
            data-cy="mfa-setup-code"
            :placeholder="t('security.mfaCodePlaceholder')"
            maxlength="6"
            class="mfa-code-input"
          />
          <div class="mfa-actions">
            <el-button @click="cancelMfaSetup">{{ t('button.cancel') }}</el-button>
            <el-button type="primary" :loading="mfaBusy" @click="confirmMfaSetup">
              {{ t('security.mfaActivate') }}
            </el-button>
          </div>
        </div>

        <div v-if="backupCodes.length > 0" class="mfa-backup" data-cy="mfa-backup-codes">
          <p class="mfa-tip">{{ t('security.mfaBackupHint') }}</p>
          <div class="mfa-backup-codes">
            <code v-for="code in backupCodes" :key="code" class="backup-code">{{ code }}</code>
          </div>
        </div>

        <div class="security-card-foot end">
          <el-button
            v-if="mfa.enabled"
            type="danger"
            plain
            :loading="mfaBusy"
            @click="handleMfaDisable"
          >
            {{ t('security.mfaDisable') }}
          </el-button>
          <el-button
            v-else
            type="primary"
            plain
            :loading="mfaBusy"
            data-cy="mfa-setup"
            @click="startMfaSetup"
          >
            {{ t('security.mfaSetup') }}
          </el-button>
        </div>
      </section>

      <!-- 登录信息：现有接口没有设备/会话列表，只展示真实登录与注册事实 -->
      <section class="account-card security-card login-info-card">
        <header class="security-card-head">
          <div class="security-card-title">
            <span class="security-card-icon tone-indigo">
              <el-icon><Monitor /></el-icon>
            </span>
            <div>
              <h2>{{ t('profile.loginInfo') }}</h2>
              <p>{{ t('profile.logins') }}: {{ info?.logins ?? '-' }}</p>
            </div>
          </div>
          <span class="account-pill" :class="info?.online ? 'success' : 'muted'">
            <i></i>{{ info?.online ? t('profile.online') : t('profile.offline') }}
          </span>
        </header>

        <dl class="login-facts">
          <div>
            <dt>{{ t('profile.lastLogin') }}</dt>
            <dd>{{ dateText(info?.lastLogin) }}</dd>
          </div>
          <div>
            <dt>{{ t('profile.lastLoginIP') }}</dt>
            <dd>{{ info?.lastLoginIP || '-' }}</dd>
          </div>
          <div>
            <dt>{{ t('profile.registerTime') }}</dt>
            <dd>{{ dateText(info?.registerTime) }}</dd>
          </div>
          <div>
            <dt>{{ t('profile.registerIP') }}</dt>
            <dd>{{ info?.registerIP || '-' }}</dd>
          </div>
        </dl>
      </section>

      <!-- 账号绑定：手机 / 邮箱 / 第三方 SSO -->
      <section class="account-card security-card bindings-card" data-cy="oauth-binds">
        <header class="security-card-head">
          <div class="security-card-title">
            <span class="security-card-icon tone-teal">
              <el-icon><Key /></el-icon>
            </span>
            <div>
              <h2>{{ t('profile.contact') }}</h2>
            </div>
          </div>
          <span class="account-pill" :class="boundStats.bound > 0 ? 'success' : 'muted'">
            <i></i>{{ boundStats.bound }} / {{ boundStats.total }} {{ t('security.bound') }}
          </span>
        </header>

        <div class="binding-list">
          <!-- 手机号 -->
          <div class="binding-row" data-cy="bind-mobile">
            <span class="binding-icon tone-blue">
              <el-icon><Iphone /></el-icon>
            </span>
            <div class="binding-info">
              <strong>{{ t('security.mobile') }}</strong>
              <span>{{ info?.mobile || t('security.unbound') }}</span>
            </div>
            <span v-if="info?.mobile" class="account-pill" :class="info.mobileVerified ? 'success' : 'pending'">
              <i></i>{{ info.mobileVerified ? t('security.verified') : t('security.unverified') }}
            </span>
            <span v-else class="account-pill muted"><i></i>{{ t('security.unbound') }}</span>
            <el-button v-if="info?.mobile" link type="primary" @click="openPanel('sms')">
              {{ info.mobileVerified ? t('security.change') : t('security.verify') }}
            </el-button>
          </div>

          <!-- 邮箱 -->
          <div class="binding-row" data-cy="bind-mail">
            <span class="binding-icon tone-teal">
              <el-icon><Message /></el-icon>
            </span>
            <div class="binding-info">
              <strong>{{ t('security.mail') }}</strong>
              <span>{{ info?.mail || t('security.unbound') }}</span>
            </div>
            <span v-if="info?.mail" class="account-pill" :class="info.mailVerified ? 'success' : 'pending'">
              <i></i>{{ info.mailVerified ? t('security.verified') : t('security.unverified') }}
            </span>
            <span v-else class="account-pill muted"><i></i>{{ t('security.unbound') }}</span>
            <el-button v-if="info?.mail" link type="primary" @click="openPanel('mail')">
              {{ info.mailVerified ? t('security.change') : t('security.verify') }}
            </el-button>
          </div>

          <div class="binding-subhead">
            <h3>{{ t('security.oauthBinds') }}</h3>
            <p>{{ t('security.oauthBindsHint') }}</p>
          </div>

          <!-- 第三方账号 -->
          <div
            v-for="item in bindItems"
            :key="item.name"
            class="binding-row"
            :data-cy="`bind-${item.name}`"
          >
            <span class="binding-icon tone-indigo">
              <img v-if="item.logo" :src="item.logo" class="bind-logo" :alt="item.nickName || item.name" />
              <el-icon v-else><Connection /></el-icon>
            </span>
            <div class="binding-info">
              <strong>{{ item.nickName || item.name }}</strong>
              <span>{{ item.bound ? item.account || t('security.bound') : t('security.unbound') }}</span>
            </div>
            <span class="account-pill" :class="item.bound ? 'success' : 'muted'">
              <i></i>{{ item.bound ? t('security.bound') : t('security.unbound') }}
            </span>
            <el-button
              v-if="item.bound"
              link
              type="danger"
              :loading="unbinding === item.name"
              @click="handleUnbind(item.name)"
            >
              {{ t('apiHome.api.unbind.name') }}
            </el-button>
            <el-button v-else link type="primary" @click="handleBind(item.name)">
              {{ t('apiHome.api.bind.name') }}
            </el-button>
          </div>

          <div v-if="bindItems.length === 0" class="empty-hint">{{ t('security.oauthEmpty') }}</div>
        </div>

        <!-- 验证/更换联系方式面板 -->
        <div v-if="panel" class="verify-panel" data-cy="verify-panel">
          <div class="verify-head">
            <h3>{{ panel === 'mail' ? t('security.verifyMailPanel') : t('security.verifyMobilePanel') }}</h3>
            <el-button link type="primary" @click="panel = null">{{ t('security.collapse') }}</el-button>
          </div>
          <el-form class="verify-form" label-position="top" @submit.prevent>
            <el-form-item :label="t('security.newAccount')" required>
              <el-input
                v-model="verifyForm.account"
                :placeholder="panel === 'mail' ? t('security.accountPlaceholderMail') : t('security.accountPlaceholderMobile')"
                data-cy="verify-account"
              />
            </el-form-item>
            <el-form-item :label="t('security.code')" required>
              <div class="code-row">
                <el-input
                  v-model="verifyForm.code"
                  :placeholder="t('security.codePlaceholder')"
                  maxlength="6"
                  data-cy="verify-code"
                  @keyup.enter="handleVerify"
                />
                <el-button :disabled="sending" @click="handleSendVerifyCode">
                  {{ sending ? t('security.sending') : t('security.sendCode') }}
                </el-button>
              </div>
            </el-form-item>
            <el-form-item class="verify-submit-row">
              <el-button type="primary" :loading="submitting" @click="handleVerify" data-cy="verify-submit">
                {{ t('security.submit') }}
              </el-button>
            </el-form-item>
          </el-form>
        </div>
      </section>
    </div>

    <!-- 注销账号：保留原有危险能力 -->
    <section class="account-card danger-card">
      <div class="danger-row">
        <div class="security-card-title">
          <span class="security-card-icon tone-danger">
            <el-icon><WarningFilled /></el-icon>
          </span>
          <div>
            <h2>{{ t('security.closeAccount') }}</h2>
            <p>{{ t('security.closeAccountHint') }}</p>
          </div>
        </div>
        <el-button type="danger" plain :loading="closeBusy" @click="handleCloseAccount">
          {{ t('security.closeAccount') }}
        </el-button>
      </div>
    </section>

    <p class="security-foot-note">
      <el-icon><InfoFilled /></el-icon>
      <span>{{ t('security.tip') }}</span>
    </p>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  Connection,
  InfoFilled,
  Iphone,
  Key,
  Lock,
  Message,
  Monitor,
  WarningFilled,
} from '@element-plus/icons-vue';
import request from '../utils/request';
import {
  changePassword,
  changePasswordPolicy,
  closeAccount,
  getBinds,
  mfaActivate,
  mfaDisable,
  mfaSetup,
  mfaStatus,
  sendCode,
  unbind as unbindApi,
  verifyContact,
} from '../utils/loginApi';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import { useRouter } from 'vue-router';
import {
  PASSWORD_STRENGTH_MAX,
  buildBindingItems,
  computeSecurityScore,
  countBoundAccounts,
  scorePasswordStrength,
  type BindingViewItem,
  type OAuthConnectInfo,
  type OAuthProviderInfo,
} from './security.logic';
import { formatProfileDate } from './profileView.logic';

defineOptions({ name: 'ProfileSecurity' });

const { t } = useI18n();
const userStore = useUserStore();
const router = useRouter();

/** 第三方绑定数据（oAuthItems + connects） */
const oauthProviders = ref<OAuthProviderInfo[]>([]);
const oauthConnects = ref<OAuthConnectInfo[]>([]);
const bindItems = computed<BindingViewItem[]>(() =>
  buildBindingItems(oauthProviders.value, oauthConnects.value),
);
const unbinding = ref('');

/** MFA 状态与操作 */
const mfa = reactive({ available: false, enabled: false });
const mfaBusy = ref(false);
const mfaSetupData = ref<{ qrCodeUri: string; secret: string } | null>(null);
const mfaSetupCode = ref('');
const backupCodes = ref<string[]>([]);

const closeBusy = ref(false);

interface SecurityInfo {
  enable?: boolean;
  online?: boolean;
  mail?: string;
  mobile?: string;
  mailVerified?: boolean;
  mobileVerified?: boolean;
  logins?: number;
  lastLogin?: string;
  lastLoginIP?: string;
  registerTime?: string;
  registerIP?: string;
}

/** 当前用户信息 */
const info = ref<SecurityInfo | null>(null);
/** 展开的验证面板：mail / sms / null */
const panel = ref<'mail' | 'sms' | null>(null);
/** 提交中 */
const submitting = ref(false);
/** 发码中 */
const sending = ref(false);

const verifyForm = reactive<{ account: string; code: string }>({ account: '', code: '' });

/** 修改密码面板与表单 */
const passwordOpen = ref(true);
const passwordSubmitting = ref(false);
/** 是否需要校验旧密码。SSO 登录可免，普通登录必须；后端未响应该接口时按需要校验处理（保守） */
const requireOldPass = ref(true);
const passwordForm = reactive<{ OldPassword: string; NewPassword: string; NewPassword2: string }>({
  OldPassword: '',
  NewPassword: '',
  NewPassword2: '',
});

/** 密码强度条只做展示，不改变原有提交校验 */
const passwordStrength = computed(() => scorePasswordStrength(passwordForm.NewPassword));

/** 根据真实保护状态计算安全评分 */
const securityScore = computed(() =>
  computeSecurityScore({
    enable: info.value?.enable === true,
    mailVerified: info.value?.mailVerified === true,
    mobileVerified: info.value?.mobileVerified === true,
    mfaEnabled: mfa.enabled,
    mfaAvailable: mfa.available,
  }),
);
const scoreLabel = computed(() => `${t('security.title')} ${securityScore.value}`);
const scoreRingStyle = computed(() => ({
  background: `conic-gradient(var(--el-color-primary) ${securityScore.value}%, var(--el-fill-color-light) 0)`,
}));

/** banner 标题与真实状态摘要（不使用缺失 i18n key 的设计文案） */
const postureTitle = computed(() => {
  // 后端未提供 MFA 能力时没有可执行的升级建议，banner 只保留真实状态摘要与评分
  if (!mfa.available) return '';
  return mfa.enabled ? t('security.mfaEnabledHint') : t('security.mfaDisabledHint');
});
const postureSummary = computed(() => {
  const current = info.value;
  if (!current) return '';
  const items = [
    `${t('security.mail')}: ${current.mailVerified ? t('security.verified') : t('security.unverified')}`,
    `${t('security.mobile')}: ${current.mobileVerified ? t('security.verified') : t('security.unverified')}`,
  ];
  if (mfa.available) {
    items.push(
      `${t('security.mfaTitle')}: ${mfa.enabled ? t('security.mfaEnabled') : t('security.mfaDisabled')}`,
    );
  }
  return items.join(' · ');
});

const boundStats = computed(() =>
  countBoundAccounts({
    mailVerified: info.value?.mailVerified,
    mobileVerified: info.value?.mobileVerified,
    bindItems: bindItems.value,
  }),
);

/** 后端未填写的日期返回 0001-01-01，统一显示为占位符 */
const dateText = (value?: string) => formatProfileDate(value);

/** 查询改密前置条件，决定旧密码框是否显示 */
async function loadPasswordPolicy(): Promise<void> {
  try {
    const res = await changePasswordPolicy();
    if (res?.code === 0 && typeof res.data?.requireOldPass === 'boolean') requireOldPass.value = res.data.requireOldPass;
  } catch {
    // 接口不可用时保持保守默认：仍要求旧密码，避免 SSO 判断缺失导致安全降级
  }
}

function togglePasswordPanel(): void {
  passwordOpen.value = !passwordOpen.value;
  passwordForm.OldPassword = '';
  passwordForm.NewPassword = '';
  passwordForm.NewPassword2 = '';
}

/** 提交修改密码（旧密码由后端按登录方式决定是否必填，SSO 登录可留空） */
async function handleChangePassword(): Promise<void> {
  const { OldPassword, NewPassword, NewPassword2 } = passwordForm;
  if (requireOldPass.value && !OldPassword) {
    ElMessage.warning(t('security.enterOldPassword'));
    return;
  }
  if (!NewPassword || !NewPassword2) {
    ElMessage.warning(t('security.enterPassword'));
    return;
  }
  if (NewPassword !== NewPassword2) {
    ElMessage.warning(t('form.passwordMismatch'));
    return;
  }

  passwordSubmitting.value = true;
  try {
    // 与登录、重置密码同一套 RSA 挑战，服务端禁止明文时必需；挑战不可达时共享层自动降级
    const res = await changePassword({
      oldPassword: OldPassword || undefined,
      newPassword: NewPassword,
      newPassword2: NewPassword2,
    });
    if (res?.code === 0) {
      ElMessage.success(t('user.changePasswordSuccess'));
      passwordOpen.value = false;
      passwordForm.OldPassword = '';
      passwordForm.NewPassword = '';
      passwordForm.NewPassword2 = '';
    } else {
      ElMessage.error(res?.message || t('user.changePasswordFailed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('user.changePasswordFailed'));
  } finally {
    passwordSubmitting.value = false;
  }
}

function isMobile(v: string): boolean {
  return /^1[3-9]\d{9}$/.test(v);
}

function isMail(v: string): boolean {
  return /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(v);
}

/** 拉取当前用户信息（含验证状态） */
async function fetchInfo(): Promise<void> {
  try {
    const res = (await request.get('/Auth/Info')) as unknown as {
      code?: number;
      data?: SecurityInfo;
    };
    if (res?.code === 0 && res.data) {
      info.value = res.data;
    }
  } catch (err: unknown) {
    console.error('Failed to load user info:', err);
  }
}

/** 展开验证面板 */
function openPanel(channel: 'mail' | 'sms'): void {
  panel.value = channel;
  verifyForm.account = '';
  verifyForm.code = '';
}

/** 发送验证码（action=bind） */
async function handleSendVerifyCode(): Promise<void> {
  const account = verifyForm.account.trim();
  if (!account) {
    ElMessage.warning(panel.value === 'mail' ? t('security.enterMail') : t('security.enterMobile'));
    return;
  }
  if (panel.value === 'mail' && !isMail(account)) {
    ElMessage.warning(t('security.invalidMail'));
    return;
  }
  if (panel.value === 'sms' && !isMobile(account)) {
    ElMessage.warning(t('security.invalidMobile'));
    return;
  }

  sending.value = true;
  try {
    const res = await sendCode(panel.value === 'mail' ? 'Mail' : 'Sms', account, 'bind');
    if (res.code === 0) {
      ElMessage.success(t('security.codeSent'));
    } else {
      ElMessage.error(res.message || t('security.codeSendFailed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('security.codeSendFailed'));
  } finally {
    sending.value = false;
  }
}

/** 提交验证/更换 */
async function handleVerify(): Promise<void> {
  if (!panel.value) return;
  const account = verifyForm.account.trim();
  if (!account) {
    ElMessage.warning(panel.value === 'mail' ? t('security.enterMail') : t('security.enterMobile'));
    return;
  }
  if (!verifyForm.code.trim()) {
    ElMessage.warning(t('security.enterCode'));
    return;
  }

  submitting.value = true;
  try {
    const res = await verifyContact(panel.value, account, verifyForm.code.trim());
    if (res.code === 0 && res.data) {
      ElMessage.success(t('security.verifySuccess'));
      panel.value = null;
      // 刷新验证状态
      await fetchInfo();
    } else {
      ElMessage.error(res.message || t('security.verifyFailed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('security.verifyFailedRetry'));
  } finally {
    submitting.value = false;
  }
}

/** 加载第三方绑定列表 */
async function loadBinds(): Promise<void> {
  try {
    const res = await getBinds();
    if (res.code === 0 && res.data) {
      const data = res.data as unknown as {
        connects?: OAuthConnectInfo[];
        oAuthItems?: OAuthProviderInfo[];
      };
      oauthProviders.value = data.oAuthItems || [];
      oauthConnects.value = data.connects || [];
    }
  } catch {
    // 未启用 SSO 时接口可能不可用，保持空列表
  }
}

/** 发起第三方绑定：打开 SSO 授权页，完成后回到本页手动刷新 */
function handleBind(name: string): void {
  window.open(`/Sso/Bind/${encodeURIComponent(name)}`, '_blank', 'noopener');
}

/** 解绑第三方账号 */
async function handleUnbind(name: string): Promise<void> {
  try {
    await ElMessageBox.confirm(t('security.unbindConfirm'), t('apiHome.api.unbind.name'), {
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
      type: 'warning',
    });
    unbinding.value = name;
    const res = await unbindApi(name);
    if (res.code === 0) {
      ElMessage.success(t('security.unbindSuccess'));
      await loadBinds();
    } else {
      ElMessage.error(res.message || t('security.unbindFailed'));
    }
  } catch (err) {
    if (err !== 'cancel') ElMessage.error(err instanceof Error ? err.message : t('security.unbindFailed'));
  } finally {
    unbinding.value = '';
  }
}

/** 查询 MFA 状态 */
async function loadMfa(): Promise<void> {
  try {
    const res = await mfaStatus();
    if (res.code === 0 && res.data) {
      mfa.available = res.data.available === true;
      mfa.enabled = res.data.enabled === true;
    }
  } catch {
    // 后端未开启 MFA 时不展示该卡片
  }
}

/** 开始 MFA 初始化，展示密钥与 otpauth URI */
async function startMfaSetup(): Promise<void> {
  mfaBusy.value = true;
  try {
    const res = await mfaSetup();
    if (res.code === 0 && res.data) {
      mfaSetupData.value = res.data;
      mfaSetupCode.value = '';
      backupCodes.value = [];
    } else {
      ElMessage.error(res.message || t('security.mfaSetupFailed'));
    }
  } catch (err) {
    ElMessage.error(err instanceof Error ? err.message : t('security.mfaSetupFailed'));
  } finally {
    mfaBusy.value = false;
  }
}

/** 取消 MFA 初始化 */
function cancelMfaSetup(): void {
  mfaSetupData.value = null;
  mfaSetupCode.value = '';
}

/** 输入首个动态码完成 MFA 激活，展示备用码 */
async function confirmMfaSetup(): Promise<void> {
  if (!mfaSetupCode.value.trim()) {
    ElMessage.warning(t('security.enterCode'));
    return;
  }
  mfaBusy.value = true;
  try {
    const res = await mfaActivate(mfaSetupCode.value.trim());
    if (res.code === 0) {
      backupCodes.value = res.data?.backupCodes || [];
      mfaSetupData.value = null;
      mfa.enabled = true;
      ElMessage.success(t('security.mfaActivated'));
    } else {
      ElMessage.error(res.message || t('security.mfaActivateFailed'));
    }
  } catch (err) {
    ElMessage.error(err instanceof Error ? err.message : t('security.mfaActivateFailed'));
  } finally {
    mfaBusy.value = false;
  }
}

/** 关闭 MFA */
async function handleMfaDisable(): Promise<void> {
  try {
    const { value } = await ElMessageBox.prompt(t('security.mfaDisablePrompt'), t('security.mfaDisable'), {
      inputPattern: /^\d{6}$/,
      inputErrorMessage: t('security.mfaCodeInvalid'),
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
    });
    mfaBusy.value = true;
    const res = await mfaDisable(String(value || '').trim());
    if (res.code === 0) {
      mfa.enabled = false;
      backupCodes.value = [];
      ElMessage.success(t('security.mfaDisabled'));
    } else {
      ElMessage.error(res.message || t('security.mfaDisableFailed'));
    }
  } catch (err) {
    if (err !== 'cancel') ElMessage.error(err instanceof Error ? err.message : t('security.mfaDisableFailed'));
  } finally {
    mfaBusy.value = false;
  }
}

/** 注销账号（不可恢复，二次确认后清理本地登录态） */
async function handleCloseAccount(): Promise<void> {
  try {
    await ElMessageBox.confirm(t('security.closeAccountConfirm'), t('security.closeAccount'), {
      confirmButtonText: t('button.confirm'),
      cancelButtonText: t('button.cancel'),
      type: 'error',
    });
    closeBusy.value = true;
    const res = await closeAccount();
    if (res.code === 0) {
      ElMessage.success(t('security.closeAccountDone'));
      await userStore.logout();
      router.push('/login');
    } else {
      ElMessage.error(res.message || t('security.closeAccountFailed'));
    }
  } catch (err) {
    if (err !== 'cancel') ElMessage.error(err instanceof Error ? err.message : t('security.closeAccountFailed'));
  } finally {
    closeBusy.value = false;
  }
}

onMounted(() => {
  fetchInfo();
  loadBinds();
  loadMfa();
  loadPasswordPolicy();
});
</script>

<style lang="scss" scoped>
.account-page {
  width: 100%;
  max-width: var(--cube-layout-content-max-width, 1530px);
  min-width: 0;
  margin: 0 auto;
  box-sizing: border-box;
  color: var(--el-text-color-primary);
}

.security-page {
  display: flex;
  flex-direction: column;
  gap: 13px;
}

.page-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 18px;
  flex-wrap: wrap;
}

.page-heading-copy {
  min-width: 0;
}

.page-kicker {
  margin-bottom: 2px;
  color: var(--cube-layout-menu-item-active-color);
  font-size: 10.5px;
  font-weight: 600;
  letter-spacing: 0.12em;
}

.page-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.28;
  letter-spacing: -0.01em;
}

.account-card {
  min-width: 0;
  padding: 18px 20px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;
}

.account-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 24px;
  flex: none;
  padding: 0 9px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-weight: 500;
  line-height: 1;
  white-space: nowrap;

  > i {
    width: 5px;
    height: 5px;
    flex: none;
    border-radius: 50%;
    background: currentColor;
  }

  &.success {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }

  &.pending {
    background: var(--el-color-warning-light-9);
    color: var(--el-color-warning);
  }

  &.muted {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-secondary);
  }
}

/* ───────── 保护状态 banner ───────── */
.security-banner {
  position: relative;
  display: flex;
  align-items: center;
  gap: 14px;
  overflow: hidden;
  padding: 14px 20px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;

  &::after {
    content: '';
    position: absolute;
    top: -80px;
    right: 120px;
    width: 260px;
    height: 260px;
    border-radius: 50%;
    background: radial-gradient(circle, var(--el-color-primary-light-9) 0%, transparent 70%);
    pointer-events: none;
  }
}

.security-emblem {
  position: relative;
  z-index: 1;
  display: grid;
  place-items: center;
  width: 48px;
  height: 48px;
  flex: none;
  border-radius: 14px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 24px;
}

.security-banner-copy {
  position: relative;
  z-index: 1;
  flex: 1;
  min-width: 0;

  h2 {
    margin: 0 0 4px;
    color: var(--el-text-color-primary);
    font-size: 17px;
    font-weight: 600;
    line-height: 1.4;
  }

  p {
    margin: 0;
    color: var(--el-text-color-secondary);
    font-size: 12.5px;
    line-height: 1.6;
    overflow-wrap: anywhere;
  }
}

.security-kicker {
  display: block;
  margin-bottom: 2px;
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 600;
  letter-spacing: 0.12em;
}

.security-score {
  position: relative;
  z-index: 1;
  display: grid;
  place-items: center;
  width: 78px;
  height: 78px;
  flex: none;
  margin-left: 8px;
  border-radius: 50%;

  &::before {
    content: '';
    position: absolute;
    inset: 5px;
    border-radius: 50%;
    background: var(--el-bg-color);
  }

  strong,
  span {
    position: relative;
    z-index: 1;
    display: block;
    text-align: center;
  }

  strong {
    color: var(--el-text-color-primary);
    font-size: 21px;
    font-weight: 650;
    line-height: 1.1;
    font-variant-numeric: tabular-nums;
  }

  span {
    margin-top: 2px;
    color: var(--el-text-color-secondary);
    font-size: 10px;
    line-height: 1.2;
  }
}

/* ───────── 卡片网格 ───────── */
.security-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.07fr) minmax(0, 0.93fr);
  gap: 14px;
  align-items: start;
}

.security-card {
  display: flex;
  flex-direction: column;
}

.security-card-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 14px;
}

.security-card-title {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;

  h2 {
    margin: 0 0 3px;
    color: var(--el-text-color-primary);
    font-size: 15px;
    font-weight: 600;
    line-height: 1.4;
  }

  p {
    margin: 0;
    color: var(--el-text-color-secondary);
    font-size: 12px;
    line-height: 1.5;
    overflow-wrap: anywhere;
  }
}

.security-card-icon {
  display: grid;
  place-items: center;
  width: 34px;
  height: 34px;
  flex: none;
  border-radius: 10px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 17px;

  &.tone-jade {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }

  &.tone-teal {
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
  }

  &.tone-indigo {
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
  }

  &.tone-danger {
    background: var(--el-color-danger-light-9);
    color: var(--el-color-danger);
  }
}

.card-toggle {
  flex: none;
  margin-left: 0;
}

/* ───────── 登录密码 ───────── */
.password-form-grid {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 2px 14px;

  :deep(.el-form-item) {
    margin-bottom: 14px;
  }

  :deep(.el-form-item__label) {
    margin-bottom: 6px;
    line-height: 1.4;
  }

  :deep(.el-input__wrapper) {
    min-height: 38px;
  }
}

.form-note {
  display: inline-flex;
  align-items: center;
  min-height: 38px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.5;
}

.password-strength {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
  padding-top: 26px;
  box-sizing: border-box;
}

.strength-bars {
  display: inline-flex;
  flex: 1;
  gap: 4px;
  min-width: 0;

  i {
    flex: 1;
    height: 5px;
    border-radius: 3px;
    background: var(--el-fill-color-dark);
    transition: background-color var(--el-transition-duration-fast);

    &.on {
      background: var(--el-color-primary);
    }
  }
}

.password-strength strong {
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-weight: 500;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

/* ───────── MFA ───────── */
.mfa-methods {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  margin-bottom: 12px;

  > span {
    display: inline-flex;
    align-items: center;
    gap: 5px;
    height: 28px;
    padding: 0 9px;
    border: 1px solid var(--el-border-color-lighter);
    border-radius: 8px;
    background: var(--el-bg-color);
    color: var(--el-text-color-secondary);
    font-size: 11.5px;
    white-space: nowrap;

    &.is-selected {
      border-color: var(--el-color-primary-light-5);
      background: var(--el-color-primary-light-9);
      color: var(--el-color-primary);
    }
  }
}

.mfa-setup {
  display: flex;
  flex-direction: column;
  gap: 10px;
  margin-bottom: 12px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-lighter);
}

.mfa-tip {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.6;
}

.mfa-secret {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  font-size: 12px;

  code,
  .mfa-secret-label {
    padding: 4px 8px;
    border-radius: 6px;
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
    font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
    overflow-wrap: anywhere;
  }

  .mfa-secret-label {
    background: transparent;
    color: var(--el-text-color-secondary);
    font-family: inherit;
  }
}

.mfa-uri {
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  line-height: 1.5;
  overflow-wrap: anywhere;
}

.mfa-code-input {
  max-width: 220px;
}

.mfa-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.mfa-backup {
  margin-bottom: 12px;
  padding: 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-fill-color-lighter);
}

.mfa-backup-codes {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 8px;
}

.backup-code {
  padding: 4px 8px;
  border-radius: 6px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
  font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
  overflow-wrap: anywhere;
}

/* ───────── 登录信息 ───────── */
.login-facts {
  display: flex;
  flex-direction: column;
  margin: 0;

  > div {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 14px;
    min-height: 36px;
    padding: 7px 0;
    border-bottom: 1px solid var(--el-border-color-extra-light);
    font-size: 12.5px;

    &:last-child {
      border-bottom: 0;
    }
  }

  dt {
    color: var(--el-text-color-secondary);
    white-space: nowrap;
  }

  dd {
    margin: 0;
    min-width: 0;
    color: var(--el-text-color-primary);
    font-weight: 500;
    text-align: right;
    overflow-wrap: anywhere;
    font-variant-numeric: tabular-nums;
  }
}

/* ───────── 账号绑定 ───────── */
.bound-count {
  flex: none;
}

.binding-list {
  display: flex;
  flex-direction: column;
}

.binding-subhead {
  display: flex;
  flex-direction: column;
  gap: 2px;
  margin: 12px 0 2px;

  h3 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 13px;
    font-weight: 600;
    line-height: 1.4;
  }

  p {
    margin: 0;
    color: var(--el-text-color-secondary);
    font-size: 11.5px;
    line-height: 1.5;
  }
}

.binding-row {
  display: flex;
  align-items: center;
  gap: 9px;
  min-height: 48px;
  padding: 7px 0;
  border-bottom: 1px solid var(--el-border-color-extra-light);

  &:last-child {
    padding-bottom: 0;
    border-bottom: 0;
  }
}

.binding-icon {
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  overflow: hidden;
  border-radius: 9px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 15px;

  &.tone-teal {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }
}

.bind-logo {
  width: 100%;
  height: 100%;
  object-fit: contain;
}

.binding-info {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 2px;
  min-width: 0;

  strong {
    color: var(--el-text-color-primary);
    font-size: 12.5px;
    font-weight: 550;
    line-height: 1.4;
  }

  span {
    color: var(--el-text-color-secondary);
    font-size: 12px;
    line-height: 1.4;
    overflow-wrap: anywhere;
  }
}

.binding-row :deep(.el-button) {
  flex: none;
  padding: 0 2px;
  font-size: 12px;
}

.empty-hint {
  padding: 8px 0 2px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.verify-panel {
  margin-top: 14px;
  padding-top: 14px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.verify-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 8px;

  h3 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 13px;
    font-weight: 600;
  }
}

.verify-form {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 2px 12px;
  align-items: end;

  :deep(.el-form-item) {
    margin-bottom: 12px;
  }

  :deep(.el-form-item__label) {
    margin-bottom: 6px;
    line-height: 1.4;
  }
}

.verify-submit-row {
  grid-column: 1 / -1;
}

.code-row {
  display: flex;
  gap: 8px;
  width: 100%;

  .el-input {
    flex: 1;
    min-width: 0;
  }
}

/* ───────── 底部信息 ───────── */
.danger-card {
  border-color: var(--el-color-danger-light-5);
}

.danger-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 14px;

  :deep(.el-button) {
    flex: none;
    margin-left: 0;
  }
}

.security-card-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-top: auto;
  padding-top: 12px;
  border-top: 1px solid var(--el-border-color-extra-light);

  &.end {
    justify-content: flex-end;
  }
}

.security-foot-note {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  margin: 0 2px;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  line-height: 1.65;

  .el-icon {
    flex: none;
    margin-top: 2px;
  }
}

@media (max-width: 1100px) {
  .security-grid {
    grid-template-columns: 1fr;
  }

  .security-banner::after {
    display: none;
  }
}

@media (max-width: 760px) {
  .page-heading {
    align-items: stretch;
  }

  .security-banner {
    flex-wrap: wrap;
    align-items: flex-start;
    padding: 14px;
  }

  .security-score {
    width: 64px;
    height: 64px;
    margin-left: auto;

    strong {
      font-size: 18px;
    }

    span {
      display: none;
    }
  }

  .account-card {
    padding: 16px;
    border-radius: 14px;
  }

  .security-card-head {
    flex-wrap: wrap;
  }

  .password-form-grid,
  .verify-form {
    grid-template-columns: 1fr;
  }

  .password-strength {
    padding-top: 0;
    margin-bottom: 12px;
  }

  .security-card-foot {
    flex-wrap: wrap;
  }

  .danger-row {
    flex-wrap: wrap;
    align-items: flex-start;
  }

  .binding-row {
    flex-wrap: wrap;
  }

  .binding-info {
    flex-basis: calc(100% - 40px);
  }

  .binding-row :deep(.el-button) {
    margin-left: 39px;
  }
}
</style>
