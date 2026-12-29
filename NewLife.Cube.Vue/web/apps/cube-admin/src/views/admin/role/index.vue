<script setup lang="ts">
/**
 * 角色与权限。
 *
 * 角色列表、搜索、分页与增删改弹窗仍由 `CubeTable` 按 `/meta` 驱动；
 * `#table` 插槽换成「角色列表 + 当前角色权限矩阵」工作区，
 * 权限树来自既有 `/Admin/Role/PermissionTree`，保存走既有 `/Admin/Role/SavePermission`。
 * 页面身份由标签/侧栏承担：不再渲染可见页头，新增只保留左栏入口，
 * 权限说明入口放在工具栏右侧，并关闭 CubeTable 通用页面说明避免重复。
 */
import { ref } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { QuestionFilled } from '@element-plus/icons-vue';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import RoleHelpDialog from './components/RoleHelpDialog.vue';
import RoleToolbar from './components/RoleToolbar.vue';
import RoleWorkspace from './components/RoleWorkspace.vue';
import { installRoleMessages } from './role.messages';

defineOptions({ name: 'AdminRolePage' });

installRoleMessages();

const route = useRoute();
const { t } = useI18n();
const helpVisible = ref(false);
</script>

<template>
  <CubeTable
    :key="route.path"
    :show-search="false"
    :show-add="false"
    :show-import="false"
    :show-page-help="false"
    :columns-setting="false"
    :page-description="t('rolePage.subtitle')"
  >
    <template #actions="{ ctx }">
      <RoleToolbar :ctx="ctx" />
    </template>
    <template #toolbar-extra>
      <el-button :icon="QuestionFilled" data-testid="role-help" @click="helpVisible = true">
        {{ t('rolePage.help') }}
      </el-button>
    </template>
    <template #table="{ ctx }">
      <RoleWorkspace :ctx="ctx" />
    </template>
  </CubeTable>
  <RoleHelpDialog v-model="helpVisible" />
</template>

<style scoped>
/* 角色工具栏在 #actions 槽内承载自定义搜索：让操作组吃满剩余工具栏宽度，
   避免 CubeTableActions 的 auto 宽度把内嵌搜索挤成 0。 */
:deep(.ctt-actions > .cta) {
  flex: 1 1 auto;
  min-width: 0;
}

:deep(.ctt-actions > .cta > .cta-left) {
  flex: 1 1 auto;
  min-width: 0;
}

/* 条件展开后工具栏会变高，右侧权限说明/刷新/高级保持与第一行筛选对齐。 */
:deep(.ctt:has(.cts-grid--expanded)) {
  align-items: flex-start;
}

:deep(.ctt:has(.cts-grid--expanded) .role-toolbar) {
  align-items: flex-start;
}
</style>
