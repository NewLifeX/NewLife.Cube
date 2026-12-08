<script setup lang="ts">
import { computed } from 'vue';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';

interface Props {
  title?: string;
  subtitle?: string;
}

const props = defineProps<Props>();
const menuStore = useMenuStore();

const pageTitle = computed(() => {
  if (props.title) return props.title;
  const active = menuStore.activeMenu;
  return (active && renderMenuTitle(active)) || '';
});

// 右侧菜单描述：优先取传入 subtitle，否则取当前菜单的本地化描述（后端按当前语言下发 remark）
const pageRemark = computed(() => props.subtitle ?? menuStore.activeMenu?.remark ?? '');
</script>

<template>
  <div class="list-page-header">
    <div class="lph-left">
      <h1 class="lph-title">{{ pageTitle }}</h1>
      <p v-if="subtitle" class="lph-subtitle">{{ subtitle }}</p>
    </div>
    <div v-if="pageRemark" class="lph-right">
      <span class="lph-remark" :title="pageRemark">{{ pageRemark }}</span>
    </div>
  </div>
</template>

<style lang="scss" scoped>
/**
 * - 大标题使用无衬线字体，负字间距
 * - 副标题使用浅色调
 * - 右侧菜单描述：超长省略号，hover 完整提示
 */
.list-page-header {
  padding: 0 0 8px;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
}

.lph-left {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.lph-right {
  flex: 0 1 auto;
  min-width: 0;
  max-width: 60%;
  padding-top: 6px;
}

.lph-title {
  font-family: var(--el-font-family);
  font-size: 24px;
  font-weight: 600;
  color: var(--el-text-color-primary);
  letter-spacing: -0.02em;
  margin: 0;
  line-height: 1.3;
}

.lph-subtitle {
  font-family: var(--el-font-family);
  font-size: 13px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
  margin: 0;
  line-height: 1.4;
}

.lph-remark {
  display: block;
  font-family: var(--el-font-family);
  font-size: 13px;
  font-weight: 400;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  line-height: 1.4;
}
</style>
