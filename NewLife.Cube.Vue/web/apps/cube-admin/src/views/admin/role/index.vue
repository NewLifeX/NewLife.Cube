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
