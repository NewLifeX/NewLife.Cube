<!--
  我的租户 — 当前登录用户加入的租户列表

  数据来自 GET /Auth/Tenants（只返回本人成员关系，包含停用关系与停用租户）。
  支持切换租户与返回系统后台（仅系统管理员）；切换成功后整页刷新，菜单与数据随租户变化。
  新版样式：页头 + 卡片化表格工具栏；窄屏表格在容器内横向滚动，不撑破页面。
-->
<template>
  <div v-loading="loading" class="account-page tenants-page">
    <header class="page-heading">
      <div class="page-heading-copy">
        <div class="page-kicker">{{ t('profile.title') }}</div>
        <h1 class="page-title">{{ t('tenant.myTenants') }}</h1>
      </div>
      <div class="page-actions">
        <el-button @click="goProfile">
          <el-icon><ArrowLeft /></el-icon>
          <span>{{ t('userMenu.profile') }}</span>
        </el-button>
      </div>
    </header>

    <section class="account-card tenants-card">
      <header class="tenants-card-head">
        <div class="tenants-title">
          <span class="tenants-icon">
            <el-icon><OfficeBuilding /></el-icon>
          </span>
          <h2>{{ t('tenant.myTenants') }}</h2>
        </div>
        <span v-if="items.length > 0" class="tenants-count">
          {{ t('grid.total', { total: items.length, unit: t('grid.unit') }) }}
        </span>
      </header>

      <div v-if="items.length > 0" class="table-wrap">
        <el-table :data="items" class="tenants-table">
          <el-table-column :label="t('tenant.name')" min-width="180">
            <template #default="{ row }">
              <span class="tenant-name">{{ row.name || row.code || `#${row.tenantId}` }}</span>
              <el-tag v-if="row.isCurrent" type="success" size="small" effect="light" class="tenant-tag">
                {{ t('tenant.currentTenant') }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="code" :label="t('tenant.code')" min-width="120" />
          <el-table-column :label="t('profile.role')" min-width="150">
            <template #default="{ row }">{{ row.roleNames || '-' }}</template>
          </el-table-column>
          <el-table-column :label="t('common.status')" width="110">
            <template #default="{ row }">
              <el-tag :type="row.enable && row.tenantEnable ? 'success' : 'info'" size="small" effect="light">
                {{ row.enable && row.tenantEnable ? t('profile.enabled') : t('profile.disabled') }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column :label="t('tenant.joinedAt')" min-width="170">
            <template #default="{ row }">{{ dateText(row.joinTime) }}</template>
          </el-table-column>
          <el-table-column :label="t('common.actions')" width="140" fixed="right">
            <template #default="{ row }">
              <el-button
                v-if="!row.isCurrent && row.canSwitch"
                type="primary"
                link
                :loading="switching"
                @click="switchTenant(row.tenantId)"
              >
                {{ t('tenant.switch') }}
              </el-button>
              <span v-else-if="row.isCurrent" class="tenant-muted">
                {{ t('tenant.currentTenant') }}
              </span>
              <span v-else class="tenant-muted">{{ t('profile.disabled') }}</span>
            </template>
          </el-table-column>
        </el-table>
      </div>

      <el-empty v-else-if="!loading" :description="t('tenant.noTenants')" />

      <div v-if="data?.isSystemAdmin && data?.currentTenantId !== 0" class="tenant-console">
        <el-button type="primary" plain :loading="switching" @click="switchTenant(0)">
          {{ t('tenant.systemConsole') }}
        </el-button>
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { ArrowLeft, OfficeBuilding } from '@element-plus/icons-vue';
import request from '../utils/request';
import { switchTenant as switchTenantApi, isRequestLayerError } from '../utils/loginApi';

defineOptions({ name: 'PageTenants' });

/** 租户成员关系（对齐 /Auth/Tenants 的 items） */
interface TenantMembership {
  tenantId: number;
  code?: string;
  name?: string;
  enable?: boolean;
  tenantEnable?: boolean;
  roleNames?: string;
  joinTime?: string;
  isCurrent?: boolean;
  canSwitch?: boolean;
}

/** /Auth/Tenants 响应 */
interface TenantMembershipResult {
  enableTenant: boolean;
  currentTenantId?: number;
  isSystemAdmin?: boolean;
  items: TenantMembership[];
}

const { t } = useI18n();
const router = useRouter();

const loading = ref(false);
const switching = ref(false);
const data = ref<TenantMembershipResult | null>(null);
const items = computed(() => data.value?.items ?? []);

/** 后端未填写的日期返回 0001-01-01，统一显示为占位符 */
const dateText = (value?: string) => (!value || value.startsWith('0001-01-01') ? '-' : value);

/** 拉取本人租户关系 */
async function fetchTenants(): Promise<void> {
  loading.value = true;
  try {
    const res = (await request.get('/Auth/Tenants')) as unknown as {
      code?: number;
      data?: TenantMembershipResult;
    };
    if (res?.code === 0 && res.data) {
      data.value = res.data;
    } else {
      ElMessage.error(t('profile.loadFailed'));
    }
  } catch (err: unknown) {
    console.error('Failed to load tenants:', err);
    ElMessage.error(t('profile.loadFailed'));
  } finally {
    loading.value = false;
  }
}

/** 切换租户。0=系统后台（仅系统管理员）；成功后整页刷新以更新菜单与数据 */
async function switchTenant(tenantId: number): Promise<void> {
  if (switching.value || tenantId === data.value?.currentTenantId) return;
  switching.value = true;
  try {
    const res = await switchTenantApi(tenantId);
    if (res?.code === 0) {
      window.location.reload();
    } else {
      ElMessage.error(res?.message || t('tenant.switchFailed'));
    }
  } catch (err: unknown) {
    console.error('Failed to switch tenant:', err);
    // 业务错误与网络错误已由统一请求层按服务端消息提示，这里只兜底请求层无法提示的异常
    if (!isRequestLayerError(err)) ElMessage.error(t('tenant.switchFailed'));
  } finally {
    switching.value = false;
  }
}

/** 返回个人中心 */
function goProfile(): void {
  router.push('/profile').catch(() => {});
}

onMounted(() => {
  fetchTenants();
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

.tenants-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.page-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.page-heading-copy {
  min-width: 0;
}

.page-kicker {
  margin-bottom: 2px;
  color: var(--el-color-primary);
  font-size: 12px;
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

.page-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex: none;

  :deep(.el-button) {
    height: 36px;
    margin-left: 0;
    padding: 0 13px;
    border-radius: 9px;
    font-size: 13px;
  }
}

.account-card {
  min-width: 0;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;
}

.tenants-card {
  overflow: hidden;
}

.tenants-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-height: 62px;
  padding: 12px 20px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  box-sizing: border-box;
}

.tenants-title {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;

  h2 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 15px;
    font-weight: 600;
    line-height: 1.4;
  }
}

.tenants-icon {
  display: grid;
  place-items: center;
  width: 32px;
  height: 32px;
  flex: none;
  border-radius: 9px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 16px;
}

.tenants-count {
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.table-wrap {
  width: 100%;
  min-width: 0;
}

.tenants-table {
  width: 100%;
}

.tenant-name {
  margin-right: 8px;
  color: var(--el-text-color-primary);
  font-weight: 550;
}

.tenant-tag {
  flex: none;
}

.tenant-muted {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.tenant-console {
  display: flex;
  justify-content: flex-end;
  padding: 14px 20px;
  border-top: 1px solid var(--el-border-color-lighter);
}

@media (max-width: 760px) {
  .page-heading {
    align-items: stretch;
  }

  .page-actions {
    width: 100%;

    :deep(.el-button) {
      flex: 1;
    }
  }

  .tenants-card {
    border-radius: 14px;
  }

  .tenants-card-head {
    padding: 12px 14px;
  }

  .tenant-console {
    padding: 12px 14px;
  }
}
</style>
