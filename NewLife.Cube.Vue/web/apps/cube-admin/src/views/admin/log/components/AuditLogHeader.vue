<script setup lang="ts">
/**
 * 审计日志页的读屏标题。
 *
 * 可见页面身份由侧栏、面包屑与页签承担，本页不再渲染大标题页头；
 * 只保留一个视觉隐藏的 h1，供读屏器识别页面主题。
 */
import { useI18n } from 'vue-i18n';
import { installAuditLogMessages } from '../auditLog.messages';

defineOptions({ name: 'AuditLogHeader' });

installAuditLogMessages();

const { t } = useI18n();
</script>

<template>
  <header class="audit-header" data-testid="audit-header">
    <h1 class="audit-header__sr">{{ t('auditLog.title') }}</h1>
  </header>
</template>

<style scoped lang="scss">
.audit-header {
  position: absolute;
  width: 1px;
  height: 1px;
  margin: -1px;
  padding: 0;
  overflow: hidden;
  clip: rect(0 0 0 0);
  clip-path: inset(50%);
  white-space: nowrap;
  border: 0;
}

.audit-header__sr {
  margin: 0;
  font: inherit;
}
</style>
