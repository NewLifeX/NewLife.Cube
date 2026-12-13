<script setup lang="ts">
import { computed } from 'vue';
import { storeToRefs } from 'pinia';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';
import { filterVisibleMenuTree } from '@newlifex/cube-vue/core/utils/menuHelpers';
import SideMenuItem from './SideMenuItem.vue';

const props = withDefaults(defineProps<{ defaultExpandedId?: string | null }>(), {
  defaultExpandedId: null,
});

const menuStore = useMenuStore();
const { treeMenus, activeMenu } = storeToRefs(menuStore);

/**
 * 最前面第一组菜单（按菜单树展示顺序取第一个可见分组）。
 * 首页不属于任何菜单节点，没有激活链路可跟随，故由父布局下发「默认展开第一组」，对齐 ACE。
 */
const firstGroupId = computed(() => {
  const group = filterVisibleMenuTree(treeMenus.value ?? []).find((m) => (m.children?.length ?? 0) > 0);
  return group ? String(group.id) : null;
});

/** 分组默认展开状态：仅首页下发的分组默认为展开，用户手动折叠/展开后由子项自身状态接管 */
function expandedFor(id: string): boolean {
  return props.defaultExpandedId != null && id === firstGroupId.value;
}
</script>

<template>
  <nav class="sider-nav">
    <div class="sider-nav-inner">
      <SideMenuItem
        v-for="menu in filterVisibleMenuTree(treeMenus ?? [])"
        :key="menu.id"
        :menu="menu"
        :depth="0"
        :activeMenu="activeMenu"
        :default-expanded="expandedFor(String(menu.id))"
      />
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
</style>