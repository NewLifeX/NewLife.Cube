<script setup lang="ts">
/**
 * 设置页外壳：页头 + 左侧设置分类导航 + 右侧设置卡片。
 *
 * 六个单对象配置页（Core/Sys/Star/XCode/Cube/Vue）与三个列表型配置页
 * （SmsConfig/MailConfig/OAuthConfig）共用同一套导航，
 * 每个页面都通过自己的路由地址进入，可直接刷新与收藏。
 * 页面形态由 `settingsEntries` 声明，视图文件只负责占住路由目录。
 * 单对象配置页的「保存设置 / 恢复上次保存」由 SettingsForm 暴露的方法承接。
 */
import { computed, ref } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { Check, RefreshLeft } from '@element-plus/icons-vue';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';
import SettingsTabs from './SettingsTabs.vue';
import SettingsForm from './SettingsForm.vue';
import { useSettingsPage } from './useSettingsPage';
import { installSettingsMessages } from './settings.messages';

defineOptions({ name: 'SettingsPage' });

installSettingsMessages();

const route = useRoute();
const { t } = useI18n();
const { entry, pageTitle, status, meta, tabs, activeController } = useSettingsPage();
const formRef = ref<InstanceType<typeof SettingsForm> | null>(null);

/** 导航条当前项标题（如「OAuth 配置」），供右侧卡片标题使用 */
const currentTabTitle = computed(() => tabs.value.find((item) => item.controller === activeController.value)?.title ?? '');
/** Cube 的 meta 显示名与总标题同为「设置中心」，卡片标题改用更贴合设计的「站点外观」 */
const panelTitle = computed(() =>
  activeController.value === 'Cube'
    ? t('settingsPage.panel.Cube')
    : currentTabTitle.value || pageTitle.value,
);
/** 当前分类的说明（本页自有文案；未知控制器显示空） */
const panelHint = computed(() => (activeController.value ? t(`settingsPage.hint.${activeController.value}`) : ''));

const isFormEntry = computed(() => entry.value?.kind === 'form');
const showActions = computed(() => isFormEntry.value && status.value === 'ok');
const saving = computed(() => formRef.value?.saving === true);
const dirty = computed(() => formRef.value?.dirty === true);
const statusText = computed(() => {
  if (saving.value) return t('settingsPage.saving');
  if (dirty.value) return t('settingsPage.dirty');
  return t('settingsPage.saved');
});

function save(): void {
  void formRef.value?.save();
}

function restore(): void {
  formRef.value?.restore();
}
</script>

<template>
  <div class="settings-page">
    <header class="settings-heading">
      <div class="settings-heading-copy">
        <p class="settings-kicker">{{ t('settingsPage.kicker') }}</p>
        <h1 class="settings-title">{{ pageTitle }}</h1>
      </div>
      <p class="settings-subtitle">{{ t('settingsPage.subtitle') }}</p>
      <div v-if="showActions" class="settings-heading-actions">
        <el-button
          :icon="RefreshLeft"
          :disabled="!dirty || saving"
          data-testid="settings-restore"
          @click="restore"
        >
          {{ t('settingsPage.restore') }}
        </el-button>
        <el-button
          type="primary"
          :icon="Check"
          :loading="saving"
          data-testid="settings-save"
          @click="save"
        >
          {{ t('settingsPage.saveSettings') }}
        </el-button>
      </div>
    </header>

    <div class="settings-layout" :class="{ 'is-list': !isFormEntry }">
      <SettingsTabs class="settings-nav-slot" />
      <section class="settings-panel" :class="{ 'is-list': !isFormEntry }">
        <header class="settings-panel-head">
          <h2 class="settings-panel-title">{{ panelTitle }}</h2>
          <p v-if="panelHint" class="settings-panel-hint">{{ panelHint }}</p>
          <span
            v-if="isFormEntry"
            class="settings-status"
            :class="{ 'is-dirty': dirty, 'is-saving': saving }"
            role="status"
            data-testid="settings-status"
          >
            {{ statusText }}
          </span>
        </header>

        <div v-if="status === 'error'" class="settings-unavailable">
          {{ t('settingsCenter.unavailable') }}
        </div>
        <div v-else-if="status !== 'ok'" v-loading="true" class="settings-loading" />
        <SettingsForm
          v-else-if="entry?.kind === 'form'"
          ref="formRef"
          :meta="meta"
          :show-surface="entry.controller === 'Cube'"
        />
        <CubeTable v-else :key="route.path" :page-identity="false" />
      </section>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.settings-page {
  height: 100%;
  box-sizing: border-box;
  display: flex;
  flex-direction: column;
  gap: 16px;
  padding: 4px 4px 16px;
  container-type: inline-size;
}

.settings-heading {
  flex: none;
  display: flex;
  align-items: center;
  gap: 8px 24px;
  flex-wrap: nowrap;
}

.settings-heading-copy {
  flex: none;
  min-width: 0;
}

.settings-kicker {
  margin: 0 0 4px;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 600;
  letter-spacing: 0.06em;
}

.settings-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 28px;
  font-weight: 650;
  line-height: 1.25;
  letter-spacing: -0.015em;
}

.settings-subtitle {
  flex: 0 1 auto;
  min-width: 0;
  max-width: 840px;
  margin: 0 0 0 auto;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.65;
  text-wrap: balance;
}

.settings-heading-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex: none;
}

.settings-heading-actions :deep(.el-button + .el-button) {
  margin-inline-start: 0;
}

.settings-layout {
  flex: 1;
  min-height: 0;
  display: grid;
  grid-template-columns: 252px minmax(0, 1fr);
  gap: 14px;
  align-items: start;
}

.settings-layout.is-list {
  align-items: stretch;
}

.settings-nav-slot {
  max-height: 100%;
  overflow-y: auto;
}

.settings-layout.is-list .settings-nav-slot {
  align-self: start;
}

.settings-panel {
  min-width: 0;
  max-height: 100%;
  overflow-y: auto;
  box-sizing: border-box;
  padding: 18px 22px 20px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-shadow-card);
}

.settings-panel-head {
  display: grid;
  grid-template-columns: max-content minmax(0, 1fr) max-content;
  align-items: center;
  column-gap: 16px;
  row-gap: 4px;
  margin-bottom: 14px;
}

.settings-panel-title {
  grid-column: 1;
  min-width: 0;
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 16px;
  font-weight: 600;
  line-height: 1.4;
}

.settings-panel-hint {
  grid-column: 2;
  justify-self: end;
  min-width: 0;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.65;
  text-wrap: balance;
}

.settings-status {
  grid-column: 3;
  justify-self: end;
  flex: none;
  padding: 2px 9px;
  border-radius: 999px;
  background: color-mix(in srgb, var(--el-color-success) 12%, transparent);
  color: var(--el-color-success);
  font-size: 12px;
  line-height: 1.6;
  white-space: nowrap;
}

.settings-status.is-dirty {
  background: color-mix(in srgb, var(--el-color-warning) 14%, transparent);
  color: var(--el-color-warning);
}

.settings-status.is-saving {
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

.settings-loading {
  min-height: 240px;
}

.settings-unavailable {
  padding: 48px 0;
  color: var(--el-text-color-secondary);
  text-align: center;
}

/* 列表型设置页：CubeTable 自带主面板卡片，外层不再重复套卡片边框 */
.settings-panel.is-list {
  display: flex;
  flex-direction: column;
  height: 100%;
  max-height: none;
  overflow: hidden;
  padding: 0;
  border: 0;
  border-radius: 0;
  background: transparent;
  box-shadow: none;
}

.settings-panel.is-list .settings-panel-head {
  flex: none;
  margin-bottom: 0;
  padding: 2px 6px 6px;
}

.settings-panel.is-list :deep(.cube-table) {
  flex: 1;
  min-height: 0;
  height: auto;
}

@container (max-width: 760px) {
  .settings-heading {
    flex-wrap: wrap;
    gap: 8px 12px;
  }

  .settings-kicker {
    display: none;
  }

  .settings-heading-actions {
    margin-left: auto;
  }

  .settings-subtitle {
    order: 3;
    flex: 1 0 100%;
    max-width: none;
    margin-left: 0;
    line-height: 1.6;
  }
}

@media (max-width: 992px) {
  .settings-page {
    height: auto;
    overflow: visible;
  }

  .settings-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .settings-nav-slot {
    max-height: none;
    overflow: visible;
  }

  .settings-panel {
    max-height: none;
    overflow: visible;
  }

  .settings-panel.is-list {
    height: auto;
  }

  .settings-panel.is-list :deep(.cube-table) {
    height: auto;
  }
}

@media (max-width: 760px) {
  .settings-title {
    font-size: 24px;
  }

  .settings-panel-head {
    grid-template-columns: minmax(0, 1fr) max-content;
    column-gap: 12px;
    margin-bottom: 12px;
  }

  .settings-panel-title {
    grid-column: 1;
    grid-row: 1;
  }

  .settings-panel-hint {
    grid-column: 1 / -1;
    grid-row: 2;
    justify-self: start;
  }

  .settings-status {
    grid-column: 2;
    grid-row: 1;
  }

  .settings-panel {
    padding: 16px;
  }
}

@media (max-width: 380px) {
  .settings-heading-actions :deep(.el-button) {
    padding-inline: 8px;
  }
}
</style>
