<script setup lang="ts">
/**
 * 表单弹层（右侧抽屉 / 居中弹窗）共用的页头、滚动表单区与底部操作区。
 *
 * 弹层本身由 `el-drawer` / `el-dialog`（或列表页的全局 ModalContainer）承载，
 * 这里只负责两者一致的内部节奏：分组路径 + 标题 + 说明、可关闭的页头、
 * 中间滚动区、底部不随内容滚走的操作条。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { Close } from '@element-plus/icons-vue';
import { formBreadcrumbText, useFormBreadcrumbs } from './useFormBreadcrumbs';

interface Props {
  /** 弹层标题，必填，用于 `<h2>` 与可访问性 */
  title: string;
  /** 标题下的补充说明 */
  subtitle?: string;
  /** 自定义分组路径，缺省时按当前菜单自动生成 */
  kicker?: string;
}

const props = withDefaults(defineProps<Props>(), {
  subtitle: undefined,
  kicker: undefined,
});

const emit = defineEmits<{
  close: [];
}>();

const { t } = useI18n();
const breadcrumbs = useFormBreadcrumbs();
const kickerText = computed(() => props.kicker ?? formBreadcrumbText(breadcrumbs.value));
</script>

<template>
  <div class="form-surface-shell">
    <header class="fss-head">
      <div class="fss-head-main">
        <div v-if="kickerText" class="fss-kicker">{{ kickerText }}</div>
        <h2 class="fss-title">{{ props.title }}</h2>
        <p v-if="props.subtitle" class="fss-subtitle">{{ props.subtitle }}</p>
      </div>
      <button
        type="button"
        class="fss-close"
        :aria-label="t('button.close')"
        :title="t('button.close')"
        @click="emit('close')"
      >
        <el-icon :size="16"><Close /></el-icon>
      </button>
    </header>
    <div class="fss-body">
      <slot />
    </div>
    <footer v-if="$slots.footer" class="fss-foot">
      <slot name="footer" />
    </footer>
  </div>
</template>

<style lang="scss" scoped>
.form-surface-shell {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  height: 100%;
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-primary);
}

.fss-head {
  display: flex;
  flex: none;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  padding: 20px 24px 14px;
}

.fss-head-main {
  min-width: 0;
}

.fss-kicker {
  margin-bottom: 5px;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.5;
  letter-spacing: 0.04em;
}

.fss-title {
  margin: 0 0 5px;
  color: var(--el-text-color-primary);
  font-size: 21px;
  font-weight: 650;
  line-height: 1.33;
  letter-spacing: -0.005em;
}

.fss-subtitle {
  max-width: 560px;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.65;
}

.fss-close {
  display: inline-flex;
  flex: none;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  padding: 0;
  color: var(--el-text-color-secondary);
  background: transparent;
  border: 0;
  border-radius: 8px;
  cursor: pointer;
  transition:
    background-color 0.15s ease,
    color 0.15s ease;

  &:hover,
  &:focus-visible {
    color: var(--el-text-color-primary);
    background: var(--el-fill-color-light);
  }
}

.fss-body {
  flex: 1 1 auto;
  min-height: 0;
  padding: 0 24px 10px;
  overflow-y: auto;
}

.fss-foot {
  display: flex;
  flex: none;
  align-items: center;
  min-height: 64px;
  padding: 0 24px;
  background: var(--el-bg-color-overlay);
  border-top: 1px solid var(--el-border-color-light);
}

@media (max-width: 760px) {
  .fss-head {
    padding: 16px 18px 12px;
  }

  .fss-body {
    padding: 0 18px 10px;
  }

  .fss-foot {
    padding: 0 18px;
  }
}
</style>

<style lang="scss">
/*
 * 宿主弹层（el-dialog / el-drawer）只保留白底与圆角，内部头部、底部由
 * `FormSurfaceShell` 统一渲染。类名由 openListFormDialog / CubeTableFormDialog
 * 挂到弹层根节点上；不修改全局 ModalContainer，避免影响 lov / 确认框等其它弹窗。
 */
.el-overlay:has(.cube-form-surface.el-drawer) {
  backdrop-filter: blur(2px);
  background-color: color-mix(in srgb, var(--el-mask-color) 76%, transparent);
}

.el-overlay:has(.cube-form-surface.el-dialog) {
  backdrop-filter: blur(4px);
}

.cube-form-surface.el-dialog {
  display: flex;
  flex-direction: column;
  max-width: calc(100vw - 48px);
  max-height: min(820px, calc(100dvh - 48px));
  margin: 0 auto;
  padding: 0;
  overflow: hidden;
  background: var(--el-bg-color-overlay);
  border: 1px solid var(--el-border-color);
  border-radius: 20px;
  box-shadow: var(--el-box-shadow-dark);
}

.cube-form-surface.el-dialog .el-dialog__header,
.cube-form-surface.el-dialog .el-dialog__footer {
  display: none;
}

.cube-form-surface.el-dialog .el-dialog__body {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  padding: 0;
  overflow: hidden;
  color: var(--el-text-color-primary);
}

.cube-form-surface.el-drawer {
  display: flex;
  flex-direction: column;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--el-box-shadow-dark);
}

.cube-form-surface.el-drawer .el-drawer__header,
.cube-form-surface.el-drawer .el-drawer__footer {
  display: none;
}

.cube-form-surface.el-drawer .el-drawer__body {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-height: 0;
  padding: 0;
  overflow: hidden;
}

/* 手机端两种打开方式都占满视口，单列滚动（字段列由 FormContent 的媒体查询收成一列）。 */
@media (max-width: 760px) {
  .cube-form-surface.el-dialog,
  .cube-form-surface.el-drawer {
    width: 100vw !important;
    max-width: 100vw;
    height: 100dvh;
    max-height: 100dvh;
    margin: 0;
    border-radius: 0;
  }
}
</style>
