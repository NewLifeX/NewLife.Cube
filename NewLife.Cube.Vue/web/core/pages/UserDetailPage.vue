<!--
  用户详情 — 管理员查看指定用户的资料摘要与关联信息。

  入口：/Admin/User/Detail?Id={id} 或 /Admin/User/Detail/{id}；顶部 UserNav 负责在资料详情、
  关联账号、令牌、OAuth 日志、操作日志、通知记录之间切换。关联维度优先读取
  `/Admin/User/meta` 的 ui.userCard，旧后端缺省时使用内置回退。
-->
<script setup lang="ts">
import { computed, ref, watch, type Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { useRoute, useRouter } from 'vue-router';
import {
  ArrowLeft,
  Bell,
  Clock,
  Document,
  Key,
  Link as LinkIcon,
  Lock,
  Monitor,
  Refresh,
  User,
} from '@element-plus/icons-vue';
import { getConfig } from '@newlifex/cube-vue/core/configure';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import { page as pageApi } from '@newlifex/cube-vue/core/utils/request';
import { normalizePageMeta } from '@newlifex/cube-vue/core/utils/fieldMeta';
import { buildColumnViews, cellRawValue, cellText, formatTimeSpanCell } from '@newlifex/cube-vue/core/components/CubeTable/cubeTable.logic';
import { formatCellDateTime, isMinDateTime } from '@newlifex/cube-vue/core/engine/logic';
import { getValueByKey, normalizeMenuUrl } from '@newlifex/cube-vue/core/utils/url';
import { parseUserId } from '@newlifex/cube-vue/core/utils/userNav';
import {
  USER_CARD_TITLE_KEYS,
  buildRelationQuery,
  resolveUserCard,
  type UserCardRelation,
} from '@newlifex/cube-vue/core/utils/userCard';
import CubeTable from '@newlifex/cube-vue/core/components/CubeTable/CubeTable.vue';

defineOptions({ name: 'UserDetailPage' });

type DetailError = 'invalid' | 'notfound' | 'failed' | null;

const route = useRoute();
const router = useRouter();
const { t } = useI18n();
const userStore = useUserStore();

const loading = ref(false);
const error = ref<DetailError>(null);
const metaData = ref<Record<string, unknown> | null>(null);
const detail = ref<Record<string, unknown> | null>(null);
const activeTab = ref('basic');
const avatarError = ref(false);
let loadSeq = 0;

const style = computed(() => (getConfig().router?.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal'));
const userListPath = computed(() => normalizeMenuUrl('/Admin/User', style.value));

const userId = computed(() => {
  const fromParam = parseUserId(route.params.id);
  if (fromParam) return fromParam;
  return parseUserId(route.query.Id) || parseUserId(route.query.id);
});

const normalizedMeta = computed(() => normalizePageMeta(metaData.value as never));
const detailColumns = computed(() =>
  buildColumnViews(normalizedMeta.value.detailFields, null, { showKeyColumn: true }),
);
const userCard = computed(() =>
  resolveUserCard((metaData.value?.ui as Record<string, unknown> | undefined) ?? null),
);

const RELATION_ICONS: Record<string, Component> = {
  binds: LinkIcon,
  tokens: Key,
  sessions: Monitor,
  logs: Document,
  oauth: Clock,
  notices: Bell,
};

const userCardTitle = computed(() => {
  const source = detail.value ?? {};
  return String(
    getValueByKey(source, userCard.value.titleField) ??
      getValueByKey(source, 'Name') ??
      t('userNav.userFallback', { id: userId.value }),
  ).trim();
});

const userCardSubtitle = computed(() => {
  const source = detail.value ?? {};
  return String(getValueByKey(source, userCard.value.subtitleField) ?? '').trim();
});

const avatarUrl = computed(() => {
  const raw = String(getValueByKey(detail.value ?? {}, userCard.value.avatarField) ?? '').trim();
  if (/^https?:\/\//i.test(raw) || raw.startsWith('/') || raw.startsWith('data:')) return raw;
  return userId.value ? `/Cube/Avatar/${userId.value}` : '';
});

const avatarInitial = computed(() => Array.from(userCardTitle.value.trim())[0]?.toUpperCase() || '?');
const enabled = computed(() => Boolean(getValueByKey(detail.value ?? {}, 'Enable')));
const online = computed(() => Boolean(getValueByKey(detail.value ?? {}, 'Online')));

const roleText = computed(() => {
  const source = detail.value ?? {};
  return String(getValueByKey(source, 'RoleNames') || getValueByKey(source, 'RoleName') || '').trim();
});

const departmentText = computed(() => String(getValueByKey(detail.value ?? {}, 'DepartmentName') ?? '').trim());
const accountText = computed(() => String(getValueByKey(detail.value ?? {}, 'Name') ?? '').trim());

const isSelf = computed(() => {
  const currentId = parseUserId(userStore.userInfo?.id);
  return currentId > 0 && currentId === userId.value;
});

/** 顶部统计：只读取详情接口真实字段，未填写时显示占位符。 */
const stats = computed(() => {
  const source = detail.value ?? {};
  const onlineField = normalizedMeta.value.detailFields.find(
    (field) => field.name.toLowerCase() === 'onlinetime',
  );
  const onlineRaw = getValueByKey(source, 'OnlineTime');
  const onlineValue = onlineField && onlineRaw != null && Number.isFinite(Number(onlineRaw))
    ? formatTimeSpanCell(onlineField, onlineRaw)
    : '';
  return [
    { key: 'logins', label: t('userDetail.logins'), value: String(getValueByKey(source, 'Logins') ?? '-') },
    {
      key: 'lastLogin',
      label: t('userDetail.lastLogin'),
      value: formatCellDateTime(getValueByKey(source, 'LastLogin'), 'datetime') || '-',
    },
    {
      key: 'registerTime',
      label: t('userDetail.registerTime'),
      value: formatCellDateTime(getValueByKey(source, 'RegisterTime'), 'datetime') || '-',
    },
    { key: 'onlineTime', label: t('userDetail.onlineTime'), value: onlineValue || '-' },
  ];
});

/** 基本资料：按详情字段渲染，过滤头像（已在页头展示）与空值/默认值噪音。 */
const basicItems = computed(() => {
  const source = detail.value ?? {};
  return detailColumns.value
    .filter((column) => column.key.toLowerCase() !== 'avatar')
    .map((column) => {
      const raw = cellRawValue(source, column);
      return {
        key: column.key,
        label: column.label,
        raw,
        text: cellText(column, raw, { row: source }) || '—',
      };
    })
    .filter((item) => {
      if (item.raw === null || item.raw === undefined || item.raw === '') return false;
      if (/^ex\d+$/i.test(item.key) && Number(item.raw) === 0) return false;
      if (/^age$/i.test(item.key) && Number(item.raw) === 0) return false;
      if (/^birthday$/i.test(item.key) && isMinDateTime(item.raw)) return false;
      if (/^registertime$/i.test(item.key) && isMinDateTime(item.raw)) return false;
      return true;
    });
});

const relationTabs = computed(() => userCard.value.relations.filter((item) => item.key !== 'basic'));
const activeRelation = computed<UserCardRelation | undefined>(() =>
  relationTabs.value.find((item) => item.key === activeTab.value),
);

function relationTitle(relation: UserCardRelation): string {
  const key = USER_CARD_TITLE_KEYS[relation.key];
  return key ? t(key) : relation.title || relation.key;
}

function relationIcon(relation: UserCardRelation): Component {
  return RELATION_ICONS[relation.key] ?? Document;
}

function relationQuery(relation: UserCardRelation): Record<string, string> {
  return buildRelationQuery(relation, userId.value);
}

function selectTab(key: string): void {
  if (key !== 'basic' && !relationTabs.value.some((item) => item.key === key)) return;
  activeTab.value = key;
  const query = { ...(route.query as Record<string, string | string[]>) };
  if (key === 'basic') delete query.tab;
  else query.tab = key;
  router.replace({ path: route.path, query }).catch(() => {});
}

function readInitialTab(): void {
  const requested = typeof route.query.tab === 'string' ? route.query.tab : 'basic';
  activeTab.value =
    requested === 'basic' || relationTabs.value.some((item) => item.key === requested)
      ? requested
      : 'basic';
}

function goBack(): void {
  router.push(userListPath.value).catch(() => {});
}

function goAccount(): void {
  router.push('/profile').catch(() => {});
}

function goSecurity(): void {
  router.push('/profile/security').catch(() => {});
}

async function load(): Promise<void> {
  const seq = ++loadSeq;
  detail.value = null;
  metaData.value = null;
  error.value = null;
  avatarError.value = false;
  if (!userId.value) {
    error.value = 'invalid';
    return;
  }

  loading.value = true;
  try {
    const [metaRes, detailRes] = await Promise.all([
      pageApi.getPage('/Admin/User'),
      pageApi.getDetail<Record<string, unknown>>('/Admin/User', userId.value),
    ]);
    if (seq !== loadSeq) return;
    metaData.value = ((metaRes as unknown as { data?: Record<string, unknown> })?.data ??
      null) as Record<string, unknown> | null;
    const payload = ((detailRes as unknown as { data?: Record<string, unknown> })?.data ??
      detailRes ??
      null) as Record<string, unknown> | null;
    if (!payload) {
      error.value = 'notfound';
      return;
    }
    detail.value = payload;
    readInitialTab();
  } catch (err: unknown) {
    if (seq !== loadSeq) return;
    const status = (err as { response?: { status?: number }; status?: number })?.response?.status ??
      (err as { status?: number })?.status;
    error.value = status === 404 ? 'notfound' : 'failed';
  } finally {
    if (seq === loadSeq) loading.value = false;
  }
}

watch(
  () => [route.params.id, route.query.Id, route.query.id],
  () => void load(),
  { immediate: true },
);

watch(
  () => [route.query.tab, relationTabs.value.map((item) => item.key).join(',')],
  () => readInitialTab(),
);
</script>

<template>
  <div v-loading="loading" class="user-detail-page">
    <header class="page-heading">
      <div class="page-heading-copy">
        <div class="page-kicker">{{ t('userDetail.title') }}</div>
        <h1 class="page-title">{{ userCardTitle || t('userDetail.title') }}</h1>
        <p v-if="userCardSubtitle" class="page-subtitle">@{{ userCardSubtitle }}</p>
      </div>
      <div class="page-actions">
        <el-button data-testid="user-detail-back" @click="goBack">
          <el-icon><ArrowLeft /></el-icon>
          <span>{{ t('userDetail.back') }}</span>
        </el-button>
        <template v-if="isSelf">
          <el-button @click="goAccount">{{ t('userDetail.openAccount') }}</el-button>
          <el-button type="primary" @click="goSecurity">
            <el-icon><Lock /></el-icon>
            <span>{{ t('userDetail.openSecurity') }}</span>
          </el-button>
        </template>
      </div>
    </header>

    <section v-if="!loading && error" class="user-detail-state" data-testid="user-detail-error">
      <el-result
        :icon="error === 'notfound' ? 'warning' : 'error'"
        :title="
          error === 'invalid'
            ? t('userDetail.invalidId')
            : error === 'notfound'
              ? t('userDetail.notFound')
              : t('userDetail.loadFailed')
        "
      >
        <template #extra>
          <el-button v-if="error !== 'invalid'" type="primary" @click="load">
            <el-icon><Refresh /></el-icon>
            <span>{{ t('userDetail.retry') }}</span>
          </el-button>
          <el-button @click="goBack">{{ t('userDetail.back') }}</el-button>
        </template>
      </el-result>
    </section>

    <template v-else-if="detail">
      <section class="account-card user-detail-hero">
        <div class="user-detail-identity">
          <span class="user-detail-avatar">
            <img
              v-if="avatarUrl && !avatarError"
              :src="avatarUrl"
              :alt="userCardTitle"
              @error="avatarError = true"
            />
            <span v-else aria-hidden="true">{{ avatarInitial }}</span>
          </span>
          <div class="user-detail-identity-copy">
            <div class="user-detail-name-row">
              <h2>{{ userCardTitle }}</h2>
              <span class="user-detail-status" :class="enabled ? 'success' : 'muted'">
                <i></i>{{ enabled ? t('profile.enabled') : t('profile.disabled') }}
              </span>
              <span class="user-detail-status" :class="online ? 'success' : 'muted'">
                <i></i>{{ online ? t('profile.online') : t('profile.offline') }}
              </span>
            </div>
            <p class="user-detail-meta">
              <span v-if="accountText">@{{ accountText }}</span>
              <span v-if="roleText">{{ roleText }}</span>
              <span v-if="departmentText">{{ departmentText }}</span>
            </p>
          </div>
        </div>
        <dl class="user-detail-stats">
          <div v-for="item in stats" :key="item.key">
            <dt>{{ item.label }}</dt>
            <dd :title="item.value">{{ item.value }}</dd>
          </div>
        </dl>
      </section>

      <section class="account-card user-detail-panel">
        <div class="user-detail-tabs" role="tablist" :aria-label="t('userDetail.relations')">
          <button
            type="button"
            role="tab"
            class="user-detail-tab"
            :class="{ 'is-active': activeTab === 'basic' }"
            :aria-selected="activeTab === 'basic'"
            data-user-detail-tab="basic"
            @click="selectTab('basic')"
          >
            <el-icon><User /></el-icon>
            <span>{{ t('userDetail.basic') }}</span>
          </button>
          <button
            v-for="relation in relationTabs"
            :key="relation.key"
            type="button"
            role="tab"
            class="user-detail-tab"
            :class="{ 'is-active': activeTab === relation.key }"
            :aria-selected="activeTab === relation.key"
            :data-user-detail-tab="relation.key"
            @click="selectTab(relation.key)"
          >
            <el-icon><component :is="relationIcon(relation)" /></el-icon>
            <span>{{ relationTitle(relation) }}</span>
          </button>
        </div>

        <div v-if="activeTab === 'basic'" class="user-detail-basic" data-testid="user-detail-basic">
          <h2 class="user-detail-section-title">{{ t('userDetail.basic') }}</h2>
          <div v-if="basicItems.length" class="user-detail-grid">
            <div v-for="item in basicItems" :key="item.key" class="user-detail-field">
              <span>{{ item.label }}</span>
              <strong :title="item.text">{{ item.text }}</strong>
            </div>
          </div>
          <el-empty v-else :description="t('userDetail.noRelations')" :image-size="80" />
        </div>

        <div v-else-if="activeRelation" class="user-detail-relation">
          <div class="user-detail-relation-head">
            <h2 class="user-detail-section-title">{{ relationTitle(activeRelation) }}</h2>
            <span class="user-detail-relation-count">#{{ userId }}</span>
          </div>
          <CubeTable
            :key="`${activeRelation.key}-${userId}`"
            :route-path="activeRelation.entity"
            :query-params="() => relationQuery(activeRelation!)"
            :show-add="false"
            :show-batch-delete="false"
            :show-import="false"
            :show-export="false"
            :show-advanced="false"
            :page-identity="false"
            :columns-storage-key="`user-detail-${activeRelation.key}`"
          />
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped lang="scss">
.user-detail-page {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-width: 0;
}

.page-heading {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.page-heading-copy {
  min-width: 0;
}

.page-kicker {
  margin-bottom: 4px;
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 650;
  letter-spacing: 0.08em;
}

.page-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 24px;
  font-weight: 650;
  line-height: 1.3;
  letter-spacing: -0.01em;
  word-break: break-word;
}

.page-subtitle {
  margin: 4px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.page-actions {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}

.account-card {
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.user-detail-state {
  padding: 12px 0;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
}

.user-detail-hero {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
  flex-wrap: wrap;
  padding: 18px 20px;
}

.user-detail-identity {
  display: flex;
  align-items: center;
  gap: 14px;
  min-width: 0;
  flex: 1 1 260px;
}

.user-detail-avatar {
  display: inline-grid;
  place-items: center;
  width: 64px;
  height: 64px;
  flex: none;
  overflow: hidden;
  border-radius: 18px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 24px;
  font-weight: 650;

  img {
    width: 100%;
    height: 100%;
    object-fit: cover;
  }
}

.user-detail-identity-copy {
  min-width: 0;
}

.user-detail-name-row {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;

  h2 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 20px;
    font-weight: 650;
    line-height: 1.35;
    word-break: break-word;
  }
}

.user-detail-status {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 22px;
  padding: 0 8px;
  border-radius: 999px;
  font-size: 10.5px;
  white-space: nowrap;

  i {
    width: 5px;
    height: 5px;
    border-radius: 50%;
    background: currentColor;
  }

  &.success {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }

  &.muted {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-secondary);
  }
}

.user-detail-meta {
  display: flex;
  flex-wrap: wrap;
  gap: 4px 12px;
  margin: 5px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.user-detail-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(112px, 1fr));
  gap: 8px;
  margin: 0;
  flex: 0 1 680px;

  > div {
    min-width: 0;
    padding: 10px 12px;
    border-radius: 12px;
    background: var(--el-fill-color-light);
  }

  dt {
    margin-bottom: 3px;
    color: var(--el-text-color-secondary);
    font-size: 10.5px;
    white-space: nowrap;
  }

  dd {
    overflow: hidden;
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 13px;
    font-weight: 650;
    font-variant-numeric: tabular-nums;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}

.user-detail-panel {
  min-width: 0;
  padding: 0 18px 18px;
}

.user-detail-tabs {
  display: flex;
  gap: 2px;
  margin: 0 -4px;
  padding: 10px 4px 8px;
  overflow-x: auto;
  border-bottom: 1px solid var(--el-border-color-lighter);
  scrollbar-width: none;

  &::-webkit-scrollbar {
    display: none;
  }
}

.user-detail-tab {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 36px;
  flex: none;
  padding: 0 12px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: var(--el-text-color-regular);
  font-family: inherit;
  font-size: 12.5px;
  cursor: pointer;
  white-space: nowrap;

  &:hover {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
  }

  &.is-active {
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
    font-weight: 650;
  }

  &:focus-visible {
    outline: 2px solid var(--el-color-primary);
    outline-offset: 1px;
  }
}

.user-detail-basic {
  padding-top: 16px;
}

.user-detail-section-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 650;
}

.user-detail-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 1px;
  margin-top: 14px;
  overflow: hidden;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-border-color-lighter);
}

.user-detail-field {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
  padding: 11px 13px;
  background: var(--el-bg-color);

  span {
    color: var(--el-text-color-secondary);
    font-size: 10.5px;
  }

  strong {
    overflow: hidden;
    color: var(--el-text-color-primary);
    font-size: 12.5px;
    font-weight: 550;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}

.user-detail-relation {
  display: flex;
  flex-direction: column;
  gap: 12px;
  min-width: 0;
  height: 62vh;
  min-height: 460px;
  padding-top: 16px;
}

.user-detail-relation-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  flex: none;
}

.user-detail-relation-count {
  display: inline-flex;
  align-items: center;
  height: 22px;
  padding: 0 8px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  font-variant-numeric: tabular-nums;
}

@media (max-width: 760px) {
  .page-heading {
    align-items: flex-start;
  }

  .user-detail-hero {
    padding: 15px;
  }

  .user-detail-panel {
    padding: 0 12px 12px;
  }

  .user-detail-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
