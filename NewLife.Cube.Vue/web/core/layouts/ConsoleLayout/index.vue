<template>
  <!--
    官方全局配置：size 只取 EP 原生三档 small / default / large，
    由 useDensity 把「紧凑 / 适中 / 宽松」映射过去。
    ConfigProvider 不产生额外 DOM，用 provide/inject 下发，不影响布局。
  -->
  <el-config-provider :size="elSize">
    <div class="console-layout" :class="{ 'is-collapsed': collapsed }">
      <!-- 侧栏（145px / 折叠 52px）：菜单数据与路由复用 Cube -->
      <div
        v-if="isMobile && mobileOpen"
        class="console-mobile-mask"
        @click="mobileOpen = false"
      ></div>
      <ConsoleSidebar
        :collapsed="collapsed"
        :is-mobile="isMobile"
        :mobile-open="mobileOpen"
        @toggle="toggleCollapsed"
      >
        <template #brand>
          <!-- 品牌标识由框架的 LogoBrand 提供（站点 logo + 名称，随语言切换） -->
          <LogoBrand :collapsed="collapsed" :logo-height="20" />
        </template>
      </ConsoleSidebar>

      <!-- 主区 -->
      <main class="console-main">
        <!-- 固定头部：顶栏 36px + 页签 32px（不随内容滚动） -->
        <div class="console-header">
          <ConsoleTopbar :is-mobile="isMobile" @toggle-mobile="toggleMobile" />
          <ConsoleTabbar />
        </div>

        <!-- 页面内容宿主（页内浮层以它为定位基准）+ 内层滚动视口 -->
        <div id="tab-content-host" class="console-content">
          <div class="console-content-scroll">
            <slot></slot>
          </div>
        </div>
      </main>
    </div>
  </el-config-provider>
</template>

<script setup lang="ts">
/**
 * ConsoleLayout — 高密度控制台布局
 *
 * 由 SmartMES 的紧凑布局迁移而来，命名的依据是它的使用场景：
 * 这是给长时间盯屏的产线 / 计划 / 质量人员用的「控制台」，
 * 窄侧栏、扁平页签、可切三档密度，把纵向空间尽量留给表格与看板。
 *
 * 规格：侧栏 145px（折叠 52px）、顶栏 36px、页签 32px、内容区留白 10 / 12；
 * 正文 12px、控件 28px、表格行 36px（三档直接重算官方与 Cube 契约变量）。
 *
 * 与其它布局的关系：
 *   - 同一套框架契约（#tabs 插槽按需使用，本布局自渲染页签栏）；
 *   - 菜单 / 路由 / 页签数据层全部复用 Cube（useMenuStore、openMenuTab、useTabsStore）；
 *   - 尺寸 token 挂在 `html.console-layout-active`，进入加 class、离开移除，互不污染；
 *   - 品牌色与语义色不在此覆盖，统一交给 Cube 主题系统（core/themes）。
 */
import LogoBrand from '@newlifex/cube-vue/core/components/LogoBrand.vue';
import ConsoleSidebar from './ConsoleSidebar.vue';
import ConsoleTopbar from './ConsoleTopbar.vue';
import ConsoleTabbar from './ConsoleTabbar.vue';
import { useConsoleShell } from './composables/useConsoleShell';

defineOptions({ name: 'ConsoleLayout' });

const { elSize, collapsed, isMobile, mobileOpen, toggleCollapsed, toggleMobile } = useConsoleShell();
</script>

<style>
/* 全局 token（非 scoped）：仅在 html.console-layout-active 作用域内生效。
   官方写死尺寸（按钮高 / 表格行高 / 表单项行距）的读取规则在 Cube 的
   cube-density.css，这里只负责给 Cube 契约变量赋值。 */
@import './styles/tokens.css';
</style>

<style scoped lang="scss">
.console-layout {
  display: flex;
  height: 100vh;
  min-width: 1024px;
  overflow: hidden;
  background: var(--cube-layout-content-bg);
  color: var(--el-text-color-primary);
  font-family: var(--el-font-family);
  font-size: var(--el-font-size-base);
}

.console-main {
  flex: 1 1 auto;
  min-width: 0;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.console-header {
  flex-shrink: 0;
}

/* 内容宿主：自身不滚动，作为页内浮层的定位基准与裁切边界 */
.console-content {
  position: relative;
  display: flex;
  flex-direction: column;
  flex: 1 1 auto;
  min-height: 0;
  overflow: hidden;
  background: var(--cube-layout-content-bg);
}

/* 滚动视口：内边距与块间距取自三档密度（紧凑 10/12 + gap 10） */
.console-content-scroll {
  flex: 1 1 auto;
  min-height: 0;
  display: flex;
  flex-direction: column;
  gap: calc(var(--el-component-size) / 2 - 4px);
  padding: var(--cube-layout-content-padding);
  box-sizing: border-box;
  overflow-y: auto;
}

.console-mobile-mask {
  display: none;
}

@media (max-width: 768px) {
  .console-layout {
    min-width: 0;
  }

  .console-mobile-mask {
    display: block;
    position: fixed;
    inset: 0;
    z-index: 98;
    background: color-mix(in srgb, var(--el-text-color-primary) 32%, transparent);
  }
}
</style>
