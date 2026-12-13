<script setup lang="ts">
import { ref, computed, watch } from 'vue';
import type { Component } from 'vue';
import { type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { isChildMenu, renderMenuTitle, hasChildren } from '@newlifex/cube-vue/core/utils/menuHelpers';
import { openMenuTab } from '@newlifex/cube-vue/core/utils/menuTab';
import { resolveMenuIcon } from '@newlifex/cube-vue/core/utils/menuIcon';
import { useMenuStore } from '@newlifex/cube-vue/core/stores/menu';

const props = withDefaults(
  defineProps<{
    menu: TreeMenuItem;
    depth?: number;
    activeMenu?: TreeMenuItem;
    /** 是否默认展开（首页默认展开最前面第一组，对齐 ACE） */
    defaultExpanded?: boolean;
  }>(),
  { depth: 0, defaultExpanded: false },
);

/** 组图标：无图标或 fa- 字体图标时用文件夹图标兜底，保证一级菜单视觉一致 */
function groupIcon(menu: TreeMenuItem): Component | null {
  return resolveMenuIcon(menu.icon) ?? resolveMenuIcon('FolderOpened');
}

/** 叶子图标：同样兜底，避免部分菜单缺图标时文字左移 */
function leafIcon(menu: TreeMenuItem): Component | null {
  return resolveMenuIcon(menu.icon) ?? resolveMenuIcon('Document');
}

const menuStore = useMenuStore();
const isExpanded = ref(props.defaultExpanded);

const hasChildrenMenu = computed(() => hasChildren(props.menu));

const isActive = computed(
  () => !hasChildrenMenu.value && isChildMenu(props.activeMenu, props.menu),
);

const isAncestorOfActive = computed(() => {
  if (!props.activeMenu || !hasChildrenMenu.value) return false;
  let current: TreeMenuItem | undefined = props.activeMenu.parentMenu;
  while (current) {
    if (current.id === props.menu.id) return true;
    current = current.parentMenu;
  }
  return false;
});

// 自动展开 activeMenu 的祖先链路（首页默认展开见 defaultExpanded）
watch(
  () => props.activeMenu,
  (newActive) => {
    if (newActive && hasChildrenMenu.value) {
      let current: TreeMenuItem | undefined = newActive.parentMenu;
      while (current) {
        if (current.id === props.menu.id) {
          isExpanded.value = true;
          return;
        }
        current = current.parentMenu;
      }
    }
  },
  { immediate: true },
);

const handleClick = () => {
  if (hasChildrenMenu.value) {
    isExpanded.value = !isExpanded.value;
  } else {
    openMenuTab({ url: props.menu.path, title: props.menu.name, newWindow: props.menu.newWindow });
    menuStore.setActiveMenu(props.menu);
  }
};
</script>

<template>
  <div class="side-menu-item">
    <!-- 菜单行 -->
    <div
      :class="[
        'menu-row',
        {
          'menu-row--group': hasChildrenMenu && depth === 0,
          'menu-row--active': isActive,
          'menu-row--ancestor': isAncestorOfActive && isExpanded,
        },
      ]"
      :style="{ paddingLeft: `${depth * 16 + 16}px` }"
      @click="handleClick"
    >
      <!-- 展开箭头 -->
      <span
        v-if="hasChildrenMenu"
        class="menu-row-arrow"
        :class="{ 'menu-row-arrow--expanded': isExpanded }"
      >
        <svg width="12" height="12" viewBox="0 0 12 12" fill="none" class="arrow-svg">
          <path
            d="M4.5 2.5L8 6L4.5 9.5"
            stroke="currentColor"
            stroke-width="1.5"
            stroke-linecap="round"
            stroke-linejoin="round"
          />
        </svg>
      </span>
      <span v-else class="menu-row-arrow-placeholder" />

      <!-- 图标：一级用文件夹兜底，叶子用文档兜底 -->
      <span v-if="depth === 0" class="menu-row-icon">
        <el-icon :size="17"><component :is="groupIcon(menu)" /></el-icon>
      </span>
      <span v-else class="menu-row-icon">
        <el-icon :size="15"><component :is="leafIcon(menu)" /></el-icon>
      </span>

      <!-- 标题 -->
      <span class="menu-row-title">{{ renderMenuTitle(menu) }}</span>

      <!-- 子菜单计数 -->
      <span v-if="hasChildrenMenu" class="menu-row-badge">
        {{ menu.children?.length }}
      </span>
    </div>

    <!-- 子菜单容器 -->
    <div
      v-if="hasChildrenMenu"
      class="menu-children"
      :class="{ 'menu-children--expanded': isExpanded }"
    >
      <div class="menu-children-inner">
        <SideMenuItem
          v-for="child in menu.children"
          :key="child.id"
          :menu="child"
          :depth="depth + 1"
          :activeMenu="activeMenu"
        />
      </div>
    </div>
  </div>
</template>

<style lang="scss" scoped>
/* ACE 风格侧栏：一级为大标题行，二级为圆角子项 */
.menu-row {
  display: flex;
  align-items: center;
  gap: 8px;
  height: 40px;
  padding-right: 12px;
  cursor: pointer;
  user-select: none;
  position: relative;
  border-radius: 0 8px 8px 0;
  margin: 1px 10px 1px 0;
  transition:
    background-color 0.16s ease,
    color 0.16s ease;

  &::before {
    content: '';
    position: absolute;
    left: 0;
    top: 50%;
    width: 3px;
    height: 0;
    transform: translateY(-50%);
    background: linear-gradient(180deg, var(--el-color-primary) 0%, var(--el-color-primary-dark-2) 100%);
    border-radius: 0 3px 3px 0;
    transition: height 0.22s cubic-bezier(0.4, 0, 0.2, 1);
  }

  &--group {
    height: 42px;
    margin-top: 8px;
    font-weight: 600;

    &:first-child {
      margin-top: 2px;
    }
  }

  &:hover {
    background: var(--el-color-primary-light-9);

    .menu-row-title {
      color: var(--el-color-primary);
    }
    .menu-row-icon {
      color: var(--el-color-primary);
    }
  }

  /* 叶子激活态 */
  &--active {
    background: linear-gradient(90deg, var(--el-color-primary-light-9) 0%, color-mix(in srgb, var(--el-color-primary-light-9) 35%, transparent) 100%);
    font-weight: 600;

    &::before {
      height: 22px;
    }

    .menu-row-title,
    .menu-row-icon,
    .menu-row-arrow {
      color: var(--el-color-primary);
    }
  }

  /* 展开的祖先分组 */
  &--ancestor {
    background: color-mix(in srgb, var(--el-color-primary-light-9) 55%, transparent);

    .menu-row-title {
      color: var(--el-color-primary);
    }
    .menu-row-icon {
      color: var(--el-color-primary);
    }
  }
}

.menu-row-arrow {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 16px;
  height: 16px;
  margin-left: 2px;
  color: var(--el-text-color-placeholder);
  transition:
    transform 0.22s cubic-bezier(0.4, 0, 0.2, 1),
    color 0.16s ease;
  flex-shrink: 0;

  &--expanded {
    transform: rotate(90deg);
  }

  .arrow-svg {
    display: block;
  }
}

.menu-row-arrow-placeholder {
  width: 16px;
  height: 16px;
  margin-left: 2px;
  flex-shrink: 0;
}

.menu-row-icon {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 20px;
  height: 20px;
  color: var(--el-text-color-secondary);
  flex-shrink: 0;
  transition: color 0.16s ease;
}

.menu-row-title {
  flex: 1;
  min-width: 0;
  font-size: 14px;
  color: var(--el-text-color-regular);
  line-height: 1.45;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  transition: color 0.16s ease;
}

.menu-row--group .menu-row-title {
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.06em;
  color: var(--el-text-color-secondary);
}

.menu-row--group:hover .menu-row-title,
.menu-row--ancestor .menu-row-title {
  color: var(--el-color-primary);
}

.menu-row-badge {
  font-size: 11px;
  font-weight: 500;
  color: var(--el-text-color-placeholder);
  background: var(--el-fill-color-lighter);
  padding: 1px 7px;
  border-radius: 10px;
  margin-left: 6px;
  flex-shrink: 0;
  transition:
    background 0.16s ease,
    color 0.16s ease;
}

/* 子菜单：二级用左侧引导线，层级更清楚 */
.menu-children {
  display: grid;
  grid-template-rows: 0fr;
  transition: grid-template-rows 0.28s cubic-bezier(0.4, 0, 0.2, 1);

  &--expanded {
    grid-template-rows: 1fr;
  }
}

.menu-children-inner {
  overflow: hidden;
  position: relative;

  &::before {
    content: '';
    position: absolute;
    left: 25px;
    top: 0;
    bottom: 4px;
    width: 1px;
    background: var(--el-border-color-lighter);
  }
}
</style>
