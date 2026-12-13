<script setup lang="ts">
import { computed } from 'vue';
import { storeToRefs } from 'pinia';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { filterVisibleMenuTree, isHomePath } from '@newlifex/cube-vue/core/utils/menuHelpers';
import SideMenuItem from './SideMenuItem.vue';

const props = withDefaults(defineProps<{ defaultExpandedId?: string | null }>(), {
  defaultExpandedId: null,
});

const menuStore = useMenuStore();
const { treeMenus, activeMenu } = storeToRefs(menuStore);

/** 可见的顶层菜单树，侧栏按此顺序全量展示 */
const rootMenus = computed(() => filterVisibleMenuTree(treeMenus.value ?? []));

/** 最前面第一组菜单（按菜单树展示顺序取第一个可见分组） */
const firstGroupId = computed(() => {
  const group = rootMenus.value.find((m) => (m.children?.length ?? 0) > 0);
  return group ? String(group.id) : null;
});

/** 分组默认展开状态：仅首页下发的分组默认为展开，用户手动折叠/展开后由子项自身状态接管 */
function expandedFor(id: string): boolean {
  return props.defaultExpandedId != null && id === firstGroupId.value;
}

/**
 * 首页（工作台）是独立页面，不在菜单树中，激活态会落到同名的叶子菜单上。
 * 此时把第一个非空分组视作当前分组：显示分组标题，便于理解「系统管理 › 工作台」的层级。
 */
const isHomeGroup = (menu: (typeof rootMenus.value)[number]): boolean => {
  const home = activeMenu.value;
  if (!home || !isHomePath(home.path)) return false;
  if (home.parentMenu || home.children?.length) return false;
  const first = rootMenus.value.find((m) => (m.children?.length ?? 0) > 0);
  return !!first && first.id === menu.id;
};
</script>

<template>
  <nav class="sider-nav">
    <div class="sider-nav-inner">
      <template v-for="menu in rootMenus" :key="menu.id">
        <div v-if="isHomeGroup(menu)" class="sider-group-head">{{ menu.title || menu.name }}</div>
        <SideMenuItem
          :menu="menu"
          :depth="0"
          :activeMenu="activeMenu"
          :default-expanded="expandedFor(String(menu.id))"
        />
      </template>
    </div>
  </nav>
</template>
<style lang="scss" scoped>
.sider-nav {
  flex: 1;
  min-height: 0;
  overflow-y: auto;
  overflow-x: hidden;
  padding: 6px 0 10px;

  scrollbar-width: thin;
  scrollbar-color: var(--el-border-color) transparent;

  &::-webkit-scrollbar {
    width: 4px;
  }
  &::-webkit-scrollbar-track {
    background: transparent;
  }
  &::-webkit-scrollbar-thumb {
    background: var(--el-border-color);
    border-radius: 4px;

    &:hover {
      background: var(--el-border-color-dark, var(--el-border-color));
    }
  }
}

/* 首页（工作台）不在菜单树中，用当前分组标题承接「系统管理」这样的层级指示 */
.sider-group-head {
  padding: 10px 16px 6px;
  font-size: 12px;
  font-weight: 600;
  color: var(--el-text-color-primary);
  letter-spacing: 0.02em;
  border-bottom: 1px solid var(--el-border-color-lighter);
}
</style>
