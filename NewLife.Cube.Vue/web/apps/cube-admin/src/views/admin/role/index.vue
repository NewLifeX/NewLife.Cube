<script setup lang="ts">
/**
 * 角色与权限。
 *
 * 角色列表、搜索、分页与增删改弹窗仍由 `CubeTable` 按 `/meta` 驱动；
 * `#table` 插槽换成「角色列表 + 当前角色权限矩阵」工作区，
 * 权限树来自既有 `/Admin/Role/PermissionTree`，保存走既有 `/Admin/Role/SavePermission`。
 */
import { useRoute } from 'vue-router';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import RolePageHeader from './components/RolePageHeader.vue';
import RoleWorkspace from './components/RoleWorkspace.vue';
import { installRoleMessages } from './role.messages';

defineOptions({ name: 'AdminRolePage' });

installRoleMessages();

const route = useRoute();
</script>

<template>
  <CubeTable class="role-page" :key="route.path" :show-search="false" :show-add="false" :columns-setting="false">
    <template #header="{ ctx }">
      <RolePageHeader :ctx="ctx" />
    </template>
    <template #table="{ ctx }">
      <RoleWorkspace :ctx="ctx" />
    </template>
  </CubeTable>
</template>

<style scoped>
/* 权限矩阵与角色列表已各自成卡，保留引擎的工具栏和分页。 */
.role-page :deep(.ct-panel) {
  border: 0;
  border-radius: 0;
  background: transparent;
  box-shadow: none;
  gap: 10px;
}

.role-page :deep(.ctt) {
  min-height: 0;
  padding: 0;
  border: 0;
}
</style>
