<script setup lang="ts">
/**
 * 角色页工具栏前置区：新增角色 + 元数据搜索。
 *
 * 搜索从左侧角色栏移到工具栏后，列表获得全部高度；关键字、日期区间、更多/重置/查询
 * 与右侧权限说明、刷新、高级菜单同处一行。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { Plus } from '@element-plus/icons-vue';
import CubeTableSearch from '@newlifex/cube-vue/core/components/CubeTable/CubeTableSearch.vue';
import { usePagePermissions } from '@newlifex/cube-vue/core/composables/usePagePermissions';
import type { CubeEngineContext } from '@newlifex/cube-vue/core/engine/types';
import { installRoleMessages } from '../role.messages';

defineOptions({ name: 'RoleToolbar' });

installRoleMessages();

const props = defineProps<{ ctx: CubeEngineContext }>();
const { t } = useI18n();
const permissions = usePagePermissions(props.ctx);

const canAdd = computed(
  () =>
    !props.ctx.sharing.value &&
    props.ctx.pageSetting.value?.isReadOnly !== true &&
    props.ctx.pageSetting.value?.enableAdd !== false &&
    permissions.canAdd.value,
);
</script>

<template>
  <div class="role-toolbar">
    <el-button
      v-if="canAdd"
      type="primary"
      :icon="Plus"
      data-testid="role-add"
      @click="ctx.openCreate()"
    >
      {{ t('role.add') }}
    </el-button>
    <div class="role-toolbar-search">
      <CubeTableSearch :ctx="ctx" :placeholder="t('rolePage.searchPlaceholder')" variant="toolbar" />
    </div>
  </div>
</template>

<style scoped>
.role-toolbar {
  display: flex;
  align-items: center;
  flex: 1 1 auto;
  flex-wrap: wrap;
  gap: 8px;
  min-width: 0;
}
.role-toolbar-search {
  flex: 1 1 420px;
  min-width: 0;
}
</style>
