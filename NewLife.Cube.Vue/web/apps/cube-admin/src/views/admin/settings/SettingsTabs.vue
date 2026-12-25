<script setup lang="ts">
/**
 * 设置中心导航：把多个配置页（单对象配置 + 列表型配置实体）串成左侧分类导航。
 *
 * 标题来自各控制器 `/meta` 的 `entity.displayName`（后端按 Accept-Language 本地化），
 * meta 未就绪时先用菜单标题兜底，避免文案闪烁。
 * 点击导航直接跳转到目标配置页的独立路由，不做页内切换。
 */
import { onMounted, type Component } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import {
  ArrowRight,
  ChatDotRound,
  Coin,
  DataBoard,
  Key,
  Message,
  Monitor,
  Operation,
  Picture,
  Setting,
  Star,
} from '@element-plus/icons-vue';
import { settingsEntries, settingsRoutePath, useSettingsPage } from './useSettingsPage';
import { installSettingsMessages } from './settings.messages';

defineOptions({ name: 'SettingsTabs' });

installSettingsMessages();

/** 每个设置控制器一个语义图标，未知控制器回退通用设置图标 */
const NAV_ICONS: Record<string, Component> = {
  Core: Setting,
  Sys: Monitor,
  Star: Star,
  XCode: Coin,
  Cube: DataBoard,
  Vue: Picture,
  SmsConfig: ChatDotRound,
  MailConfig: Message,
  OAuthConfig: Key,
};

const route = useRoute();
const router = useRouter();
const { t } = useI18n();
const { tabs, activeController, go, loadAll } = useSettingsPage();

/**
 * 切换设置分类 → 跳转到目标配置页路由
 * @param name 导航项的控制器名
 */
function handleTabChange(name: string | number): void {
  const target = settingsEntries.find((item) => item.controller === name);
  if (target) go(target);
}

function iconOf(controller: string): Component {
  return NAV_ICONS[controller] ?? Operation;
}

onMounted(async () => {
  // 兼容旧设置中心的 ?tab=Xxx 深链：重定向到该配置页的独立路由
  const legacy = String(route.query.tab ?? '');
  const target =
    legacy && settingsEntries.find((item) => item.controller.toLowerCase() === legacy.toLowerCase());
  if (
    target &&
    settingsRoutePath(target).toLowerCase() !== String(route.path ?? '').toLowerCase()
  ) {
    router.replace({ path: settingsRoutePath(target) });
  }

  await loadAll();
});
</script>

<template>
  <nav class="settings-nav" :aria-label="t('settingsPage.navLabel')">
    <button
      v-for="tab in tabs"
      :key="tab.controller"
      type="button"
      class="settings-nav-item"
      :data-controller="tab.controller"
      :class="{ 'is-active': tab.controller === activeController }"
      :aria-current="tab.controller === activeController ? 'page' : undefined"
      @click="handleTabChange(tab.controller)"
    >
      <span class="settings-nav-icon" aria-hidden="true">
        <el-icon><component :is="iconOf(tab.controller)" /></el-icon>
      </span>
      <span class="settings-nav-copy">
        <strong>{{ tab.title }}</strong>
        <small>{{ t(`settingsPage.hint.${tab.controller}`) }}</small>
      </span>
      <el-icon class="settings-nav-arrow" aria-hidden="true"><ArrowRight /></el-icon>
    </button>
  </nav>
</template>

<style lang="scss" scoped>
.settings-nav {
  display: flex;
  flex-direction: column;
  gap: 3px;
  padding: 8px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-shadow-card);
}

.settings-nav-item {
  display: flex;
  align-items: center;
  gap: 9px;
  width: 100%;
  padding: 9px 10px;
  border: 1px solid transparent;
  border-radius: 10px;
  background: transparent;
  color: var(--el-text-color-regular);
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.settings-nav-item:hover {
  background: var(--el-fill-color-light);
}

.settings-nav-item:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: -2px;
}

.settings-nav-item.is-active {
  border-color: color-mix(in srgb, var(--el-color-primary) 28%, transparent);
  background: var(--el-color-primary-light-9);
}

.settings-nav-copy {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
}

.settings-nav-copy strong {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 12px;
  font-weight: 550;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.settings-nav-copy small {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 9.5px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.settings-nav-item.is-active strong {
  color: var(--el-color-primary);
  font-weight: 600;
}

.settings-nav-icon {
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  border-radius: 9px;
  background: var(--el-fill-color);
  color: var(--el-text-color-secondary);
  font-size: 16px;
}

.settings-nav-item.is-active .settings-nav-icon {
  background: var(--el-bg-color-overlay);
  color: var(--el-color-primary);
  box-shadow: var(--el-box-shadow-lighter);
}

.settings-nav-arrow {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 13px;
}

.settings-nav-item.is-active .settings-nav-arrow {
  color: var(--el-color-primary);
}

@media (max-width: 992px) {
  .settings-nav {
    flex-direction: row;
    overflow-x: auto;
    padding: 6px;
  }

  .settings-nav-item {
    flex: 0 0 auto;
    width: auto;
    min-width: 190px;
  }
}
</style>
