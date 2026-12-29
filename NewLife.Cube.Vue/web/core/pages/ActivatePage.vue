<!--
  账号激活页 — 邮箱/手机验证激活

  支持两种激活方式：
  1. 邮箱链接直达：激活邮件链接指向 /activate?token=xxx&account=xxx，本页解析后调用 GET /Auth/Activate
  2. 验证码激活：输入邮箱/手机号 + 验证码（发码走 POST /Auth/SendActivateCode），调 POST /Auth/Activate

  激活成功后跳转登录页。
-->
<template>
  <AuthShell
    :title="t('activate.title')"
    :description="t('activate.hint')"
    :eyebrow="t('login.welcomeEyebrow')"
    heading-id="activate-heading"
  >
      <!-- 结果态 -->
      <div v-if="done" class="result-box">
        <div class="result-icon">✓</div>
        <div class="result-title">{{ t('activate.success') }}</div>
        <div class="result-desc">{{ t('activate.successDesc') }}</div>
        <button type="button" class="primary-btn" @click="goLogin">{{ t('activate.goLogin') }}</button>
      </div>

      <!-- 链接激活失败（无 token 时走验证码表单） -->
      <div v-else-if="linkError" class="link-error">
        <div class="result-desc">{{ linkError }}</div>
        <p class="fallback-tip">{{ t('activate.fallbackTip') }}</p>
      </div>

      <!-- 验证码激活表单 -->
      <form v-if="!done" class="activate-form" @submit.prevent="handleSubmit">
        <!-- 渠道选择 -->
        <div class="channel-row">
          <button
            type="button"
            class="channel-btn"
            :class="{ active: form.channel === 'mail' }"
            @click="form.channel = 'mail'"
          >
            {{ t('activate.channelMail') }}
          </button>
          <button
            type="button"
            class="channel-btn"
            :class="{ active: form.channel === 'sms' }"
            @click="form.channel = 'sms'"
          >
            {{ t('activate.channelSms') }}
          </button>
        </div>

        <!-- 邮箱/手机号 -->
        <div class="input-group">
          <label class="input-label" for="activate-account">
            {{ form.channel === 'mail' ? t('activate.accountMail') : t('activate.accountMobile') }}
          </label>
          <el-input
            id="activate-account"
            data-cy="activate-account"
            v-model="form.account"
            :placeholder="form.channel === 'mail' ? t('activate.accountMailPlaceholder') : t('activate.accountMobilePlaceholder')"
            size="large"
            :class="{ 'is-error': !!errors.account }"
            @input="clearError('account')"
          />
          <span v-if="errors.account" class="input-error">{{ errors.account }}</span>
        </div>

        <!-- 验证码 -->
        <div class="input-group">
          <label class="input-label" for="activate-code">{{ t('activate.code') }}</label>
          <div class="code-row">
            <el-input
              id="activate-code"
              data-cy="activate-code"
              v-model="form.code"
              :placeholder="t('activate.codePlaceholder')"
              size="large"
              maxlength="6"
              :class="{ 'is-error': !!errors.code }"
              @input="clearError('code')"
            />
            <button type="button" class="code-btn" :disabled="sending" @click="handleSendCode">
              {{ sending ? t('activate.sending') : t('activate.sendCode') }}
            </button>
          </div>
          <span v-if="errors.code" class="input-error">{{ errors.code }}</span>
        </div>

        <!-- 激活按钮 -->
        <button type="submit" class="primary-btn" :disabled="submitting">
          {{ submitting ? t('activate.submitting') : t('activate.submit') }}
        </button>

        <!-- 返回登录 -->
        <button type="button" class="link-btn" @click="goLogin">{{ t('activate.backLogin') }}</button>
      </form>
  </AuthShell>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { activateByLink, activateByCode, sendActivateCode } from '../utils/loginApi';
import AuthShell from './login/AuthShell.vue';
import { useSiteStore } from '../stores/site';

const route = useRoute();
const router = useRouter();
const { t } = useI18n();
const siteStore = useSiteStore();

/** 是否已完成激活 */
const done = ref<boolean>(false);
/** 链接激活失败原因 */
const linkError = ref<string>('');
/** 提交中 */
const submitting = ref<boolean>(false);
/** 发码中 */
const sending = ref<boolean>(false);

const form = reactive<{ channel: 'mail' | 'sms'; account: string; code: string }>({
  channel: 'mail',
  account: '',
  code: '',
});
const errors = ref<Record<string, string | undefined>>({});

function clearError(field: string): void {
  errors.value[field] = undefined;
}

function isMobile(v: string): boolean {
  return /^1[3-9]\d{9}$/.test(v);
}

function isMail(v: string): boolean {
  return /^[\w.+-]+@[\w-]+(\.[\w-]+)+$/.test(v);
}

/** 前往登录页 */
function goLogin(): void {
  router.push('/login');
}

/** 邮箱链接直达激活 */
async function activateByLinkToken(token: string, account: string): Promise<void> {
  submitting.value = true;
  try {
    const res = await activateByLink(token, account);
    if (res.code === 0 && res.data?.activated) {
      done.value = true;
      ElMessage.success(t('activate.success'));
    } else {
      linkError.value = res.message || t('activate.linkInvalid');
    }
  } catch (err: unknown) {
    linkError.value = err instanceof Error ? err.message : t('activate.failedRetry');
  } finally {
    submitting.value = false;
  }
}

/** 发送激活验证码 */
async function handleSendCode(): Promise<void> {
  const account = form.account.trim();
  if (!account) {
    errors.value.account = form.channel === 'mail' ? t('activate.accountMailPlaceholder') : t('activate.accountMobilePlaceholder');
    return;
  }
  if (form.channel === 'mail' && !isMail(account)) {
    errors.value.account = t('activate.mailInvalid');
    return;
  }
  if (form.channel === 'sms' && !isMobile(account)) {
    errors.value.account = t('activate.mobileInvalid');
    return;
  }

  sending.value = true;
  try {
    const res = await sendActivateCode(form.channel === 'mail' ? 'Mail' : 'Sms', account);
    if (res.code === 0) {
      ElMessage.success(t('activate.codeSent'));
    } else {
      ElMessage.error(res.message || t('activate.codeFailed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('activate.codeFailed'));
  } finally {
    sending.value = false;
  }
}

/** 验证码激活提交 */
async function handleSubmit(): Promise<void> {
  errors.value = {};
  let valid = true;

  const account = form.account.trim();
  if (!account) {
    errors.value.account = form.channel === 'mail' ? t('activate.accountMailPlaceholder') : t('activate.accountMobilePlaceholder');
    valid = false;
  } else if (form.channel === 'mail' && !isMail(account)) {
    errors.value.account = t('activate.mailInvalid');
    valid = false;
  } else if (form.channel === 'sms' && !isMobile(account)) {
    errors.value.account = t('activate.mobileInvalid');
    valid = false;
  }

  if (!form.code.trim()) {
    errors.value.code = t('activate.codeRequired');
    valid = false;
  }

  if (!valid) return;

  submitting.value = true;
  try {
    const res = await activateByCode(form.channel, account, form.code.trim());
    if (res.code === 0 && res.data?.activated) {
      done.value = true;
      ElMessage.success(t('activate.success'));
    } else {
      ElMessage.error(res.message || t('activate.failed'));
    }
  } catch (err: unknown) {
    ElMessage.error(err instanceof Error ? err.message : t('activate.failedRetry'));
  } finally {
    submitting.value = false;
  }
}

onMounted(() => {
  // 认证壳层共享站点品牌；失败时保持默认名称，不阻塞激活流程
  if (!siteStore.config) void siteStore.load();

  const token = route.query.token as string | undefined;
  const account = route.query.account as string | undefined;

  // Vue Router 的 route.query 已按 URL 查询参数规则解码一次。
  // 后端也已通过 Uri.EscapeDataString 生成 account；这里再次 decodeURIComponent
  // 会把账号原本包含的 "%2B" 等文本二次解码，反而改变真实账号。
  // 邮箱激活链接直达
  if (token && account) {
    activateByLinkToken(token, account);
    return;
  }

  // 无 token：根据 query 预填账号（如从邮件点击但链接已失效）
  if (account) {
    form.account = account;
    form.channel = isMobile(form.account) ? 'sms' : 'mail';
  }
});
</script>

<style scoped>
.activate-form {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.channel-row {
  display: flex;
  gap: 8px;
}

.channel-btn {
  flex: 1;
  height: 38px;
  border: 1px solid var(--el-border-color-dark);
  border-radius: 10px;
  background: var(--el-fill-color-blank);
  color: var(--el-text-color-secondary);
  font-family: inherit;
  font-size: 12.5px;
  line-height: 1.4;
  cursor: pointer;
  transition: border-color 0.15s ease, color 0.15s ease, background-color 0.15s ease;
}

.channel-btn:hover {
  border-color: var(--el-border-color-darker);
  color: var(--el-text-color-primary);
}

.channel-btn.active {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-weight: 600;
}

.channel-btn:focus-visible,
.code-btn:focus-visible,
.primary-btn:focus-visible,
.link-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 3px;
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

.activate-form :deep(.el-input__wrapper) {
  height: 43px;
  min-height: 43px;
  padding: 0 12px;
  border: 1px solid var(--el-border-color-dark);
  border-radius: 10px;
  background: var(--el-fill-color-blank);
  box-shadow: none !important;
  transition: border-color 0.15s ease, box-shadow 0.15s ease;
}

.activate-form :deep(.el-input__wrapper:hover) {
  border-color: var(--el-border-color-darker);
}

.activate-form :deep(.el-input__wrapper.is-focus) {
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 3px var(--wb-focus-ring, var(--el-color-primary-light-8)) !important;
}

.activate-form :deep(.el-input.is-error .el-input__wrapper) {
  border-color: var(--el-color-danger) !important;
  box-shadow: 0 0 0 3px var(--el-color-danger-light-8) !important;
}

.activate-form :deep(.el-input__inner) {
  font-size: 13.5px;
  color: var(--el-text-color-primary);
}

.activate-form :deep(.el-input__inner::placeholder) {
  color: var(--el-text-color-placeholder);
}

.code-row {
  display: flex;
  gap: 8px;
  align-items: center;
}

.code-row .el-input {
  flex: 1;
  min-width: 0;
}

.code-btn {
  flex-shrink: 0;
  height: 43px;
  padding: 0 14px;
  border: 1px solid var(--el-border-color-dark);
  border-radius: 10px;
  background: var(--el-fill-color-blank);
  color: var(--el-color-primary);
  font-family: inherit;
  font-size: 12.5px;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}

.code-btn:hover:not(:disabled) {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.code-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.input-error {
  color: var(--el-color-danger);
  font-size: 12px;
  line-height: 1.5;
}

/* 主按钮：与登录按钮同规格；深色主题主色为浅色，用深墨色前景。 */
.primary-btn {
  width: 100%;
  height: 43px;
  padding: 0 18px;
  border: none;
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

html.dark .primary-btn {
  color: var(--el-color-black);
}

.primary-btn:hover:not(:disabled) {
  background: var(--el-color-primary-light-3);
  box-shadow: var(--wb-shadow-btn, var(--el-box-shadow-lighter));
}

.primary-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.link-btn {
  align-self: center;
  padding: 4px 8px;
  border: none;
  border-radius: 6px;
  background: transparent;
  color: var(--el-color-primary);
  font-family: inherit;
  font-size: 12.5px;
  cursor: pointer;
}

.link-btn:hover {
  text-decoration: underline;
}

/* 结果态 */
.result-box {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 12px;
  padding: 16px 0;
  text-align: center;
}

.result-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 56px;
  height: 56px;
  border-radius: 50%;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 28px;
}

.result-title {
  color: var(--el-text-color-primary);
  font-size: 18px;
  font-weight: 600;
}

.result-desc {
  color: var(--el-text-color-regular);
  font-size: 14px;
  line-height: 1.7;
}

.link-error {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin-bottom: 16px;
}

.fallback-tip {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.6;
}

@media (max-width: 520px) {
  .code-btn {
    padding: 0 10px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .channel-btn,
  .code-btn,
  .primary-btn,
  .activate-form :deep(.el-input__wrapper) {
    transition: none;
  }
}
</style>
