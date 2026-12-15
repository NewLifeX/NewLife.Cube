<template>
  <aside
    class="console-sidebar"
    :class="{ 'is-collapsed': collapsed && !isMobile, 'is-mobile': isMobile, 'is-mobile-open': mobileOpen }"
    :aria-label="t('menu.navigation')"
  >
    <!-- 品牌区（顶栏同高）：由布局通过 #brand 注入 Logo + 名称 -->
    <div class="brand">
      <slot name="brand" />
    </div>

    <!-- 菜单搜索（展开态） -->
    <div v-show="!collapsed" class="side-search">
      <el-input
        v-model="menuQuery"
        :placeholder="t('menu.searchPlaceholder')"
        clearable
        :prefix-icon="Search"
      />
    </div>

    <!-- 菜单区 -->
    <div class="menu-scroll">
      <div v-for="group in filteredGroups" :key="group.id" class="menu-group">
        <!-- 一级：分组或顶级叶子 -->
        <div
          class="menu-item"
          :class="{
            'is-open': hasVisibleChildren(group) && isOpen(group),
            'is-active':
              !hasVisibleChildren(group) && isMenuActive(group, menuStore.activeMenu ?? undefined),
          }"
          :title="collapsed ? menuTitleOf(group) : ''"
          @click="handleGroupClick(group)"
        >
          <span class="mi-icon">
            <el-icon><component :is="resolveMenuIcon(group.icon, 'Folder')" /></el-icon>
          </span>
          <span class="mi-text">{{ menuTitleOf(group) }}</span>
          <el-icon v-if="hasVisibleChildren(group)" class="mi-arrow">
            <ArrowDown />
          </el-icon>
        </div>

        <!-- 二级（含三级） -->
        <div v-show="hasVisibleChildren(group) && isOpen(group)" class="submenu">
          <template v-for="child in visibleChildren(group)" :key="child.id">
            <!-- 三级分组：标题 + 叶子 -->
            <template v-if="visibleChildren(child).length">
              <div class="subgroup-title">{{ menuTitleOf(child) }}</div>
              <div
                v-for="leaf in visibleChildren(child)"
                :key="leaf.id"
                class="menu-item is-third"
                :class="{ 'is-active': isMenuActive(leaf, menuStore.activeMenu ?? undefined) }"
                :title="collapsed ? menuTitleOf(leaf) : ''"
                @click.stop="selectLeaf(leaf)"
              >
                <span class="mi-icon">
                  <el-icon><component :is="resolveMenuIcon(leaf.icon, 'Document')" /></el-icon>
                </span>
                <span class="mi-text">{{ menuTitleOf(leaf) }}</span>
              </div>
            </template>

            <!-- 二级叶子 -->
            <div
              v-else
              class="menu-item"
              :class="{ 'is-active': isMenuActive(child, menuStore.activeMenu ?? undefined) }"
              :title="collapsed ? menuTitleOf(child) : ''"
              @click.stop="selectLeaf(child)"
            >
              <span class="mi-icon">
                <el-icon><component :is="resolveMenuIcon(child.icon, 'Document')" /></el-icon>
              </span>
              <span class="mi-text">{{ menuTitleOf(child) }}</span>
            </div>
          </template>
        </div>
      </div>

      <div v-if="!filteredGroups.length" class="menu-empty">{{ t('layout.menuEmpty') }}</div>
    </div>

    <!-- 底部折叠按钮 -->
    <div class="sidebar-foot">
      <button
        class="side-collapse-btn"
        type="button"
        :title="collapsed ? t('topBar.expandMenu') : t('topBar.collapseMenu')"
        @click="$emit('toggle')"
      >
        <el-icon :size="14">
          <Expand v-if="collapsed" />
          <Fold v-else />
        </el-icon>
      </button>
    </div>
  </aside>
</template>

<script setup lang="ts">
/**
 * 控制台侧栏（145px / 折叠 52px）
 *
 * 渲染壳由本布局自持，菜单数据与路由跳转复用框架的
 * useMenuStore / openMenuTab / menuHelpers，避免出现第二套菜单数据源。
 * 过滤、图标解析、激活判断等纯计算都在 ../console.logic.ts。
 */
import { computed, reactive, ref, watch } from 'vue';
import { ArrowDown, Expand, Fold, Search } from '@element-plus/icons-vue';
import { useI18n } from 'vue-i18n';
import { useMenuStore, type TreeMenuItem } from '@newlifex/cube-vue/core/stores/menu';
import { openMenuTab } from '@newlifex/cube-vue/core/utils/menuTab';
import { renderMenuTitle } from '@newlifex/cube-vue/core/utils/menuHelpers';
import {
  filterMenuGroups,
  filterVisibleMenus,
  hasVisibleChildren,
  isMenuActive,
  isUnderGroup,
  menuTitleOf,
  resolveMenuIcon,
  visibleChildren,
} from './console.logic';

defineOptions({ name: 'ConsoleSidebar' });
defineProps<{ collapsed?: boolean; isMobile?: boolean; mobileOpen?: boolean }>();
defineEmits<{ (e: 'toggle'): void }>();

const { t } = useI18n();
const menuStore = useMenuStore();
const menuQuery = ref('');
/** 分组展开状态（未记录时按当前激活项自动展开） */
const openMap = reactive<Record<string, boolean>>({});
const menuGroups = computed(() => filterVisibleMenus(menuStore.treeMenus ?? []));
const filteredGroups = computed(() => filterMenuGroups(menuGroups.value, menuQuery.value));

/** 分组是否展开：搜索时全部展开，否则用 openMap，未记录时跟随激活项 */
function isOpen(group: TreeMenuItem): boolean {
  if (menuQuery.value.trim()) return true;
  if (openMap[group.id] !== undefined) return openMap[group.id];
  return isUnderGroup(group, menuStore.activeMenu ?? undefined);
}

/** 点击一级项：有子项则展开/收起，叶子直接跳转 */
function handleGroupClick(group: TreeMenuItem) {
  if (hasVisibleChildren(group)) {
    openMap[group.id] = !isOpen(group);
    return;
  }
  selectLeaf(group);
}

/** 打开菜单页签并记录激活态（复用框架的路由逻辑） */
function selectLeaf(menu: TreeMenuItem) {
  openMenuTab({ url: menu.path, title: renderMenuTitle(menu) });
  menuStore.setActiveMenu(menu);
}

/** 激活项变化时，自动展开其所属分组 */
watch(
  () => menuStore.activeMenu?.id,
  () => {
    const current = menuStore.activeMenu;
    if (!current) return;
    for (const group of menuGroups.value) {
      if (group.id === current.id || isUnderGroup(group, current)) openMap[group.id] = true;
    }
  },
  { immediate: true },
);
</script>

<style scoped lang="scss">
.console-sidebar {
  display: flex;
  flex-direction: column;
  width: var(--cube-layout-sidebar-width);
  flex: 0 0 var(--cube-layout-sidebar-width);
  background: var(--cube-layout-sidebar-bg);
  border-right: 1px solid var(--cube-layout-sidebar-border-color);
  position: relative;
  z-index: 2;
  overflow: hidden;
  transition:
    width var(--el-transition-duration) var(--el-transition-function-ease-in-out-bezier),
    flex-basis var(--el-transition-duration) var(--el-transition-function-ease-in-out-bezier);

  &.is-collapsed {
    width: var(--cube-layout-sidebar-collapsed-width);
    flex-basis: var(--cube-layout-sidebar-collapsed-width);
  }
}

/* ── 品牌区 ── */
.brand {
  display: flex;
  align-items: center;
  gap: 7px;
  height: var(--cube-layout-nav-height);
  flex: 0 0 var(--cube-layout-nav-height);
  padding: 0 10px;
  overflow: hidden;
  white-space: nowrap;
}

.is-collapsed .brand {
  padding: 0;
  justify-content: center;
}

/* ── 菜单搜索 ── */
.side-search {
  flex: 0 0 auto;
  padding: 0 8px 6px;

  /* 高度取默认控件高；本布局用真实 border 替代 EP 的 inset 描边，
     必须显式 border-box，否则 28 + 2×1px 会比同级按钮高 2px。 */
  :deep(.el-input__wrapper) {
    box-sizing: border-box;
    height: var(--el-component-size);
    padding: 0 6px;
    background: var(--el-bg-color-page);
    border: 1px solid var(--el-border-color);
    border-radius: var(--el-border-radius-base);
    box-shadow: none;
  }

  :deep(.el-input__inner) {
    font-size: var(--el-font-size-base);
  }

  :deep(.el-input__prefix) {
    color: var(--el-text-color-secondary);
  }
}

/* ── 菜单区 ── */
.menu-scroll {
  flex: 1 1 auto;
  min-height: 0;
  padding: 0 0 8px;
  overflow-x: hidden;
  overflow-y: auto;

  &::-webkit-scrollbar {
    width: 4px;
  }
}

.menu-group {
  margin: 0;
}

.menu-item {
  position: relative;
  display: flex;
  align-items: center;
  gap: 7px;
  height: var(--el-menu-item-height);
  padding: 0 8px 0 10px;
  color: var(--cube-layout-menu-item-color);
  font-size: var(--el-font-size-base);
  cursor: pointer;
  user-select: none;
  white-space: nowrap;
  transition:
    background var(--el-transition-duration-fast),
    color var(--el-transition-duration-fast);

  &:hover {
    background: var(--cube-layout-menu-item-hover-bg);
    color: var(--el-text-color-primary);
  }

  &.is-open {
    color: var(--el-text-color-primary);

    > .mi-icon {
      color: var(--cube-layout-menu-icon-active-color);
    }

    > .mi-arrow {
      transform: rotate(180deg);
      color: var(--cube-layout-menu-arrow-color);
    }
  }

  &.is-active {
    background: var(--cube-layout-menu-item-active-bg);
    color: var(--cube-layout-menu-item-active-color);
    font-weight: 500;

    /* 左侧 3px 主色竖条 */
    &::before {
      content: '';
      position: absolute;
      left: 0;
      top: 0;
      width: 3px;
      height: 100%;
      background: var(--cube-layout-menu-item-active-border-color);
      border-radius: 0 2px 2px 0;
    }

    .mi-icon {
      color: var(--cube-layout-menu-icon-active-color);
    }
  }
}

.mi-icon {
  width: 14px;
  height: 14px;
  flex: 0 0 14px;
  display: grid;
  place-items: center;
  color: var(--cube-layout-menu-icon-color);
  font-size: 13px;
}

.mi-text {
  flex: 1 1 auto;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mi-arrow {
  flex: 0 0 auto;
  font-size: 10px;
  color: var(--cube-layout-menu-arrow-color);
  transition: transform var(--el-transition-duration)
    var(--el-transition-function-ease-in-out-bezier);
}

/* ── 二级 / 三级 ── */
.submenu {
  overflow: hidden;

  .menu-item {
    height: var(--el-menu-sub-item-height);
    padding-left: 28px;
    color: var(--cube-layout-menu-item-color);
  }

  /* 二级/三级里的激活项要拿回主色：上面的 .submenu .menu-item 与
     .menu-item.is-active 同为 (0,2,0)，靠顺序会盖掉激活色，这里显式覆盖 */
  .menu-item.is-active {
    color: var(--cube-layout-menu-item-active-color);
    background: var(--cube-layout-menu-item-active-bg);
  }

  .menu-item .mi-icon {
    width: 13px;
    flex: 0 0 13px;
    font-size: 12px;
  }

  .menu-item.is-third {
    padding-left: 41px;
    height: var(--el-component-size);
  }
}

.subgroup-title {
  padding: 6px 10px 2px 28px;
  font-size: var(--el-font-size-extra-small);
  color: var(--el-text-color-placeholder);
  letter-spacing: 0.5px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.menu-empty {
  padding: 12px 10px;
  color: var(--el-text-color-placeholder);
  font-size: var(--el-font-size-extra-small);
}

/* ── 折叠态：只留图标并居中 ── */
.is-collapsed {
  .menu-item {
    padding: 0;
    justify-content: center;
  }

  .menu-item .mi-text,
  .menu-item .mi-arrow {
    display: none;
  }

  .submenu .menu-item {
    padding: 0;
    justify-content: center;
  }

  .subgroup-title {
    display: none;
  }

  .menu-item.is-active::before {
    width: 2px;
  }
}

/* ── 底部折叠 ── */
.sidebar-foot {
  flex: 0 0 auto;
  border-top: 1px solid var(--cube-layout-sidebar-border-color);
}

.side-collapse-btn {
  display: grid;
  place-items: center;
  width: 100%;
  height: calc(var(--el-component-size) + 4px);
  padding: 1px 6px;
  background: transparent;
  border: 0;
  cursor: pointer;
  color: var(--el-text-color-secondary);
  font-size: 14px;
  transition:
    color var(--el-transition-duration-fast),
    background var(--el-transition-duration-fast);

  &:hover {
    color: var(--el-color-primary);
    background: var(--el-fill-color-light);
  }
}

@media (max-width: 768px) {
  .console-sidebar {
    position: fixed;
    inset: 0 auto 0 0;
    width: 240px;
    flex-basis: 240px;
    z-index: 99;
    transform: translateX(-100%);
    box-shadow: var(--el-box-shadow);
  }

  .console-sidebar.is-mobile-open {
    transform: translateX(0);
  }

  .console-sidebar.is-mobile .brand {
    justify-content: flex-start;
    padding: 0 10px;
  }
}
</style>
