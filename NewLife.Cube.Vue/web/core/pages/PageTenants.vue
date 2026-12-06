<!--
  我的租户 — 当前登录用户加入的租户列表

  数据来自 GET /Auth/Tenants（只返回本人成员关系，包含停用关系与停用租户）。
  支持切换租户与返回系统后台（仅系统管理员）；切换成功后整页刷新，菜单与数据随租户变化。
-->
<template>
  <div v-loading="loading" class="tenants-page">
    <div class="page-head">
      <h2 class="page-title">{{ t('tenant.myTenants') }}</h2>
      <el-button link type="primary" @click="goProfile">{{ t('userMenu.profile') }}</el-button>
    </div>

    <el-card class="tenants-card" shadow="never">
      <el-table v-if="items.length > 0" :data="items" stripe>
        <el-table-column :label="t('tenant.name')" min-width="160">
          <template #default="{ row }">
            <span class="tenant-name">{{ row.name || row.code || `#${row.tenantId}` }}</span>
            <el-tag v-if="row.isCurrent" type="success" size="small" class="tenant-tag">
              {{ t('tenant.currentTenant') }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="code" :label="t('tenant.code')" min-width="120" />
        <el-table-column :label="t('profile.role')" min-width="140">
          <template #default="{ row }">{{ row.roleNames || '-' }}</template>
        </el-table-column>
        <el-table-column :label="t('common.status')" width="110">
          <template #default="{ row }">
            <el-tag :type="row.enable && row.tenantEnable ? 'success' : 'info'" size="small">
              {{ row.enable && row.tenantEnable ? t('profile.enabled') : t('profile.disabled') }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column :label="t('tenant.joinedAt')" min-width="160">
          <template #default="{ row }">{{ dateText(row.joinTime) }}</template>
        </el-table-column>
        <el-table-column :label="t('common.actions')" width="140">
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

      <el-empty v-else-if="!loading" :description="t('tenant.noTenants')" />

      <div v-if="data?.isSystemAdmin && data?.currentTenantId !== 0" class="tenant-console">
        <el-button type="primary" plain :loading="switching" @click="switchTenant(0)">
          {{ t('tenant.systemConsole') }}
        </el-button>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import request from '../utils/request';
import { switchTenant as switchTenantApi, isRequestLayerError } from '../utils/loginApi';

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

<style scoped>
.tenants-page {
  max-width: 960px;
  margin: 0 auto;
  padding: 24px 16px;
}

.page-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  margin-bottom: 16px;
}

.page-title {
  margin: 0;
  font-size: 22px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.tenants-card {
  border-radius: 12px;
}

.tenant-name {
  margin-right: 8px;
}

.tenant-tag {
  margin-left: 4px;
}

.tenant-muted {
  font-size: 13px;
  color: var(--el-text-color-secondary);
}

.tenant-console {
  margin-top: 16px;
}
</style>
