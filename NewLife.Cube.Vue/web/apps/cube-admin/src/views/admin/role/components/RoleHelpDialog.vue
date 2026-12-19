<script setup lang="ts">
/** 角色页「权限说明」弹窗：解释权限矩阵、数据范围与保存口径 */
import { useI18n } from 'vue-i18n';
import { installRoleMessages } from '../role.messages';

defineOptions({ name: 'RoleHelpDialog' });

installRoleMessages();

defineProps<{ modelValue: boolean }>();
const emit = defineEmits<{ 'update:modelValue': [value: boolean] }>();
const { t } = useI18n();
</script>

<template>
  <el-dialog
    :model-value="modelValue"
    :title="t('rolePage.helpTitle')"
    width="min(560px, calc(100vw - 24px))"
    append-to-body
    @update:model-value="(value: boolean) => emit('update:modelValue', value)"
  >
    <div class="role-help">
      <p class="role-help-intro">{{ t('rolePage.helpIntro') }}</p>
      <ul class="role-help-list">
        <li>{{ t('rolePage.helpFeature') }}</li>
        <li>{{ t('rolePage.helpScope') }}</li>
        <li>{{ t('rolePage.helpSave') }}</li>
      </ul>
    </div>
  </el-dialog>
</template>

<style lang="scss" scoped>
.role-help {
  color: var(--el-text-color-regular);
  font-size: 13px;
  line-height: 1.75;
}

.role-help-intro {
  margin: 0 0 10px;
  color: var(--el-text-color-primary);
  font-weight: 500;
}

.role-help-list {
  margin: 0;
  padding-left: 18px;
}

.role-help-list li + li {
  margin-top: 6px;
}
</style>
