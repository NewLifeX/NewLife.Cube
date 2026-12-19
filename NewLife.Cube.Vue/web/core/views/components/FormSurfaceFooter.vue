<script setup lang="ts">
/**
 * 表单弹层底部操作条：左侧必填图例 / 页面自定义扩展位，右侧取消与保存。
 * 查看（只读）模式只保留下关闭按钮。
 */
import { useI18n } from 'vue-i18n';

interface Props {
  /** 保存中：禁用按钮并显示加载态，避免重复提交 */
  loading?: boolean;
  /** 只读查看模式：只显示关闭按钮 */
  readonly?: boolean;
  /** 是否展示「* 为必填字段」图例 */
  showRequiredHint?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  loading: false,
  readonly: false,
  showRequiredHint: true,
});

const emit = defineEmits<{
  submit: [];
  cancel: [];
}>();

const { t } = useI18n();
</script>

<template>
  <div class="form-surface-footer">
    <div class="fsf-info">
      <span v-if="!props.readonly && props.showRequiredHint" class="fsf-hint">
        * {{ t('form.requiredMark') }}
      </span>
      <slot name="extra" />
    </div>
    <div class="fsf-actions">
      <el-button v-if="props.readonly" :disabled="props.loading" @click="emit('cancel')">
        {{ t('button.close') }}
      </el-button>
      <template v-else>
        <el-button :disabled="props.loading" @click="emit('cancel')">
          {{ t('button.cancel') }}
        </el-button>
        <el-button type="primary" :loading="props.loading" @click="emit('submit')">
          {{ t('button.save') }}
        </el-button>
      </template>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.form-surface-footer {
  display: flex;
  flex: 1 1 auto;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
  width: 100%;
  min-height: 64px;
  padding: 10px 0;
  box-sizing: border-box;
}

.fsf-info {
  display: flex;
  flex: 1 1 auto;
  align-items: center;
  gap: 12px;
  min-width: 0;
}

.fsf-hint {
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  line-height: 1.5;
}

.fsf-actions {
  display: flex;
  flex: none;
  align-items: center;
  gap: 8px;
}

.fsf-actions :deep(.el-button) {
  min-width: 72px;
  margin-left: 0;
}
</style>
