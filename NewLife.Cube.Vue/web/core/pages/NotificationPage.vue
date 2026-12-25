<script setup lang="ts">
/**
 * NotificationPage - 通知中心
 *
 * 两栏布局：左侧通知列表（分类 tabs、筛选、分页），右侧消息概况、通知偏好与推送设备。
 * 所有数据都来自现有 notification store 与接口，未增加后端能力。
 */
import { computed, onMounted, onUnmounted, ref, type Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRouter } from 'vue-router';
import { ElMessage, ElMessageBox } from 'element-plus';
import {
  Check,
  CircleCheck,
  Clock,
  Document,
  InfoFilled,
  Lock,
  Operation,
  Promotion,
  Refresh,
  Warning,
} from '@element-plus/icons-vue';
import { useNotificationStore, type NotificationItem } from '../stores/notification';
import request from '../utils/request';
import {
  NOTIFICATION_CHANNELS,
  NOTIFICATION_TABS,
  applyNotificationDraft,
  applyNotificationTab,
  buildNotificationQuery,
  createNotificationQuery,
  formatNotificationTime,
  handleNotification,
  hasNotificationFilter,
  isExternalNotificationLink,
  markAllNotifications,
  notificationCategoryKey,
  notificationIcon,
  notificationReadPercent,
  notificationTone,
  openNotification,
  registerNotificationDevice,
  removeNotification,
  resolveNotificationTab,
  resolveTabCount,
  unregisterNotificationDevice,
  type NotifyIconKind,
  type NotificationPreferencesItem,
  type NotifyReadFilter,
} from './notification.logic';

defineOptions({ name: 'NotificationPage' });

const { t, locale } = useI18n();
const router = useRouter();
const store = useNotificationStore();

const ICONS: Record<NotifyIconKind, Component> = {
  info: InfoFilled,
  lock: Lock,
  clock: Clock,
  document: Document,
  promotion: Promotion,
  warning: Warning,
  check: CircleCheck,
};

const query = ref(createNotificationQuery());
const filterVisible = ref(false);
const draftRead = ref<NotifyReadFilter>('');
const draftKeyword = ref('');
const preferences = ref<NotificationPreferencesItem[]>([]);
const preferencesRef = ref<HTMLElement | null>(null);
const saving = ref(false);
const devicePlatform = ref('Android');
const deviceToken = ref('');
const deviceBusy = ref(false);

const activeTab = computed(() => resolveNotificationTab(query.value));
const hasFilter = computed(() => hasNotificationFilter(query.value));
const showFilterChips = computed(() => {
  if (query.value.keyword.trim()) return true;
  return Boolean(query.value.read) && activeTab.value !== query.value.read;
});
const readPercent = computed(() => notificationReadPercent(store.list));
const readLabel = computed(() =>
  query.value.read === 'unread' ? t('notify.unread') : query.value.read === 'read' ? t('notify.read') : '',
);

const iconOf = (item: NotificationItem) => ICONS[notificationIcon(item)];
const categoryLabel = (category?: string) => {
  const key = notificationCategoryKey(category);
  return key ? t(key) : category || '';
};
const formatTime = (value?: string) => formatNotificationTime(value, locale.value);
const tabCount = (key: string) => resolveTabCount(key, activeTab.value, store.total, store.unread);
const notifySuccess = (message: string) => ElMessage.success(message);

function navigate(link: string) {
  if (isExternalNotificationLink(link)) window.location.assign(link);
  else router.push(link).catch(() => {});
}

async function search(page = 1) {
  try {
    await store.loadList(buildNotificationQuery(query.value, page));
  } catch {
    // 请求层已提示错误，保留当前列表
  }
}

async function refresh() {
  await Promise.all([store.refreshUnread(), search(store.pageIndex)]);
}

function selectTab(key: string) {
  query.value = applyNotificationTab(query.value, key);
  void search(1);
}

function openFilter() {
  draftRead.value = query.value.read;
  draftKeyword.value = query.value.keyword;
}

function applyFilter() {
  query.value = applyNotificationDraft(query.value, { read: draftRead.value, keyword: draftKeyword.value });
  filterVisible.value = false;
  void search(1);
}

function resetFilters() {
  query.value = createNotificationQuery();
  draftRead.value = '';
  draftKeyword.value = '';
  filterVisible.value = false;
  void search(1);
}

async function loadPreferences() {
  try {
    preferences.value = await store.loadPreferences();
  } catch {
    preferences.value = [];
  }
}

async function savePreference(item: NotificationPreferencesItem) {
  saving.value = true;
  try {
    await store.savePreferences(item.category, item.channels);
    ElMessage.success(t('notify.preferenceSaved'));
  } catch {
    // 请求层已提示错误
  } finally {
    saving.value = false;
  }
}

function scrollToPreferences() {
  preferencesRef.value?.scrollIntoView({ behavior: 'smooth', block: 'center' });
}

function openItem(item: NotificationItem) {
  void openNotification(item, { markRead: store.markRead, navigate });
}

function markItemRead(item: NotificationItem) {
  store.markRead(item).catch(() => {});
}

function markAll() {
  void markAllNotifications({
    markAllRead: store.markAllRead,
    t,
    notifySuccess,
  });
}

function handleItem(item: NotificationItem) {
  void handleNotification(item, {
    t,
    notifySuccess,
    handle: store.handle,
    prompt: () =>
      ElMessageBox.prompt(t('notify.handlePrompt'), t('notify.handle'), {
        inputValue: '',
        confirmButtonText: t('button.confirm'),
        cancelButtonText: t('button.cancel'),
      }),
  });
}

function removeItem(item: NotificationItem) {
  void removeNotification(item, {
    t,
    notifySuccess,
    remove: store.remove,
    confirm: () =>
      ElMessageBox.confirm(t('notify.deleteConfirm'), t('notify.delete'), {
        type: 'warning',
        confirmButtonText: t('button.confirm'),
        cancelButtonText: t('button.cancel'),
      }),
  });
}

const deviceDeps = () => ({
  post: (url: string, data: Record<string, unknown>) => request.post(url, data) as Promise<unknown>,
  t,
  success: (message: string) => ElMessage.success(message),
  error: (message: string) => ElMessage.error(message),
});

async function registerDevice() {
  deviceBusy.value = true;
  try {
    await registerNotificationDevice(deviceToken.value, devicePlatform.value, deviceDeps());
  } finally {
    deviceBusy.value = false;
  }
}

async function unregisterDevice() {
  deviceBusy.value = true;
  try {
    if (await unregisterNotificationDevice(deviceToken.value, deviceDeps())) deviceToken.value = '';
  } finally {
    deviceBusy.value = false;
  }
}

onMounted(async () => {
  store.start();
  await Promise.all([search(1), loadPreferences()]);
});

onUnmounted(() => {
  store.stop();
});
</script>

<template>
  <div class="notification-page">
    <header class="page-heading">
      <div class="page-heading-copy">
        <div class="page-kicker">{{ t('notify.title') }}</div>
        <h2 class="page-title">{{ t('notify.center') }}</h2>
        <p class="page-subtitle">{{ store.realtime ? t('notify.realtime') : t('notify.polling') }}</p>
      </div>
      <div class="page-actions">
        <el-button :disabled="!store.hasUnread" data-testid="notify-mark-all" @click="markAll">
          <el-icon><Check /></el-icon>
          <span>{{ t('notify.markAll') }}</span>
        </el-button>
        <el-button data-testid="notify-preferences-link" @click="scrollToPreferences">
          <el-icon><Operation /></el-icon>
          <span>{{ t('notify.preferences') }}</span>
        </el-button>
      </div>
    </header>

    <div class="notifications-layout">
      <section class="panel notifications-card" :aria-label="t('notify.center')">
        <header class="notifications-toolbar">
          <div class="notify-tabs" role="tablist" :aria-label="t('notify.category')">
            <button
              v-for="tab in NOTIFICATION_TABS"
              :key="tab.key"
              type="button"
              role="tab"
              class="notify-tab"
              :class="{ 'is-active': activeTab === tab.key }"
              :aria-selected="activeTab === tab.key"
              :data-filter="tab.key"
              @click="selectTab(tab.key)"
            >
              <span>{{ t(tab.labelKey) }}</span>
              <span v-if="tabCount(tab.key) !== null" class="notify-tab-count">{{ tabCount(tab.key) }}</span>
            </button>
          </div>
          <div class="toolbar-actions">
            <el-button
              text
              circle
              class="toolbar-btn"
              :aria-label="t('notify.refresh')"
              :title="t('notify.refresh')"
              @click="refresh"
            >
              <el-icon><Refresh /></el-icon>
            </el-button>
            <el-popover v-model:visible="filterVisible" trigger="click" placement="bottom-end" :width="304">
              <template #reference>
                <el-button
                  text
                  circle
                  class="toolbar-btn"
                  :class="{ 'has-filter': hasFilter && (query.read || query.keyword.trim()) }"
                  :aria-label="t('grid.advanced')"
                  :title="t('grid.advanced')"
                  data-testid="notify-filter-trigger"
                  @click="openFilter"
                >
                  <el-icon><Operation /></el-icon>
                </el-button>
              </template>
              <div class="filter-panel">
                <div class="filter-field">
                  <span class="filter-label">{{ t('notify.readState') }}</span>
                  <el-radio-group v-model="draftRead" :aria-label="t('notify.readState')" class="filter-read">
                    <el-radio-button value="">{{ t('notify.all') }}</el-radio-button>
                    <el-radio-button value="unread">{{ t('notify.unread') }}</el-radio-button>
                    <el-radio-button value="read">{{ t('notify.read') }}</el-radio-button>
                  </el-radio-group>
                </div>
                <div class="filter-field">
                  <span class="filter-label">{{ t('search.keyword') }}</span>
                  <el-input
                    v-model="draftKeyword"
                    clearable
                    :placeholder="t('notify.searchPlaceholder')"
                    @keyup.enter="applyFilter"
                  />
                </div>
                <div class="filter-actions">
                  <el-button @click="resetFilters">{{ t('button.reset') }}</el-button>
                  <el-button type="primary" data-testid="notify-filter-apply" @click="applyFilter">
                    {{ t('button.search') }}
                  </el-button>
                </div>
              </div>
            </el-popover>
          </div>
        </header>

        <div v-if="showFilterChips" class="active-filters">
          <span v-if="query.read" class="filter-chip">{{ t('notify.readState') }}: {{ readLabel }}</span>
          <span v-if="query.keyword.trim()" class="filter-chip">
            {{ t('search.keyword') }}: {{ query.keyword.trim() }}
          </span>
          <el-button link type="primary" size="small" @click="resetFilters">{{ t('button.reset') }}</el-button>
        </div>

        <div v-loading="store.loading" class="notify-body">
          <el-empty
            v-if="!store.loading && !store.list.length"
            :description="t('notify.empty')"
            :image-size="88"
          >
            <el-button v-if="hasFilter" data-testid="notify-empty-reset" @click="resetFilters">
              {{ t('button.reset') }}
            </el-button>
          </el-empty>
          <div v-else class="notify-list">
            <article
              v-for="item in store.list"
              :key="item.id"
              class="notify-row"
              :class="{ 'is-unread': !item.read }"
              :data-id="item.id"
            >
              <span class="notify-icon" :class="`tone-${notificationTone(item)}`" aria-hidden="true">
                <el-icon><component :is="iconOf(item)" /></el-icon>
              </span>
              <button type="button" class="notify-main" @click="openItem(item)">
                <span class="notify-title-line">
                  <strong class="notify-title">{{ item.title }}</strong>
                  <el-tag
                    v-if="item.category"
                    size="small"
                    :type="notificationTone(item)"
                    effect="light"
                    round
                  >
                    {{ categoryLabel(item.category) }}
                  </el-tag>
                  <el-tag v-if="item.shared" size="small" type="info" effect="plain" round>
                    {{ t('notify.shared') }}
                  </el-tag>
                  <el-tag v-if="item.handled" size="small" type="success" effect="light" round>
                    {{ t('notify.handledTag') }}
                  </el-tag>
                  <i
                    v-if="!item.read"
                    class="unread-dot"
                    :title="t('notify.unread')"
                    :aria-label="t('notify.unread')"
                  ></i>
                </span>
                <span class="notify-content">{{ item.content }}</span>
                <span class="notify-meta">
                  <span v-if="item.createTime">{{ formatTime(item.createTime) }}</span>
                  <span v-if="item.readChannel">{{ t('notify.readChannel') }}: {{ item.readChannel }}</span>
                </span>
              </button>
              <div class="notify-actions" @click.stop>
                <el-button v-if="item.link" link type="primary" @click="openItem(item)">
                  {{ t('perm.detail') }}
                </el-button>
                <el-button v-if="!item.read" link type="primary" @click="markItemRead(item)">
                  {{ t('notify.markRead') }}
                </el-button>
                <el-button v-if="!item.handled" link type="success" @click="handleItem(item)">
                  {{ t('notify.handle') }}
                </el-button>
                <el-button v-if="!item.shared" link type="danger" @click="removeItem(item)">
                  {{ t('notify.delete') }}
                </el-button>
              </div>
            </article>
          </div>
        </div>

        <footer class="notify-footer">
          <span>{{ t('grid.total', { total: store.total, unit: t('grid.unit') }) }}</span>
          <el-pagination
            background
            :current-page="store.pageIndex"
            :page-size="store.pageSize"
            :total="store.total"
            :pager-count="5"
            layout="prev, pager, next"
            @current-change="search"
          />
        </footer>
      </section>

      <aside class="notify-side">
        <section class="panel summary-card">
          <header class="mini-card-head">
            <h3>{{ t('notify.title') }}</h3>
            <span class="status-pill" :class="{ 'is-idle': !store.realtime }">
              <i aria-hidden="true"></i>
              <span>{{ store.realtime ? t('notify.realtime') : t('notify.polling') }}</span>
            </span>
          </header>
          <div class="notify-stats">
            <div>
              <strong>{{ store.unread }}</strong>
              <span>{{ t('notify.unread') }}</span>
            </div>
            <div>
              <strong>{{ store.total }}</strong>
              <span>{{ t('grid.totalLabel') }}</span>
            </div>
          </div>
          <div class="notify-progress">
            <div class="notify-progress-label">
              <span>{{ t('notify.read') }}</span>
              <strong>{{ readPercent }}%</strong>
            </div>
            <div
              class="notify-progress-track"
              role="progressbar"
              :aria-label="t('notify.read')"
              aria-valuemin="0"
              aria-valuemax="100"
              :aria-valuenow="readPercent"
            >
              <span :style="{ width: `${readPercent}%` }"></span>
            </div>
          </div>
        </section>

        <section ref="preferencesRef" class="panel preference-card">
          <header class="mini-card-head">
            <h3>{{ t('notify.preferences') }}</h3>
          </header>
          <p class="panel-hint">{{ t('notify.preferencesHint') }}</p>
          <div
            v-for="item in preferences"
            :key="item.category"
            class="preference-row"
            :data-category="item.category"
          >
            <span class="preference-name">{{ categoryLabel(item.category) }}</span>
            <el-checkbox-group
              v-model="item.channels"
              :disabled="saving"
              class="preference-channels"
              @change="savePreference(item)"
            >
              <el-checkbox v-for="channel in NOTIFICATION_CHANNELS" :key="channel" :value="channel">
                {{ channel }}
              </el-checkbox>
            </el-checkbox-group>
          </div>
          <el-empty v-if="!preferences.length" :description="t('common.noData')" :image-size="48" />
        </section>

        <section class="panel device-card" data-cy="notify-device">
          <header class="mini-card-head">
            <h3>{{ t('notify.deviceTitle') }}</h3>
          </header>
          <p class="panel-hint">{{ t('notify.deviceHint') }}</p>
          <div class="device-form">
            <el-select v-model="devicePlatform" :aria-label="t('notify.deviceTitle')" class="device-platform">
              <el-option label="Android" value="Android" />
              <el-option label="iOS" value="iOS" />
              <el-option label="Web" value="Web" />
            </el-select>
            <el-input v-model="deviceToken" clearable :placeholder="t('notify.deviceTokenPlaceholder')" />
            <div class="device-actions">
              <el-button
                type="primary"
                :loading="deviceBusy"
                :disabled="!deviceToken.trim()"
                @click="registerDevice"
              >
                {{ t('notify.deviceRegister') }}
              </el-button>
              <el-button :loading="deviceBusy" :disabled="!deviceToken.trim()" @click="unregisterDevice">
                {{ t('notify.deviceUnregister') }}
              </el-button>
            </div>
          </div>
        </section>
      </aside>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.notification-page {
  display: flex;
  flex-direction: column;
  gap: 13px;
  width: 100%;
  max-width: var(--cube-layout-content-max-width, 1530px);
  min-width: 0;
  margin: 0 auto;
  box-sizing: border-box;
  color: var(--el-text-color-primary);
}

.page-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 18px;
  flex-wrap: wrap;
}

.page-heading-copy {
  min-width: 0;
}

.page-kicker {
  margin-bottom: 2px;
  color: var(--cube-layout-menu-item-active-color);
  font-size: 10.5px;
  font-weight: 600;
  letter-spacing: 0.12em;
}

.page-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.28;
  letter-spacing: -0.01em;
}

.page-subtitle {
  margin: 4px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
}

.page-actions {
  display: flex;
  align-items: center;
  gap: 7px;
  flex: none;

  :deep(.el-button) {
    height: 36px;
    margin-left: 0;
    padding: 0 13px;
    border-radius: 9px;
    font-size: 12px;
  }
}

.notifications-layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 292px;
  gap: 14px;
  align-items: start;
}

.panel {
  min-width: 0;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
}

.notifications-card {
  overflow: hidden;
}

.notifications-toolbar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-height: 50px;
  padding: 0 10px 0 14px;
  box-sizing: border-box;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.notify-tabs {
  display: flex;
  align-items: center;
  gap: 2px;
  height: 50px;
  min-width: 0;
  overflow-x: auto;
  scrollbar-width: none;

  &::-webkit-scrollbar {
    display: none;
  }
}

.notify-tab {
  position: relative;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 100%;
  padding: 0 10px;
  border: 0;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-family: inherit;
  font-size: 13px;
  white-space: nowrap;
  cursor: pointer;
  transition: color 0.15s;

  &:hover {
    color: var(--el-text-color-primary);
  }

  &.is-active {
    color: var(--el-text-color-primary);
    font-weight: 600;
  }

  &.is-active::after {
    content: '';
    position: absolute;
    right: 10px;
    bottom: 0;
    left: 10px;
    height: 2px;
    border-radius: 2px 2px 0 0;
    background: var(--el-color-primary);
  }

  &:focus-visible {
    border-radius: 6px;
    outline: 2px solid var(--wb-focus-ring);
    outline-offset: -4px;
  }
}

.notify-tab-count {
  display: inline-grid;
  place-items: center;
  min-width: 18px;
  height: 18px;
  padding: 0 5px;
  border: 1px solid var(--el-border-color);
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 11px;
  font-weight: 500;
  font-variant-numeric: tabular-nums;
  line-height: 1;
}

.notify-tab.is-active .notify-tab-count {
  border-color: transparent;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

.toolbar-actions {
  display: flex;
  align-items: center;
  gap: 2px;
  flex: none;
}

.toolbar-btn {
  width: 32px;
  height: 32px;
  padding: 0;
  margin: 0;
  color: var(--el-text-color-secondary);

  &:hover {
    color: var(--el-text-color-primary);
    background: var(--el-fill-color-light);
  }

  &.has-filter {
    color: var(--el-color-primary);
  }
}

.active-filters {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  padding: 8px 16px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: var(--el-fill-color-lighter);
}

.filter-chip {
  max-width: 100%;
  padding: 2px 8px;
  border-radius: 999px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 12px;
  line-height: 1.5;
  overflow-wrap: anywhere;
}

.filter-panel {
  display: flex;
  flex-direction: column;
  gap: 12px;
  padding: 2px;
}

.filter-field {
  display: flex;
  flex-direction: column;
  gap: 6px;

  :deep(.el-input) {
    width: 100%;
  }
}

.filter-read {
  display: flex;
  width: 100%;

  :deep(.el-radio-button) {
    flex: 1;
  }

  :deep(.el-radio-button__inner) {
    width: 100%;
    padding-right: 0;
    padding-left: 0;
    font-size: 12px;
  }
}

.filter-label {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.filter-actions {
  display: flex;
  justify-content: flex-end;
  gap: 8px;

  :deep(.el-button) {
    margin-left: 0;
  }
}

.notify-body {
  position: relative;
  min-height: 160px;
}

.notify-list {
  display: flex;
  flex-direction: column;
}

.notify-row {
  position: relative;
  display: flex;
  align-items: flex-start;
  gap: 12px;
  padding: 14px 16px 13px 17px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  transition: background-color 0.15s;

  &:hover {
    background: var(--el-fill-color-light);
  }

  &:last-child {
    border-bottom: 0;
  }

  &.is-unread {
    background: color-mix(in srgb, var(--el-color-primary-light-9) 55%, var(--el-bg-color));
  }

  &.is-unread:hover {
    background: var(--el-color-primary-light-9);
  }

  &.is-unread::before {
    content: '';
    position: absolute;
    top: 16px;
    bottom: 16px;
    left: 0;
    width: 3px;
    border-radius: 0 3px 3px 0;
    background: var(--el-color-primary);
  }
}

.notify-icon {
  display: grid;
  place-items: center;
  width: 34px;
  height: 34px;
  flex: none;
  margin-top: 1px;
  border-radius: 10px;
  background: var(--el-color-info-light-9);
  color: var(--el-color-info);
  font-size: 16px;

  &.tone-primary {
    color: var(--el-color-primary);
    background: var(--el-color-primary-light-9);
  }

  &.tone-success {
    color: var(--el-color-success);
    background: var(--el-color-success-light-9);
  }

  &.tone-warning {
    color: var(--el-color-warning);
    background: var(--el-color-warning-light-9);
  }

  &.tone-danger {
    color: var(--el-color-danger);
    background: var(--el-color-danger-light-9);
  }

  &.tone-info {
    color: var(--el-color-info);
    background: var(--el-color-info-light-9);
  }
}

.notify-main {
  flex: 1;
  min-width: 0;
  padding: 0;
  border: 0;
  background: transparent;
  color: inherit;
  font-family: inherit;
  text-align: left;
  cursor: pointer;

  &:focus-visible {
    border-radius: 6px;
    outline: 2px solid var(--wb-focus-ring);
    outline-offset: 2px;
  }
}

.notify-title-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 5px 6px;
  line-height: 1.45;
}

.notify-title {
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.unread-dot {
  display: inline-block;
  width: 6px;
  height: 6px;
  flex: none;
  border-radius: 50%;
  background: var(--el-color-primary);
}

.notify-content {
  display: -webkit-box;
  margin: 4px 0 6px;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  line-height: 1.65;
  white-space: pre-wrap;
  overflow-wrap: anywhere;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
}

.notify-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px 12px;
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}

.notify-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  flex-wrap: wrap;
  gap: 2px;
  flex: none;
  max-width: 270px;

  :deep(.el-button) {
    height: auto;
    margin-left: 0;
    padding: 4px 6px;
    font-size: 12px;
    font-weight: 550;
  }
}

.notify-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  flex-wrap: wrap;
  min-height: 54px;
  padding: 10px 16px;
  box-sizing: border-box;
  border-top: 1px solid var(--el-border-color-lighter);

  > span {
    color: var(--el-text-color-secondary);
    font-size: 12px;
  }

  :deep(.el-pagination) {
    --el-pagination-bg-color: transparent;
  }
}

.notify-side {
  display: flex;
  flex-direction: column;
  gap: 14px;
  min-width: 0;
}

.summary-card,
.preference-card,
.device-card {
  padding: 16px;
}

.mini-card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 12px;

  h3 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 14px;
    font-weight: 600;
  }
}

.status-pill {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 2px 8px;
  border-radius: 999px;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 11px;
  line-height: 1.6;
  white-space: nowrap;

  i {
    width: 5px;
    height: 5px;
    flex: none;
    border-radius: 50%;
    background: currentColor;
  }

  &.is-idle {
    background: var(--el-color-warning-light-9);
    color: var(--el-color-warning);
  }
}

.notify-stats {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  padding: 2px 0 12px;

  > div {
    display: flex;
    flex-direction: column;
    gap: 2px;
    min-width: 0;
    padding-left: 12px;
    border-left: 1px solid var(--el-border-color-lighter);

    &:first-child {
      padding-left: 0;
      border-left: 0;
    }
  }

  strong {
    color: var(--el-text-color-primary);
    font-size: 22px;
    font-weight: 650;
    line-height: 1.2;
    font-variant-numeric: tabular-nums;
  }

  span {
    color: var(--el-text-color-secondary);
    font-size: 12px;
  }
}

.notify-progress {
  padding-top: 10px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.notify-progress-label {
  display: flex;
  justify-content: space-between;
  margin-bottom: 6px;
  color: var(--el-text-color-secondary);
  font-size: 12px;

  strong {
    color: var(--el-text-color-regular);
    font-weight: 600;
  }
}

.notify-progress-track {
  display: block;
  height: 5px;
  overflow: hidden;
  border-radius: 999px;
  background: var(--el-fill-color-dark);

  span {
    display: block;
    height: 100%;
    border-radius: 999px;
    background: linear-gradient(90deg, var(--el-color-primary), var(--el-color-info));
    transition: width 0.25s;
  }
}

.panel-hint {
  margin: 0 0 10px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.6;
}

.preference-row {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 9px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);

  &:last-of-type {
    border-bottom: 0;
  }
}

.preference-name {
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
}

.preference-channels {
  display: flex;
  flex-wrap: wrap;
  align-items: center;

  :deep(.el-checkbox) {
    height: 26px;
    margin-right: 12px;
  }

  :deep(.el-checkbox__label) {
    padding-left: 6px;
    color: var(--el-text-color-regular);
    font-size: 12px;
  }
}

.device-form {
  display: flex;
  flex-direction: column;
  gap: 8px;

  :deep(.el-select),
  :deep(.el-input) {
    width: 100%;
  }
}

.device-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;

  :deep(.el-button) {
    flex: 1 1 auto;
    margin-left: 0;
  }
}

@media (max-width: 1100px) {
  .notifications-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .notify-side {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    align-items: start;
  }

  .device-card {
    grid-column: 1 / -1;
  }
}

@media (max-width: 920px) {
  .notify-side {
    grid-template-columns: minmax(0, 1fr);
  }

  .device-card {
    grid-column: auto;
  }
}

@media (max-width: 760px) {
  .page-heading {
    align-items: stretch;
  }

  .page-actions {
    width: 100%;

    :deep(.el-button) {
      flex: 1;
    }
  }

  .notifications-toolbar {
    flex-wrap: wrap;
    padding: 0 10px;
  }

  .notify-tabs {
    width: 100%;
    height: 44px;
  }

  .toolbar-actions {
    width: 100%;
    justify-content: flex-end;
  }

  .notify-row {
    flex-wrap: wrap;
    gap: 10px;
    padding: 12px 12px 11px 13px;
  }

  .notify-actions {
    flex-basis: calc(100% - 44px);
    justify-content: flex-start;
    max-width: none;
    margin-left: 44px;
  }

  .notify-footer {
    padding: 10px 12px;
  }

  .preference-channels :deep(.el-checkbox) {
    margin-right: 14px;
  }
}
</style>
