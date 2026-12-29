<script setup lang="ts">
/**
 * 工作台内容卡主体
 *
 * 按后端 Widget 名称 / 类型渲染：Profile（个人信息）、QuickLink（快捷入口）、
 * LoginLog（最近登录与在线用户）、Kv（系统信息等键值卡），其余对象型数据走信息表兜底。
 * 后端可能返回 HTML 片段（如系统信息的“更多信息”链接），这里只解析 href / text，
 * 不使用 v-html，避免把服务端字符串直接当 HTML 注入。
 */
import { computed, ref, type Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { Check, TopRight, User } from '@element-plus/icons-vue';
import { getConfig } from '../../configure';
import { type RouteNamingStyle, normalizeMenuUrl } from '../../utils/url';
import type {
  LoginLogWidgetData,
  QuickLinkWidgetData,
  WorkbenchProfile,
  WorkbenchQuickLink,
  WorkbenchWidget,
} from '../../types/workbench';
import { iconForQuickLink } from './icons';
import {
  asRecord,
  extractLink,
  formatCell,
  getWorkbenchFieldLabel,
  isExternalLink,
  normalizeRoles,
} from './widget';
import { getWorkbenchWidgetRenderer } from './widgetRegistry';

defineOptions({ name: 'WorkbenchWidgetBody' });

interface Props {
  /** 内容卡元数据与数据 */
  widget: WorkbenchWidget;
}

const props = defineProps<Props>();

const { t } = useI18n();
const customRenderer = computed(() => getWorkbenchWidgetRenderer(props.widget.name));

const payload = computed(() => asRecord(props.widget.data));
const profile = computed(() => payload.value as WorkbenchProfile);
const profileName = computed(() => profile.value.displayName || profile.value.name || '-');
const profileInitial = computed(() => (Array.from(profileName.value)[0] || '?').toUpperCase());
const roles = computed(() => normalizeRoles(profile.value.roleNames));
const roleText = computed(() => roles.value.join(' / '));
const profileOnline = computed(() => profile.value.online === true);

const quickLinks = computed<WorkbenchQuickLink[]>(() => {
  const data = payload.value as QuickLinkWidgetData;
  if (!Array.isArray(data.links)) return [];

  const style: RouteNamingStyle =
    getConfig().router?.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  return data.links
    .filter((item) => item?.url)
    .map((item) => ({ ...item, url: normalizeMenuUrl(item.url, style) }));
});

const QUICK_TONES = ['blue', 'green', 'cyan', 'purple', 'orange', 'red'];

function quickTone(index: number): string {
  return `wb-tone-${QUICK_TONES[index % QUICK_TONES.length]}`;
}

function quickIcon(link: WorkbenchQuickLink): Component {
  return iconForQuickLink(link);
}

const loginLog = computed(() => payload.value as LoginLogWidgetData);
const logins = computed(() => (Array.isArray(loginLog.value.logins) ? loginLog.value.logins : []));
const onlines = computed(() => (Array.isArray(loginLog.value.onlines) ? loginLog.value.onlines : []));

/** 登录与在线两个子列表 */
type ActivityTab = 'logins' | 'onlines';

interface ActivityRow {
  key: string;
  name: string;
  meta: string;
  time: string;
  online: boolean;
}

const activeTab = ref<ActivityTab>('logins');
const loginRows = computed<ActivityRow[]>(() =>
  logins.value.map((item, index) => ({
    key: `login-${index}`,
    name: item.userName || '-',
    meta: [item.action, item.createIP].filter((part): part is string => Boolean(part)).join(' · ') || '-',
    time: item.createTime || '-',
    online: index === 0,
  })),
);
const onlineRows = computed<ActivityRow[]>(() =>
  onlines.value.map((item, index) => ({
    key: `online-${index}`,
    name: item.name || '-',
    meta: item.oAuthProvider || t('workbench.localLogin'),
    time: item.createTime || '-',
    online: true,
  })),
);
const activityRows = computed(() => (activeTab.value === 'logins' ? loginRows.value : onlineRows.value));
const activityEmptyText = computed(() =>
  activeTab.value === 'logins' ? t('workbench.noLoginLog') : t('workbench.noOnlineUser'),
);

interface KvRow {
  key: string;
  label: string;
  text: string;
  link: { href: string; text: string } | null;
}

const valueRows = computed<KvRow[]>(() =>
  Object.entries(payload.value).map(([key, value]) => ({
    key,
    label: getWorkbenchFieldLabel(key, (messageKey) => t(messageKey)),
    text: formatCell(value),
    link: extractLink(value),
  })),
);
const textRows = computed(() => valueRows.value.filter((row) => !row.link));
const linkRows = computed(() => valueRows.value.flatMap((row) => (row.link ? [{ key: row.key, link: row.link }] : [])));

const plainText = computed(() => {
  const data = props.widget.data;
  if (data === null || data === undefined || data === '') return '';
  if (typeof data === 'object') return Array.isArray(data) ? formatCell(data) : '';

  return formatCell(data);
});
</script>

<template>
  <div class="wb-body">
    <!-- 业务注册部件 -->
    <template v-if="customRenderer">
      <component :is="customRenderer" :widget="widget" :data="widget.data" />
    </template>

    <!-- 个人信息 -->
    <template v-else-if="widget.name === 'Profile'">
      <div class="wb-profile">
        <div class="wb-profile-head">
          <el-avatar :size="44" class="wb-profile-avatar">{{ profileInitial }}</el-avatar>
          <div class="wb-profile-title">
            <div class="wb-profile-name">{{ profileName }}</div>
            <p v-if="roleText" class="wb-profile-role" data-cy="profile-roles">{{ roleText }}</p>
          </div>
          <span class="wb-presence" :class="profileOnline ? 'is-online' : 'is-offline'" data-cy="profile-presence">
            <i class="wb-presence-dot" aria-hidden="true"></i>
            <span>{{ profileOnline ? t('workbench.online') : t('workbench.offline') }}</span>
          </span>
        </div>

        <dl class="wb-profile-stats">
          <div class="wb-profile-stat">
            <dt>{{ t('workbench.loginCount') }}</dt>
            <dd>{{ profile.logins ?? 0 }}</dd>
          </div>
          <div class="wb-profile-stat">
            <dt>{{ t('workbench.lastLogin') }}</dt>
            <dd>{{ profile.lastLogin || '-' }}</dd>
          </div>
          <div class="wb-profile-stat">
            <dt>{{ t('workbench.loginIP') }}</dt>
            <dd>{{ profile.lastLoginIP || '-' }}</dd>
          </div>
          <div class="wb-profile-stat">
            <dt>{{ t('workbench.registerTime') }}</dt>
            <dd>{{ profile.registerTime || '-' }}</dd>
          </div>
        </dl>

        <router-link class="wb-profile-action" to="/profile">
          <span>{{ t('userMenu.profile') }}</span>
          <el-icon :size="12" aria-hidden="true"><TopRight /></el-icon>
        </router-link>
      </div>
    </template>

    <!-- 快捷入口 -->
    <template v-else-if="widget.name === 'QuickLink'">
      <div v-if="quickLinks.length" class="wb-links">
        <router-link
          v-for="(link, index) in quickLinks"
          :key="`${link.url}-${index}`"
          :to="link.url"
          class="wb-quick-link wb-link"
          :class="quickTone(index)"
        >
          <span class="wb-quick-icon" aria-hidden="true">
            <el-icon :size="13"><component :is="quickIcon(link)" /></el-icon>
          </span>
          <span class="wb-quick-name" :title="link.name">{{ link.name }}</span>
        </router-link>
      </div>
      <el-empty v-else :image-size="48" :description="t('workbench.noQuickLink')" />
    </template>

    <!-- 最近登录 / 在线用户 -->
    <template v-else-if="widget.name === 'LoginLog'">
      <div class="wb-loginlog">
        <div class="wb-tabs" role="tablist">
          <button
            type="button"
            role="tab"
            class="wb-tab"
            :class="{ 'is-active': activeTab === 'logins' }"
            :aria-selected="activeTab === 'logins'"
            data-cy="workbench-tab-logins"
            @click="activeTab = 'logins'"
          >
            <span>{{ t('workbench.recentLogins') }}</span>
            <span class="wb-tab-count">{{ loginRows.length }}</span>
          </button>
          <button
            type="button"
            role="tab"
            class="wb-tab"
            :class="{ 'is-active': activeTab === 'onlines' }"
            :aria-selected="activeTab === 'onlines'"
            data-cy="workbench-tab-onlines"
            @click="activeTab = 'onlines'"
          >
            <span>{{ t('workbench.onlineUsers') }}</span>
            <span class="wb-tab-count">{{ onlineRows.length }}</span>
          </button>
        </div>

        <ul v-if="activityRows.length" class="wb-activity-list" role="tabpanel">
          <li v-for="row in activityRows" :key="row.key" class="wb-activity-row">
            <span class="wb-activity-mark" :class="{ 'is-online': row.online }">
              <el-icon :size="13" aria-hidden="true">
                <component :is="row.online ? Check : User" />
              </el-icon>
            </span>
            <div class="wb-activity-main">
              <strong>{{ row.name }}</strong>
              <span>{{ row.meta }}</span>
            </div>
            <time class="wb-activity-time">{{ row.time }}</time>
          </li>
        </ul>
        <el-empty v-else :image-size="40" :description="activityEmptyText" />
      </div>
    </template>

    <!-- 键值卡 / 通用对象卡 -->
    <template v-else-if="textRows.length || linkRows.length">
      <dl v-if="textRows.length" class="wb-info-list">
        <div v-for="row in textRows" :key="row.key" class="wb-info-row">
          <dt>{{ row.label }}</dt>
          <dd>{{ row.text }}</dd>
        </div>
      </dl>

      <div v-if="linkRows.length" class="wb-info-links">
        <template v-for="row in linkRows" :key="row.key">
          <a
            v-if="isExternalLink(row.link.href)"
            :href="row.link.href"
            target="_blank"
            rel="noopener noreferrer"
            class="wb-info-link"
          >
            <span>{{ row.link.text }}</span>
          </a>
          <router-link v-else :to="row.link.href" class="wb-info-link">
            <span>{{ row.link.text }}</span>
          </router-link>
        </template>
      </div>
    </template>

    <p v-else-if="plainText" class="wb-text">{{ plainText }}</p>
    <el-empty v-else :image-size="48" :description="t('grid.empty')" />
  </div>
</template>

<style lang="scss" scoped>
@use './tones';

.wb-body {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
}

/* ── 个人信息 ── */
.wb-profile {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-width: 0;
}

.wb-profile-head {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
  margin-bottom: 12px;
}

.wb-profile-avatar {
  flex: none;
  background: var(--wb-avatar-admin-bg);
  color: var(--wb-avatar-admin-ink);
  font-size: 18px;
  font-weight: 600;
}

.wb-profile-title {
  flex: 1;
  min-width: 0;
}

.wb-profile-name {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 600;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-profile-role {
  margin: 2px 0 0;
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-presence {
  display: inline-flex;
  flex: none;
  align-items: center;
  gap: 5px;
  padding: 3px 8px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 11px;
  font-weight: 600;
  line-height: 1.3;
  white-space: nowrap;
}

.wb-presence-dot {
  flex: none;
  width: 6px;
  height: 6px;
  border-radius: 50%;
  background: currentColor;
}

.wb-presence.is-online {
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
}

.wb-presence.is-offline {
  background: var(--el-fill-color);
  color: var(--el-text-color-secondary);
}

.wb-profile-stats {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  margin: 0 0 12px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.wb-profile-stat {
  min-width: 0;
  padding: 8px 10px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.wb-profile-stat:nth-child(odd) {
  padding-left: 0;
  border-right: 1px solid var(--el-border-color-lighter);
}

.wb-profile-stat:nth-child(even) {
  padding-right: 0;
}

.wb-profile-stat dt {
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.4;
}

.wb-profile-stat dd {
  margin: 3px 0 0;
  color: var(--el-text-color-primary);
  font-size: 12.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  line-height: 1.45;
  overflow-wrap: anywhere;
}

.wb-profile-action {
  display: flex;
  flex: none;
  align-items: center;
  justify-content: center;
  gap: 5px;
  width: 100%;
  min-height: 31px;
  margin-top: auto;
  padding: 6px 10px;
  border: 1px solid var(--el-border-color);
  border-radius: 8px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 11px;
  text-decoration: none;
  box-sizing: border-box;
  transition:
    border-color 0.15s,
    color 0.15s,
    background-color 0.15s;
}

.wb-profile-action:hover {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

/* ── 快捷入口 ── */
.wb-links {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 7px;
}

.wb-quick-link {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  min-height: 37px;
  padding: 4px 8px;
  border: 1px solid transparent;
  border-radius: 10px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 12px;
  text-decoration: none;
  box-sizing: border-box;
  transition:
    background-color 0.15s,
    border-color 0.15s,
    color 0.15s;
}

.wb-quick-link:hover {
  border-color: var(--el-border-color-dark);
  background: var(--el-bg-color);
  color: var(--el-text-color-primary);
}

.wb-quick-icon {
  display: grid;
  flex: none;
  place-items: center;
  width: 25px;
  height: 25px;
  border-radius: 8px;
  background: var(--wb-tone-soft);
  color: var(--wb-tone-color);
}

.wb-quick-name {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

/* ── 最近登录 / 在线用户 ── */
.wb-loginlog {
  display: flex;
  flex: 1 1 auto;
  flex-direction: column;
  min-width: 0;
}

.wb-tabs {
  display: inline-flex;
  align-self: flex-start;
  gap: 2px;
  margin-bottom: 8px;
  padding: 2px;
  border-radius: 9px;
  background: var(--el-fill-color-light);
}

.wb-tab {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 24px;
  padding: 0 9px;
  border: 0;
  border-radius: 7px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font: inherit;
  font-size: 11px;
  font-weight: 500;
  cursor: pointer;
  white-space: nowrap;
}

.wb-tab:hover {
  color: var(--el-text-color-primary);
}

.wb-tab.is-active {
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
  color: var(--el-text-color-primary);
}

.wb-tab-count {
  color: var(--el-text-color-placeholder);
  font-size: 10px;
  font-variant-numeric: tabular-nums;
}

.wb-activity-list {
  display: flex;
  flex-direction: column;
  margin: 0;
  padding: 0;
  list-style: none;
}

.wb-activity-row {
  display: flex;
  align-items: center;
  gap: 9px;
  min-height: 45px;
  padding: 5px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
  box-sizing: border-box;
}

.wb-activity-row:last-child {
  border-bottom: 0;
}

.wb-activity-mark {
  display: grid;
  flex: none;
  place-items: center;
  width: 28px;
  height: 28px;
  border: 1px solid var(--el-border-color);
  border-radius: 50%;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
}

.wb-activity-mark.is-online {
  border-color: transparent;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
}

.wb-activity-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
  line-height: 1.35;
}

.wb-activity-main strong {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 12px;
  font-weight: 550;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-activity-main span {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.wb-activity-time {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 10.5px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

/* ── 键值 / 通用对象 ── */
.wb-info-list {
  display: flex;
  flex-direction: column;
  margin: 0;
}

.wb-info-row {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding: 8px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
  font-size: 12px;
  line-height: 1.5;
}

.wb-info-row:last-child {
  border-bottom: 0;
}

.wb-info-row dt {
  flex: none;
  color: var(--el-text-color-secondary);
  white-space: nowrap;
}

.wb-info-row dd {
  min-width: 0;
  margin: 0;
  color: var(--el-text-color-primary);
  font-weight: 500;
  text-align: right;
  overflow-wrap: anywhere;
}

.wb-info-links {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 14px;
  margin-top: auto;
  padding-top: 8px;
}

.wb-info-link {
  display: inline-flex;
  align-items: center;
  gap: 3px;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 550;
  text-decoration: none;
}

.wb-info-link:hover {
  text-decoration: underline;
  text-underline-offset: 3px;
}

.wb-text {
  margin: 0;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.7;
  overflow-wrap: anywhere;
}

.wb-body :deep(.el-empty) {
  padding: 12px 0;
}
</style>
