<script setup lang="ts">
/**
 * 角色页页头：访问控制标题 + 权限说明 / 新建角色。
 * 新建按钮与 CubeTable 的 add 权限口径一致（pageSetting + 用户权限 + 只读）。
 */
import { computed, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { Plus, QuestionFilled } from '@element-plus/icons-vue';
import { usePagePermissions } from '@newlifex/cube-vue/core/composables/usePagePermissions';
import type { CubeEngineContext } from '@newlifex/cube-vue/core/engine/types';
import RoleHelpDialog from './RoleHelpDialog.vue';
import { installRoleMessages } from '../role.messages';

defineOptions({ name: 'RolePageHeader' });

installRoleMessages();

const props = defineProps<{ ctx: CubeEngineContext }>();
const { t } = useI18n();
const permissions = usePagePermissions(props.ctx);
const helpVisible = ref(false);

const canAdd = computed(
  () =>
    !props.ctx.sharing.value &&
    props.ctx.pageSetting.value?.isReadOnly !== true &&
    props.ctx.pageSetting.value?.enableAdd !== false &&
    permissions.canAdd.value,
);
</script>

<template>
  <header class="role-heading">
    <div class="role-heading-copy">
      <p class="role-kicker">{{ t('rolePage.kicker') }}</p>
      <h1 class="role-title">{{ t('rolePage.title') }}</h1>
      <p class="role-subtitle">{{ t('rolePage.subtitle') }}</p>
    </div>
    <div class="role-heading-actions">
      <el-button :icon="QuestionFilled" data-testid="role-help" @click="helpVisible = true">
        {{ t('rolePage.help') }}
      </el-button>
      <el-button
        v-if="canAdd"
        type="primary"
        :icon="Plus"
        data-testid="role-add"
        @click="ctx.openCreate()"
      >
        {{ t('role.add') }}
      </el-button>
    </div>
  </header>
  <RoleHelpDialog v-model="helpVisible" />
</template>

<style lang="scss" scoped>
.role-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 24px;
  flex-wrap: wrap;
}

.role-heading-copy {
  min-width: 0;
}

.role-kicker {
  margin: 0 0 2px;
  color: var(--el-color-primary);
  font-size: 10.5px;
  font-weight: 600;
  letter-spacing: 0.12em;
}

.role-title {
  margin: 0 0 4px;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.28;
  letter-spacing: -0.015em;
}

.role-subtitle {
  max-width: 760px;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
}

.role-heading-actions {
  display: flex;
  align-items: center;
  gap: 7px;
  flex: none;
  flex-wrap: wrap;
  :deep(.el-button + .el-button) { margin-inline-start: 0; }
}

@media (max-width: 760px) {
  .role-title {
    font-size: 24px;
  }

  .role-heading {
    align-items: flex-start;
  }
}
</style>
