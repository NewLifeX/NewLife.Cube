<script setup lang="ts">
import { onMounted } from 'vue';
import { useI18n } from 'vue-i18n';
import UserSearchSelect from '@newlifex/cube-vue/core/components/UserSearchSelect.vue';
import type { TenantMemberRow } from '@newlifex/cube-vue/core/utils/tenantMember';
import { useTenantMembers } from './useTenantMembers';

const { t } = useI18n();
const {
  tenantId,
  tenantName,
  members,
  roles,
  loading,
  acting,
  userId,
  roleIds,
  guardOf,
  load,
  addMember,
  toggleMember,
  removeMember,
} = useTenantMembers();

onMounted(() => load());
</script>

<template>
  <div class="tenant-members">
    <div class="page-header">
      <div>
        <h1>{{ t('tenantMember.title', { name: tenantName || `#${tenantId}` }) }}</h1>
        <p>{{ t('tenantMember.subtitle') }}</p>
      </div>
      <div class="page-links">
        <router-link to="/Admin/Tenant">{{ t('tenantMember.back') }}</router-link>
        <router-link :to="`/Admin/TenantUser?tenantId=${tenantId}`">
          {{ t('tenantMember.standardList') }}
        </router-link>
      </div>
    </div>

    <el-card v-if="tenantId > 0" class="add-card">
      <div class="add-row">
        <UserSearchSelect v-model="userId" />
        <el-select v-model="roleIds" multiple collapse-tags :placeholder="t('tenantMember.roles')">
          <el-option v-for="role in roles" :key="role.id" :label="role.name" :value="role.id" />
        </el-select>
        <el-button type="primary" :loading="acting" @click="addMember()">
          {{ t('tenantMember.add') }}
        </el-button>
      </div>
    </el-card>

    <el-table v-loading="loading" :data="members" border>
      <el-table-column prop="userName" :label="t('tenantMember.user')" min-width="160" />
      <el-table-column prop="roleNames" :label="t('tenantMember.roles')" min-width="160" />
      <el-table-column :label="t('tenantMember.status')" width="120">
        <template #default="{ row }">
          <el-tag :type="(row as TenantMemberRow).enable ? 'success' : 'info'">
            {{ (row as TenantMemberRow).enable ? t('tenantMember.enable') : t('tenantMember.disable') }}
          </el-tag>
        </template>
      </el-table-column>
      <el-table-column prop="joinedAt" :label="t('tenantMember.joined')" width="180" />
      <el-table-column :label="t('common.actions')" width="180">
        <template #default="{ row }">
          <el-button v-if="guardOf(row as TenantMemberRow) !== 'admin' || !(row as TenantMemberRow).enable" link type="primary" @click="toggleMember(row as TenantMemberRow)">
            {{ (row as TenantMemberRow).enable ? t('tenantMember.disable') : t('tenantMember.enable') }}
          </el-button>
          <el-button v-if="!guardOf(row as TenantMemberRow)" link type="danger" @click="removeMember(row as TenantMemberRow)">
            {{ t('tenantMember.remove') }}
          </el-button>
          <span v-if="guardOf(row as TenantMemberRow) === 'admin'" class="muted">{{ t('tenantMember.admin') }}</span>
          <span v-else-if="guardOf(row as TenantMemberRow) === 'self'" class="muted">{{ t('tenantMember.self') }}</span>
        </template>
      </el-table-column>
      <template #empty>
        <span class="muted">{{ t('tenantMember.empty') }}</span>
      </template>
    </el-table>
  </div>
</template>

<style scoped>
.tenant-members {
  display: flex;
  flex-direction: column;
  gap: 12px;
}
.page-header {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  align-items: flex-start;
}
.page-header h1 {
  margin: 0;
  font-size: 20px;
}
.page-header p,
.muted {
  margin: 4px 0 0;
  color: var(--el-text-color-secondary);
}
.page-links {
  display: flex;
  gap: 12px;
}
.add-row {
  display: flex;
  gap: 8px;
  align-items: center;
}
.add-row :deep(.user-search-select),
.add-row .el-select {
  width: 280px;
}
@media (max-width: 768px) {
  .page-header,
  .add-row {
    flex-direction: column;
    align-items: stretch;
  }
  .add-row :deep(.user-search-select),
  .add-row .el-select {
    width: 100%;
  }
}
</style>
