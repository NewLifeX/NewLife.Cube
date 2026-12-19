<script setup lang="ts">
/**
 * NotificationBell - 通知按钮与最近消息浮层
 *
 * 铃铛按钮 + 未读角标 + 最近未读消息预览（最多 3 条）。点击消息标记已读并按链接跳转，
 * 「全部已读」同步站内消息、角标与通知中心；实时连接由 notification store 统一维护。
 */
import { computed, onMounted, onUnmounted, ref, watch, type Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRouter } from 'vue-router';
import { ElMessage } from 'element-plus';
import {
  ArrowRight,
  Bell,
  CircleCheck,
  Clock,
  Document,
  InfoFilled,
  Lock,
  Promotion,
  Warning,
} from '@element-plus/icons-vue';
import ActionButton from './ActionButton.vue';
import { useNotificationStore, type NotificationItem } from '../stores/notification';
import {
  formatNotificationTime,
  isExternalNotificationLink,
  markAllNotifications,
  notificationIcon,
  notificationTone,
  openNotification,
  type NotifyIconKind,
} from '../pages/notification.logic';

defineOptions({ name: 'NotificationBell' });

interface Props {
  /** 是否显示文字标签 */
  showLabel?: boolean;
  /** 按钮文本 */
  label?: string;
  /** 自定义点击回调，不传则使用默认逻辑 */
  onClick?: () => void;
}

const props = withDefaults(defineProps<Props>(), {
  showLabel: false,
  label: undefined,
});

const emit = defineEmits<{
  click: [];
}>();

const { t, locale } = useI18n();
const router = useRouter();
const store = useNotificationStore();
const visible = ref(false);

const ICONS: Record<NotifyIconKind, Component> = {
  info: InfoFilled,
  lock: Lock,
  clock: Clock,
  document: Document,
  promotion: Promotion,
  warning: Warning,
  check: CircleCheck,
};

const bellLabel = computed(() => props.label || t('topBar.notifications'));
const recentItems = computed(() => store.recent.slice(0, 3));
const liveLabel = computed(() => (store.realtime ? t('notify.realtime') : t('notify.polling')));
const iconOf = (item: NotificationItem) => ICONS[notificationIcon(item)];
const formatTime = (value?: string) => formatNotificationTime(value, locale.value);

function handleClick() {
  if (props.onClick) {
    props.onClick();
  } else {
    emit('click');
  }
}

function onShow() {
  store.refreshUnread();
  store.loadRecent();
  store.requestSystemPermission();
}

watch(visible, (open) => {
  if (open) onShow();
});

function navigate(link: string) {
  if (isExternalNotificationLink(link)) window.location.assign(link);
  else router.push(link).catch(() => {});
}

function onOpenItem(item: NotificationItem) {
  visible.value = false;
  void openNotification(item, { markRead: store.markRead, navigate });
}

function onMarkAll() {
  void markAllNotifications({
    markAllRead: store.markAllRead,
    t,
    notifySuccess: (message) => ElMessage.success(message),
  });
}

function onViewAll() {
  visible.value = false;
  router.push('/notifications').catch(() => {});
}

onMounted(() => {
  store.start();
});

onUnmounted(() => {
  store.stop();
});
</script>

<template>
  <el-popover
    v-model:visible="visible"
    placement="bottom-end"
    trigger="click"
    width="min(356px, calc(100vw - 24px))"
    :show-arrow="false"
    :popper-style="{
      padding: '0',
      borderRadius: '14px',
      overflow: 'hidden',
      boxShadow: 'var(--wb-shadow-pop)',
      background: 'var(--el-bg-color-overlay)',
    }"
  >
    <template #reference>
      <el-badge :value="store.unread" :hidden="!store.hasUnread" :max="99" class="notify-badge">
        <ActionButton
          :title="t('topBar.notifications')"
          :aria-label="t('topBar.notifications')"
          @click="handleClick"
        >
          <el-icon class="bell-icon"><Bell /></el-icon>
          <span v-if="showLabel" class="bell-label">{{ bellLabel }}</span>
        </ActionButton>
      </el-badge>
    </template>

    <div class="notify-panel">
      <header class="notify-head">
        <div class="notify-heading">
          <strong>{{ t('topBar.notifications') }}</strong>
          <span class="notify-count">{{ store.unread }} {{ t('notify.unread') }}</span>
          <span
            class="notify-live"
            :class="{ 'is-idle': !store.realtime }"
            role="img"
            :aria-label="liveLabel"
            :title="liveLabel"
          ></span>
        </div>
        <el-button link type="primary" size="small" :disabled="!store.hasUnread" @click="onMarkAll">
          {{ t('notify.markAll') }}
        </el-button>
      </header>

      <div class="notify-list">
        <el-empty v-if="!recentItems.length" :description="t('notify.empty')" :image-size="56" />
        <button
          v-for="item in recentItems"
          :key="item.id"
          type="button"
          class="notify-item"
          :class="{ 'is-unread': !item.read }"
          @click="onOpenItem(item)"
        >
          <span class="notify-icon" :class="`tone-${notificationTone(item)}`" aria-hidden="true">
            <el-icon><component :is="iconOf(item)" /></el-icon>
          </span>
          <span class="notify-item-body">
            <strong class="notify-item-title">{{ item.title }}</strong>
            <small class="notify-item-content">{{ item.content }}</small>
            <time class="notify-item-time" :datetime="item.createTime">{{ formatTime(item.createTime) }}</time>
          </span>
          <i
            v-if="!item.read"
            class="unread-dot"
            role="img"
            :aria-label="t('notify.unread')"
            :title="t('notify.unread')"
          ></i>
        </button>
      </div>

      <footer class="notify-foot">
        <button type="button" class="view-all" @click="onViewAll">
          <span>{{ t('notify.viewAll') }}</span>
          <el-icon><ArrowRight /></el-icon>
        </button>
      </footer>
    </div>
  </el-popover>
</template>

<style lang="scss" scoped>
.notify-badge {
  display: inline-flex;
}

.bell-icon {
  font-size: 17px;
}

.bell-label {
  margin-left: 6px;
  font-size: 13px;
  white-space: nowrap;
}

.notify-panel {
  display: flex;
  flex-direction: column;
  min-width: 0;
  color: var(--el-text-color-regular);
}

.notify-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 12px 14px 10px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.notify-heading {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;

  strong {
    color: var(--el-text-color-primary);
    font-size: 14px;
    font-weight: 600;
    white-space: nowrap;
  }
}

.notify-count {
  color: var(--el-text-color-secondary);
  font-size: 12px;
  white-space: nowrap;
}

.notify-live {
  width: 6px;
  height: 6px;
  flex: none;
  border-radius: 50%;
  background: var(--el-color-success);

  &.is-idle {
    background: var(--el-color-warning);
  }
}

.notify-head :deep(.el-button) {
  height: auto;
  margin-left: 0;
  padding: 0;
  font-size: 12px;
  font-weight: 500;
}

.notify-list {
  display: flex;
  flex-direction: column;
  max-height: 400px;
  overflow-y: auto;

  :deep(.el-empty) {
    padding: 24px 0;
  }
}

.notify-item {
  position: relative;
  display: flex;
  align-items: flex-start;
  gap: 10px;
  width: 100%;
  padding: 11px 28px 11px 13px;
  border: 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: transparent;
  color: inherit;
  font-family: inherit;
  text-align: left;
  cursor: pointer;
  transition: background-color 0.15s;

  &:last-child {
    border-bottom: 0;
  }

  &:hover {
    background: var(--el-fill-color-light);
  }

  &.is-unread {
    background: color-mix(in srgb, var(--el-color-primary-light-9) 42%, var(--el-bg-color));
  }

  &.is-unread:hover {
    background: var(--el-color-primary-light-9);
  }

  &:focus-visible {
    outline: 2px solid var(--wb-focus-ring);
    outline-offset: -2px;
  }
}

.notify-icon {
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  border-radius: 9px;
  background: var(--el-color-info-light-9);
  color: var(--el-color-info);
  font-size: 15px;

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

.notify-item-body {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
}

.notify-item-title {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
  line-height: 1.45;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.notify-item-content {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.5;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.notify-item-time {
  color: var(--el-text-color-placeholder);
  font-size: 11px;
  line-height: 1.5;
}

.unread-dot {
  position: absolute;
  top: 17px;
  right: 13px;
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: var(--el-color-primary);
}

.notify-foot {
  padding: 5px;
  border-top: 1px solid var(--el-border-color-lighter);
  background: var(--el-fill-color-lighter);
}

.view-all {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  width: 100%;
  height: 36px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-color-primary);
  font-family: inherit;
  font-size: 12px;
  font-weight: 550;
  cursor: pointer;

  &:hover {
    background: var(--el-bg-color);
  }

  &:focus-visible {
    outline: 2px solid var(--wb-focus-ring);
    outline-offset: 2px;
  }
}
</style>
