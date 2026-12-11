<template>
  <div class="page-unauthorized" data-cy="page-unauthorized">
    <div class="status-badge" aria-hidden="true">
      <el-icon :size="56" class="badge-icon">
        <Lock />
      </el-icon>
    </div>
    <div class="status-code" aria-hidden="true">401</div>
    <h1 class="title">{{ t('pageUnauthorized.title') }}</h1>
    <p class="desc">{{ t('pageUnauthorized.desc') }}</p>
    <!-- 租户模式下的无权访问：明确告知当前租户，并提供切换入口 -->
    <p v-if="tenantName" class="tenant-hint" data-cy="unauthorized-tenant">
      {{ t('pageUnauthorized.tenantHint', { name: tenantName }) }}
    </p>
    <div class="actions">
      <el-button
        v-if="canSwitchTenant"
        size="large"
        :icon="Switch"
        data-cy="unauthorized-switch-tenant"
        @click="goTenants"
      >
        {{ t('pageUnauthorized.switchTenant') }}
      </el-button>
      <el-button
        type="primary"
        size="large"
        class="login-button"
        data-cy="unauthorized-login"
        :icon="SwitchButton"
        @click="goLogin"
      >
        {{ t('pageUnauthorized.goLogin') }}
      </el-button>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { ElButton, ElIcon } from 'element-plus';
import { Lock, Switch, SwitchButton } from '@element-plus/icons-vue';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import { getConfig } from '../configure';
import { normalizeAuthRedirect } from '../utils/authRedirect';
import { useUserStore } from '../stores/user';

const router = useRouter();
const route = useRoute();
const { t } = useI18n();
const userStore = useUserStore();
const {
  auth: { reLoginParams },
} = getConfig();
const loginPageUrl = reLoginParams?.loginPageUrl || '/login';

/** 当前租户名称。仅登录态、处于租户上下文、且开启 TenantDeniedTip 时非空 */
const tenantName = computed<string>(() => {
  const info = userStore.userInfo;
  if (!info?.tenantId) return '';
  // TenantDeniedTip 关闭时不给租户提示（与 MVC 授权层同一开关）
  if (info.tenantDeniedTip === false) return '';
  return info.tenantName || '';
});

/** 是否提供切换租户入口。开启多租户时总可进「我的租户」（含切回系统后台），不再要求已有多个租户 */
const canSwitchTenant = computed<boolean>(() => userStore.userInfo?.enableTenant === true);

function goLogin() {
  router.replace({ path: loginPageUrl, query: { redirect: normalizeAuthRedirect(route.query.redirect) } });
}

function goTenants() {
  // 与路由表一致：真实路径是 /profile/tenants（/tenants 会导致 404）
  router.push('/profile/tenants').catch(() => {});
}
</script>

<style scoped>
.page-unauthorized {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 12px;
  text-align: center;
  padding: 24px;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
}

.status-badge {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 120px;
  height: 120px;
  margin-bottom: 8px;
  border-radius: 50%;
  background: color-mix(in srgb, var(--el-color-warning) 12%, transparent);
  color: var(--el-color-warning);
}

.status-code {
  font-size: 5rem;
  line-height: 1;
  font-weight: 700;
  color: var(--el-color-warning);
}

.title {
  margin: 0;
  font-size: 1.75rem;
}

.tenant-hint {
  margin: 0;
  padding: 6px 14px;
  border-radius: 8px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 0.95rem;
}

.actions {
  display: flex;
  gap: 12px;
  flex-wrap: wrap;
  justify-content: center;
}

.desc {
  margin: 0 0 8px;
  max-width: 480px;
  color: var(--el-text-color-secondary);
}
</style>
