<!--
  安全中心 — 邮箱/手机验证状态与验证/更换入口

  展示当前用户邮箱/手机验证状态（/Auth/Info 的 mailVerified/mobileVerified），
  支持已验证用户验证/更换联系方式（发码走 /Auth/SendCode action=bind，提交走 /Auth/VerifyContact）。
-->
<template>
  <div class="security-page">
    <h2 class="page-title">{{ t('security.title') }}</h2>

    <!-- 邮箱 -->
    <el-card class="contact-card" shadow="never">
      <div class="contact-row">
        <div class="contact-info">
          <div class="contact-label">{{ t('security.mail') }}</div>
          <div class="contact-value">
            <span class="contact-text">{{ info?.mail || t('security.unbound') }}</span>
            <el-tag :type="info?.mailVerified ? 'success' : 'warning'" size="small">
              {{ info?.mailVerified ? t('security.verified') : t('security.unverified') }}
            </el-tag>
          </div>
        </div>
        <el-button
          v-if="info?.mail"
          type="primary"
          plain
          size="small"
          @click="openPanel('mail')"
        >
          {{ info?.mailVerified ? t('security.change') : t('security.verify') }}
        </el-button>
      </div>
    </el-card>

    <!-- 手机 -->
    <el-card class="contact-card" shadow="never">
      <div class="contact-row">
        <div class="contact-info">
          <div class="contact-label">{{ t('security.mobile') }}</div>
          <div class="contact-value">
            <span class="contact-text">{{ info?.mobile || t('security.unbound') }}</span>
            <el-tag :type="info?.mobileVerified ? 'success' : 'warning'" size="small">
              {{ info?.mobileVerified ? t('security.verified') : t('security.unverified') }}
            </el-tag>
          </div>
        </div>
        <el-button
          v-if="info?.mobile"
          type="primary"
          plain
          size="small"
          @click="openPanel('sms')"
        >
          {{ info?.mobileVerified ? t('security.change') : t('security.verify') }}
        </el-button>
      </div>
    </el-card>

    <!-- 修改密码 -->
    <el-card class="contact-card" shadow="never">
      <div class="contact-row">
        <div class="contact-info">
          <div class="contact-label">{{ t('user.changePassword') }}</div>
          <div class="contact-value">
            <span class="contact-text">{{ t('security.changePasswordHint') }}</span>
          </div>
        </div>
        <el-button type="primary" plain size="small" data-cy="password-toggle" @click="togglePasswordPanel">
          {{ passwordOpen ? t('security.collapse') : t('user.changePassword') }}
        </el-button>
      </div>
    </el-card>

    <!-- 修改密码表单 -->
    <el-card v-if="passwordOpen" class="verify-panel" shadow="never">
      <template #header>
        <span>
          {{ t('user.changePassword') }}
          <el-button text type="primary" size="small" @click="passwordOpen = false">{{ t('security.collapse') }}</el-button>
        </span>
      </template>
      <el-form label-width="110px" @submit.prevent>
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
        <el-form-item v-else>
          <span class="contact-text">{{ t('security.oldPasswordNotNeeded') }}</span>
        </el-form-item>
        <el-form-item :label="t('user.newPassword')" required>
          <el-input v-model="passwordForm.NewPassword" type="password" show-password autocomplete="new-password" data-cy="password-new" />
        </el-form-item>
        <el-form-item :label="t('user.confirmPassword')" required>
          <el-input v-model="passwordForm.NewPassword2" type="password" show-password autocomplete="new-password" data-cy="password-confirm" />
        </el-form-item>
        <el-form-item>
          <el-button type="primary" :loading="passwordSubmitting" @click="handleChangePassword" data-cy="password-submit">
            {{ t('security.submit') }}
          </el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- 验证/更换面板 -->
    <el-card v-if="panel" class="verify-panel" shadow="never">
      <template #header>
        <span>
          {{ panel === 'mail' ? t('security.verifyMailPanel') : t('security.verifyMobilePanel') }}
          <el-button text type="primary" size="small" @click="panel = null">{{ t('security.collapse') }}</el-button>
        </span>
      </template>
      <el-form label-width="90px" @submit.prevent>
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
        <el-form-item>
          <el-button type="primary" :loading="submitting" @click="handleVerify" data-cy="verify-submit">
            {{ t('security.submit') }}
          </el-button>
        </el-form-item>
      </el-form>
    </el-card>

    <!-- 第三方账号绑定（SSO 绑定/解绑） -->
    <el-card class="contact-card" shadow="never" data-cy="oauth-binds">
      <template #header>
        <div class="card-head">
          <span>{{ t('security.oauthBinds') }}</span>
          <span class="card-hint">{{ t('security.oauthBindsHint') }}</span>
        </div>
      </template>
      <div v-if="bindItems.length === 0" class="empty-hint">{{ t('security.oauthEmpty') }}</div>
      <div v-for="item in bindItems" :key="item.name" class="bind-row" :data-cy="`bind-${item.name}`">
        <div class="bind-info">
          <img v-if="item.logo" :src="item.logo" class="bind-logo" :alt="item.nickName || item.name" />
          <div>
            <div class="bind-name">{{ item.nickName || item.name }}</div>
            <div class="bind-account">
              {{ item.bound ? item.account || t('security.bound') : t('security.unbound') }}
            </div>
          </div>
        </div>
        <el-button
          v-if="item.bound"
          type="danger"
          plain
          size="small"
          :loading="unbinding === item.name"
          @click="handleUnbind(item.name)"
        >
          {{ t('apiHome.api.unbind.name') }}
        </el-button>
        <el-button v-else type="primary" plain size="small" @click="handleBind(item.name)">
          {{ t('apiHome.api.bind.name') }}
        </el-button>
      </div>
    </el-card>

    <!-- MFA 管理 -->
    <el-card v-if="mfa.available" class="contact-card" shadow="never" data-cy="mfa-card">
      <div class="contact-row">
        <div class="contact-info">
          <div class="contact-label">{{ t('security.mfaTitle') }}</div>
          <div class="contact-value">
            <el-tag :type="mfa.enabled ? 'success' : 'info'" size="small">
              {{ mfa.enabled ? t('security.mfaEnabled') : t('security.mfaDisabled') }}
            </el-tag>
            <span class="contact-text">{{ mfa.enabled ? t('security.mfaEnabledHint') : t('security.mfaDisabledHint') }}</span>
          </div>
        </div>
        <el-button
          v-if="mfa.enabled"
          type="danger"
          plain
          size="small"
          :loading="mfaBusy"
          @click="handleMfaDisable"
        >
          {{ t('security.mfaDisable') }}
        </el-button>
        <el-button v-else type="primary" plain size="small" :loading="mfaBusy" @click="startMfaSetup">
          {{ t('security.mfaSetup') }}
        </el-button>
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
        <code v-for="code in backupCodes" :key="code" class="backup-code">{{ code }}</code>
      </div>
    </el-card>

    <!-- 注销账号 -->
    <el-card class="contact-card danger-card" shadow="never">
      <div class="contact-row">
        <div class="contact-info">
          <div class="contact-label">{{ t('security.closeAccount') }}</div>
          <div class="contact-value">
            <span class="contact-text">{{ t('security.closeAccountHint') }}</span>
          </div>
        </div>
        <el-button type="danger" size="small" :loading="closeBusy" @click="handleCloseAccount">
          {{ t('security.closeAccount') }}
        </el-button>
      </div>
    </el-card>

    <p class="security-tip">
      {{ t('security.tip') }}
    </p>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed, onMounted } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage, ElMessageBox } from 'element-plus';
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

const { t } = useI18n();
const userStore = useUserStore();
const router = useRouter();

/** 第三方绑定条目 */
interface BindItem {
  name: string;
  nickName?: string;
  logo?: string;
  bound: boolean;
  account?: string;
}

const binds = ref<Array<{
  name: string;
  nickName?: string;
  logo?: string;
  connects?: Array<{ provider?: string; nickName?: string; name?: string }>;
}>>([]);
const bindItems = computed<BindItem[]>(() =>
  binds.value.map((item) => {
    const connect = item.connects?.find((c) => (c.provider || '').toLowerCase() === item.name.toLowerCase());
    return {
      name: item.name,
      nickName: item.nickName,
      logo: item.logo,
      bound: !!connect,
      account: connect?.nickName || connect?.name,
    };
  }),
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
  mail?: string;
  mobile?: string;
  mailVerified?: boolean;
  mobileVerified?: boolean;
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
const passwordOpen = ref(false);
const passwordSubmitting = ref(false);
/** 是否需要校验旧密码。SSO 登录可免，普通登录必须；后端未响应该接口时按需要校验处理（保守） */
const requireOldPass = ref(true);
const passwordForm = reactive<{ OldPassword: string; NewPassword: string; NewPassword2: string }>({
  OldPassword: '',
  NewPassword: '',
  NewPassword2: '',
});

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
        connects?: Array<{ provider?: string; nickName?: string; name?: string }>;
        oAuthItems?: Array<{ name: string; nickName?: string; logo?: string }>;
      };
      binds.value = (data.oAuthItems || []).map((item) => ({
        ...item,
        connects: data.connects || [],
      }));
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

<style scoped>
.security-page {
  max-width: 720px;
  margin: 0 auto;
  padding: 24px 16px;
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.page-title {
  margin: 0 0 8px;
  font-size: 22px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.contact-card {
  border-radius: 12px;
}

.contact-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.contact-info {
  display: flex;
  flex-direction: column;
  gap: 6px;
}

.contact-label {
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.contact-value {
  display: flex;
  align-items: center;
  gap: 10px;
}

.contact-text {
  font-size: 15px;
  color: var(--el-text-color-primary);
  word-break: break-all;
}

.verify-panel {
  border-radius: 12px;
}

.code-row {
  display: flex;
  gap: 8px;
  width: 100%;
}

.code-row .el-input {
  flex: 1;
}

.security-tip {
  font-size: 12px;
  color: var(--el-text-color-secondary);
  line-height: 1.7;
  margin: 0;
}

.card-head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 12px;
}

.card-hint {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.empty-hint {
  padding: 8px 0;
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.bind-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 10px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.bind-row:last-child {
  border-bottom: 0;
}

.bind-info {
  display: flex;
  align-items: center;
  gap: 10px;
}

.bind-logo {
  width: 26px;
  height: 26px;
  object-fit: contain;
  border-radius: 6px;
}

.bind-name {
  font-size: 14px;
  color: var(--el-text-color-primary);
}

.bind-account {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.mfa-setup {
  margin-top: 12px;
  padding-top: 12px;
  border-top: 1px solid var(--el-border-color-lighter);
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.mfa-tip {
  margin: 0;
  font-size: 13px;
  color: var(--el-text-color-secondary);
  line-height: 1.6;
}

.mfa-secret {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
}

.mfa-secret code,
.backup-code {
  padding: 4px 8px;
  border-radius: 6px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-primary);
  font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
  word-break: break-all;
}

.mfa-uri {
  font-size: 12px;
  color: var(--el-text-color-placeholder);
  word-break: break-all;
}

.mfa-code-input {
  max-width: 220px;
}

.mfa-actions {
  display: flex;
  gap: 8px;
}

.mfa-backup {
  margin-top: 12px;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.danger-card {
  border-color: var(--el-color-danger-light-5);
}
</style>
