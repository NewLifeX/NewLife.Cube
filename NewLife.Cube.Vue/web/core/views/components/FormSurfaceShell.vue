<script setup lang="ts">
/**
 * 表单弹层（右侧抽屉 / 居中弹窗）共用的页头、滚动表单区与底部操作区。
 *
 * 弹层本身由 `el-drawer` / `el-dialog`（或列表页的全局 ModalContainer）承载，
 * 这里只负责两者一致的内部节奏：标题 + 一句操作提示、可关闭的页头、
 * 中间滚动区、底部不随内容滚走的操作条。
 *
 * 弹层里不再展示面包屑：遮罩已经隔离了列表上下文，眉题既不可导航，
 * 也和当前动作标题竞争层级。标题与提示在桌面同排、提示靠右，窄屏下移到下一行。
 */
import { useI18n } from 'vue-i18n';
import { Close } from '@element-plus/icons-vue';

interface Props {
  /** 弹层标题，必填，用于 `<h2>` 与可访问性 */
  title: string;
  /** 标题右侧的一句操作提示；窄屏自动换到标题下方 */
  subtitle?: string;
}

const props = withDefaults(defineProps<Props>(), {
  subtitle: undefined,
});

const emit = defineEmits<{
  close: [];
}>();

const { t } = useI18n();
</script>

<template>
  <div class="form-surface-shell">
    <header class="fss-head">
      <div class="fss-head-main">
        <h2 class="fss-title">{{ props.title }}</h2>
        <p v-if="props.subtitle" class="fss-subtitle" :title="props.subtitle">
          {{ props.subtitle }}
        </p>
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
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 16px 24px 14px;
}

.fss-head-main {
  display: flex;
  flex: 1 1 auto;
  align-items: center;
  gap: 14px;
  min-width: 0;
}

.fss-title {
  flex: none;
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 21px;
  font-weight: 650;
  line-height: 1.33;
  letter-spacing: -0.005em;
}

.fss-subtitle {
  flex: 0 1 auto;
  min-width: 0;
  margin: 0 0 0 auto;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.65;
  text-align: right;
  text-overflow: ellipsis;
  white-space: nowrap;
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
    align-items: flex-start;
    padding: 16px 18px 12px;
  }

  .fss-head-main {
    flex-wrap: wrap;
    align-items: baseline;
    row-gap: 2px;
  }

  .fss-subtitle {
    display: -webkit-box;
    flex: 1 0 100%;
    order: 3;
    margin: 2px 0 0;
    overflow: hidden;
    text-align: left;
    white-space: normal;
    -webkit-box-orient: vertical;
    -webkit-line-clamp: 2;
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
.cube-form-surface.el-dialog {
  display: flex;
  flex-direction: column;
  max-width: calc(100vw - 32px);
  max-height: calc(100vh - 48px);
  margin: 0 auto;
  padding: 0;
  overflow: hidden;
  background: var(--el-bg-color-overlay);
  border-radius: 12px;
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
