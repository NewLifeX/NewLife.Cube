<script setup lang="ts">
import { ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { ArrowRight, User, Lock } from '@element-plus/icons-vue';
import type { LoginConfig } from '@newlifex/cube';
import { getRememberLogin, setRememberLogin } from '../utils/tokenRefresh';

const { t } = useI18n();

const props = defineProps<{
  /** 后端登录配置。登录页不校验密码复杂度（仅要求非空），保留该属性以兼容父组件传参 */
  loginConfig?: LoginConfig;
  /** 是否正在提交（由父组件控制，展示 loading 并禁用按钮） */
  submitting?: boolean;
  /** 是否启用记住我与自动刷新联动 */
  rememberEnabled?: boolean;
}>();

const emit = defineEmits<{
  /** 客户端校验通过后，把凭据交给容器处理登录 */
  (e: 'submit', payload: { username: string; password: string; remember?: boolean }): void;
}>();

// 表单状态（展示组件内部维护，不向上依赖）
const form = ref<{ username: string; password: string }>({ username: '', password: '' });
const errors = ref<{ username?: string; password?: string }>({});
const remember = ref(getRememberLogin());

function updateRemember(value: unknown): void {
  remember.value = value === true;
  setRememberLogin(remember.value);
}

function clearError(field: 'username' | 'password'): void {
  errors.value[field] = undefined;
}

/**
 * 客户端校验（用户名 + 密码非空）。
 * 登录页不校验密码复杂度：存量用户可能使用弱密码（如默认 admin），复杂度只在新设密码时校验。
 * 校验通过才 emit('submit')，容器只负责与服务端交互。
 */
function handleSubmit(): void {
  errors.value = {};
  let valid = true;
  const username = form.value.username.trim();
  const password = form.value.password;

  if (!username) {
    errors.value.username = t('register.enterUsername');
    valid = false;
  } else if (username.length < 2) {
    errors.value.username = t('register.usernameTooShort');
    valid = false;
  }

  if (!password) {
    errors.value.password = t('register.enterPassword');
    valid = false;
  }

  if (!valid) {
    ElMessage.warning(t('register.checkInput'));
    return;
  }

  // 校验通过，把凭据交给容器处理登录
  emit('submit', {
    username: form.value.username,
    password: form.value.password,
    ...(props.rememberEnabled ? { remember: remember.value } : {}),
  });
}

/** 是否有密码输入（用于控制回车触发的表单提交） */
function onFormKeydown(e: KeyboardEvent): void {
  if (e.key === 'Enter' && !props.submitting) {
    handleSubmit();
  }
}
</script>

<template>
  <form class="login-form" @submit.prevent="handleSubmit" @keydown="onFormKeydown">
    <!-- 用户名 -->
    <div class="input-group">
      <label class="input-label" for="login-username">{{ t('register.username') }}</label>
      <el-input
        id="login-username"
        data-cy="username"
        v-model="form.username"
        :placeholder="t('login.usernamePlaceholder')"
        size="large"
        :prefix-icon="User"
        clearable
        :class="{ 'is-error': !!errors.username }"
        @input="clearError('username')"
      />
      <span v-if="errors.username" class="input-error">{{ errors.username }}</span>
    </div>

    <!-- 密码 -->
    <div class="input-group">
      <div class="input-label-row">
        <label class="input-label" for="login-password">{{ t('register.password') }}</label>
        <!-- 登录页把「忘记密码」入口放在密码标签右侧，与设计稿一致 -->
        <slot name="password-extra" />
      </div>
      <el-input
        id="login-password"
        data-cy="password"
        v-model="form.password"
        type="password"
        :placeholder="t('register.enterPassword')"
        size="large"
        :prefix-icon="Lock"
        show-password
        :class="{ 'is-error': !!errors.password }"
        @input="clearError('password')"
      />
      <span v-if="errors.password" class="input-error">{{ errors.password }}</span>
    </div>

    <!-- 图片验证码：由登录页返回 -6 后通过具名插槽插入密码与记住我之间 -->
    <slot name="captcha" />

    <div class="login-options">
      <el-checkbox
        v-if="rememberEnabled"
        :model-value="remember"
        @update:model-value="updateRemember"
      >
        {{ t('login.rememberMe') }}
      </el-checkbox>
      <span class="safe-tip">{{ t('login.secureTransfer') }}</span>
    </div>

    <!-- 登录按钮 -->
    <button
      type="submit"
      class="login-btn"
      :class="{ loading: submitting }"
      :disabled="submitting"
    >
      <span class="login-btn-text">{{ t('login.tabLogin') }}</span>
      <el-icon class="login-btn-arrow" aria-hidden="true"><ArrowRight /></el-icon>
      <span class="login-btn-spinner"></span>
    </button>
  </form>
</template>

<style scoped>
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

.input-label-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-width: 0;
}

.input-label {
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 500;
  line-height: 1.5;
}

/* 表单的内部控制统一由登录页外壳排版，覆盖 ElInput 的默认投影。 */
.login-form :deep(.el-input__wrapper) {
  height: 43px;
  min-height: 43px;
  padding-inline: 12px;
  border: 1px solid var(--el-border-color-dark);
  border-radius: 10px;
  background-color: var(--el-fill-color-blank);
  box-shadow: none !important;
  transition:
    border-color 0.15s ease,
    box-shadow 0.15s ease;
}

.login-form :deep(.el-input__wrapper:hover) {
  border-color: var(--el-border-color-darker);
}

.login-form :deep(.el-input__wrapper.is-focus) {
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 3px var(--wb-focus-ring, var(--el-color-primary-light-8)) !important;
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
  box-shadow: 0 0 0 3px var(--el-color-danger-light-8) !important;
}

.login-options {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-height: 20px;
}

.safe-tip {
  margin-left: auto;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.login-form :deep(.el-checkbox) {
  height: auto;
}

.login-form :deep(.el-checkbox__label) {
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.5;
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

.login-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 3px;
}

.login-btn-text,
.login-btn-arrow {
  transition: opacity 0.15s ease;
}

.login-btn-arrow {
  font-size: 15px;
}

.login-btn.loading .login-btn-text,
.login-btn.loading .login-btn-arrow {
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
  animation: btn-spin 0.7s linear infinite;
}

.login-btn.loading .login-btn-spinner {
  display: block;
}

@keyframes btn-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .login-btn,
  .login-form :deep(.el-input__wrapper),
  .login-form :deep(.el-input__prefix-inner) {
    transition: none;
  }

  .login-btn-spinner {
    animation: none;
  }
}
</style>
