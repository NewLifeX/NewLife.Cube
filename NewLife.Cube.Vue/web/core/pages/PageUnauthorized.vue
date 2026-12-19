<template>
  <StateCard
    data-cy="page-unauthorized"
    class="page-unauthorized"
    :code="pageCode"
    :kicker="pageKicker"
    :title="pageTitle"
    :description="pageDesc"
    :icon="Lock"
    tone="warning"
    :error-code="errorCode"
    fullscreen
  >
    <p v-if="showRedirectHint" class="state-hint">
      {{ t('statusPage.unauthorized.redirectHint') }}
    </p>
    <p v-if="requiredPermission" class="state-hint" data-cy="forbidden-permission">
      <span>{{ t('statusPage.forbidden.requiredPermission') }}</span>
      <code>{{ requiredPermission }}</code>
    </p>
    <!-- 租户模式下的无权访问：明确告知当前租户，并提供切换入口 -->
    <p v-if="tenantName" class="tenant-hint" data-cy="unauthorized-tenant">
      {{ t('pageUnauthorized.tenantHint', { name: tenantName }) }}
    </p>

    <template #actions>
      <template v-if="forbidden">
        <el-button
          type="primary"
          size="large"
          data-cy="forbidden-home"
          @click="goHome"
        >
          {{ t('statusPage.backWorkbench') }}
        </el-button>
        <el-button
          v-if="canSwitchTenant"
          size="large"
          :icon="Switch"
          data-cy="unauthorized-switch-tenant"
          @click="goTenants"
        >
          {{ t('pageUnauthorized.switchTenant') }}
        </el-button>
      </template>
      <template v-else>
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
      </template>
    </template>
  </StateCard>
</template>

<script setup lang="ts">
import { computed } from 'vue';
import { ElButton } from 'element-plus';
import { Lock, Switch, SwitchButton } from '@element-plus/icons-vue';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import { getConfig } from '../configure';
import { normalizeAuthRedirect } from '../utils/authRedirect';
import { useUserStore } from '../stores/user';
import StateCard from './components/StateCard.vue';
import { readTraceCode } from './statePage.logic';
import { installStatusMessages } from './statusPage.messages';

defineOptions({ name: 'PageUnauthorized' });

installStatusMessages();

const router = useRouter();
const route = useRoute();
const { t } = useI18n();
const userStore = useUserStore();
const {
  auth: { reLoginParams },
} = getConfig();
const loginPageUrl = reLoginParams?.loginPageUrl || '/login';

/** 403 无权限模式：显式 `?status=403`（或 `?code=403`）；默认仍保持既有 401 登录失效页 */
const forbidden = computed(() => String(route.query.status ?? route.query.code ?? '') === '403');
const pageCode = computed(() => (forbidden.value ? '403' : '401'));
const pageKicker = computed(() =>
  forbidden.value ? t('statusPage.forbidden.kicker') : t('statusPage.unauthorized.kicker'),
);
const pageTitle = computed(() =>
  forbidden.value ? t('statusPage.forbidden.title') : t('pageUnauthorized.title'),
);
const pageDesc = computed(() =>
  forbidden.value ? t('statusPage.forbidden.desc') : t('pageUnauthorized.desc'),
);

/** 403 模式下可由调用方附带所需权限（如 AuditLog:View） */
const requiredPermission = computed(() => {
  if (!forbidden.value) return '';
  const raw = route.query.permission;
  const value = Array.isArray(raw) ? raw[0] : raw;
  return typeof value === 'string' ? value.trim().slice(0, 120) : '';
});

/** 真实错误编号：优先路由 query 的 traceId / errorCode，没有就不展示 */
const errorCode = computed(() => readTraceCode(route.query as Record<string, unknown>));
const showRedirectHint = computed(() => {
  if (forbidden.value) return false;
  const raw = route.query.redirect;
  const value = Array.isArray(raw) ? raw[0] : raw;
  return typeof value === 'string' && value.trim().length > 0;
});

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

function goHome() {
  router.push('/').catch(() => {});
}

function goTenants() {
  // 与路由表一致：真实路径是 /profile/tenants（/tenants 会导致 404）
  router.push('/profile/tenants').catch(() => {});
}
</script>

<style scoped>
.state-hint {
  margin: 0 0 10px;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
}

.state-hint code {
  margin-left: 6px;
  padding: 2px 6px;
  border: 1px solid var(--el-border-color);
  border-radius: 5px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  word-break: break-all;
}

.tenant-hint {
  margin: 0 0 10px;
  padding: 9px 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 9px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.6;
}
</style>
