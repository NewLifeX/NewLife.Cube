<script setup lang="ts">
/**
 * 用户导航（User_Nav）— 新版 Vue 统一壳层中的账户/用户上下文切换条。
 *
 * - 本人账户区：资料 / 安全 / 我的租户；
 * - 系统管理员查看指定用户：资料详情 / 关联账号 / 令牌 / OAuth 日志 / 操作日志 / 通知记录；
 * - 非系统管理员不能通过查询参数切换到他人；目标信息拉取失败只回退为“用户 #编号”。
 *
 * 业务规则在 `utils/userNav.ts`，本组件只负责渲染、目标用户摘要与路由切换。
 */
import { computed, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { RouterLink, useRoute } from 'vue-router';
import {
  ArrowLeft,
  Bell,
  Clock,
  Document,
  Key,
  Link as LinkIcon,
  Lock,
  Monitor,
  OfficeBuilding,
  User,
  UserFilled,
} from '@element-plus/icons-vue';
import type { Component } from 'vue';
import { getConfig } from '@newlifex/cube-vue/core/configure';
import { useUserStore } from '@newlifex/cube-vue/core/stores/user';
import { page as pageApi } from '@newlifex/cube-vue/core/utils/request';
import {
  buildUserNavModel,
  type UserNavIcon,
  type UserNavModel,
} from '@newlifex/cube-vue/core/utils/userNav';
import { normalizeMenuUrl } from '@newlifex/cube-vue/core/utils/url';

defineOptions({ name: 'UserNav' });

const route = useRoute();
const { t } = useI18n();
const userStore = useUserStore();

const ICONS: Record<UserNavIcon, Component> = {
  user: User,
  lock: Lock,
  building: OfficeBuilding,
  link: LinkIcon,
  key: Key,
  monitor: Monitor,
  clock: Clock,
  document: Document,
  bell: Bell,
};

const model = computed<UserNavModel | null>(() =>
  buildUserNavModel({
    path: route.path,
    query: route.query as Record<string, unknown>,
    params: route.params as Record<string, unknown>,
    currentUserId: Number(userStore.userInfo?.id) || 0,
    isSystemAdmin: userStore.userInfo?.isSystemAdmin === true,
    enableTenant: userStore.userInfo?.enableTenant === true,
    routeNamingStyle: getConfig().router?.routeNamingStyle,
  }),
);

const userListPath = computed(() => {
  const style = getConfig().router?.routeNamingStyle === 'kebab' ? 'kebab' : 'pascal';
  return normalizeMenuUrl('/Admin/User', style);
});

const targetUser = ref<Record<string, unknown> | null>(null);
const targetLoading = ref(false);
let targetRequestSeq = 0;

watch(
  () => (model.value?.kind === 'user' ? model.value.targetId : 0),
  async (targetId) => {
    const seq = ++targetRequestSeq;
    targetUser.value = null;
    targetLoading.value = false;
    if (!targetId || model.value?.kind !== 'user') return;

    targetLoading.value = true;
    try {
      const res = (await pageApi.getDetail<Record<string, unknown>>('/Admin/User', targetId)) as unknown as {
        data?: Record<string, unknown>;
      };
      if (seq !== targetRequestSeq) return;
      targetUser.value = res?.data ?? null;
    } catch {
      // 目标摘要只是导航辅助信息；无权/不存在/网络失败都退回编号，不阻断页面。
      if (seq === targetRequestSeq) targetUser.value = null;
    } finally {
      if (seq === targetRequestSeq) targetLoading.value = false;
    }
  },
  { immediate: true },
);

const targetTitle = computed(() => {
  const name = String(targetUser.value?.displayName || targetUser.value?.name || '').trim();
  if (name) return name;
  return t('userNav.userFallback', { id: model.value?.targetId ?? '' });
});

const targetSubtitle = computed(() => {
  const info = targetUser.value;
  const account = String(info?.name || '').trim();
  const role = String(info?.roleNames || info?.roleName || '').trim();
  const parts = [account ? `@${account}` : '', role].filter(Boolean);
  return parts.join(' · ');
});

const targetInitial = computed(() => Array.from(targetTitle.value.trim())[0]?.toUpperCase() || '#');
</script>

<template>
  <nav
    v-if="model"
    class="user-nav"
    :class="[`is-${model.kind}`, { 'is-loading': targetLoading }]"
    :aria-label="t('userNav.ariaLabel')"
    data-testid="user-nav"
    :data-user-nav-kind="model.kind"
    :data-target-id="model.targetId || undefined"
  >
    <div v-if="model.kind === 'user'" class="user-nav-context">
      <RouterLink
        class="user-nav-back"
        :to="userListPath"
        :title="t('userNav.backToUsers')"
        :aria-label="t('userNav.backToUsers')"
        data-testid="user-nav-back"
      >
        <el-icon><ArrowLeft /></el-icon>
      </RouterLink>
      <span class="user-nav-avatar" aria-hidden="true">{{ targetInitial }}</span>
      <div class="user-nav-target-copy">
        <span class="user-nav-eyebrow">{{ t('userNav.adminContext') }}</span>
        <strong class="user-nav-target-name" data-testid="user-nav-target-name">{{ targetTitle }}</strong>
        <span v-if="targetSubtitle" class="user-nav-target-meta">{{ targetSubtitle }}</span>
      </div>
      <span class="user-nav-id" aria-hidden="true">#{{ model.targetId }}</span>
    </div>
    <div v-else class="user-nav-account-label">
      <span class="user-nav-account-icon" aria-hidden="true">
        <el-icon><UserFilled /></el-icon>
      </span>
      <span class="user-nav-account-copy">
        <span class="user-nav-eyebrow">{{ t('userNav.accountEyebrow') }}</span>
        <strong>{{ t('userNav.accountTitle') }}</strong>
      </span>
    </div>

    <div class="user-nav-scroll" role="list">
      <RouterLink
        v-for="item in model.items"
        :key="item.key"
        :to="{ path: item.path, query: item.query }"
        class="user-nav-item"
        :class="{ 'is-active': item.active }"
        :aria-current="item.active ? 'page' : undefined"
        :data-user-nav-key="item.key"
        role="listitem"
      >
        <el-icon class="user-nav-item-icon">
          <component :is="ICONS[item.icon]" />
        </el-icon>
        <span>{{ t(item.labelKey) }}</span>
      </RouterLink>
    </div>
  </nav>
</template>

<style scoped lang="scss">
.user-nav {
  display: flex;
  align-items: center;
  gap: 12px;
  min-width: 0;
  flex: none;
  padding: 7px 10px 7px 8px;
  box-sizing: border-box;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);

  &.is-user {
    align-items: stretch;
    flex-wrap: wrap;
    row-gap: 8px;
    padding: 8px 10px;
  }
}

.user-nav-context {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
  flex: 0 1 auto;
  max-width: 100%;
  padding-right: 12px;
  border-right: 1px solid var(--el-border-color-lighter);
}

.user-nav-back {
  display: inline-grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  border-radius: 9px;
  color: var(--el-text-color-regular);
  text-decoration: none;
  transition:
    color var(--el-transition-duration-fast),
    background-color var(--el-transition-duration-fast);

  &:hover {
    color: var(--el-color-primary);
    background: var(--el-color-primary-light-9);
  }

  &:focus-visible {
    outline: 2px solid var(--el-color-primary);
    outline-offset: 1px;
  }
}

.user-nav-avatar {
  display: inline-grid;
  place-items: center;
  width: 36px;
  height: 36px;
  flex: none;
  border-radius: 11px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 14px;
  font-weight: 650;
  line-height: 1;
}

.user-nav-target-copy,
.user-nav-account-copy {
  display: flex;
  flex-direction: column;
  gap: 1px;
  min-width: 0;
  line-height: 1.35;
}

.user-nav-target-copy {
  flex: 0 1 auto;
  max-width: 220px;
}

.user-nav-eyebrow {
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  letter-spacing: 0.04em;
  white-space: nowrap;
}

.user-nav-target-name,
.user-nav-account-copy strong {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 650;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.user-nav-target-meta {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.user-nav-id {
  display: inline-flex;
  align-items: center;
  height: 22px;
  flex: none;
  padding: 0 7px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  font-variant-numeric: tabular-nums;
}

.user-nav-account-label {
  display: flex;
  align-items: center;
  gap: 9px;
  flex: none;
  padding: 0 9px 0 2px;
}

.user-nav-account-icon {
  display: inline-grid;
  place-items: center;
  width: 32px;
  height: 32px;
  flex: none;
  border-radius: 10px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 15px;
}

.user-nav-scroll {
  display: flex;
  align-items: center;
  gap: 2px;
  flex: 1 1 280px;
  min-width: 0;
  overflow-x: auto;
  overflow-y: hidden;
  padding: 1px 2px;
  -webkit-mask-image: linear-gradient(
    to right,
    transparent 0,
    var(--el-text-color-primary) 12px,
    var(--el-text-color-primary) calc(100% - 18px),
    transparent 100%
  );
  mask-image: linear-gradient(
    to right,
    transparent 0,
    var(--el-text-color-primary) 12px,
    var(--el-text-color-primary) calc(100% - 18px),
    transparent 100%
  );
  scrollbar-width: none;
  scroll-snap-type: x proximity;

  &::-webkit-scrollbar {
    display: none;
  }
}

.user-nav-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 36px;
  flex: none;
  padding: 0 12px;
  box-sizing: border-box;
  border: 1px solid transparent;
  border-radius: 10px;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 500;
  line-height: 1;
  text-decoration: none;
  white-space: nowrap;
  scroll-snap-align: start;
  transition:
    color var(--el-transition-duration-fast),
    background-color var(--el-transition-duration-fast),
    border-color var(--el-transition-duration-fast);

  &:hover {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
  }

  &:focus-visible {
    outline: 2px solid var(--el-color-primary);
    outline-offset: 1px;
  }

  &.is-active {
    border-color: var(--el-color-primary-light-8);
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
    font-weight: 650;
  }
}

.user-nav-item-icon {
  flex: none;
  font-size: 14px;
  color: var(--el-text-color-secondary);
}

.user-nav-item.is-active .user-nav-item-icon {
  color: var(--el-color-primary);
}

@media (max-width: 760px) {
  .user-nav {
    border-radius: 13px;

    &.is-account {
      align-items: stretch;
    }
  }

  .user-nav-account-label {
    display: none;
  }

  .user-nav-context {
    flex: 1 1 100%;
    padding-right: 0;
    border-right: 0;
  }

  .user-nav-target-copy {
    max-width: none;
  }

  .user-nav-scroll {
    flex-basis: 100%;
    margin: 0 -4px;
    padding-bottom: 2px;
  }
}
</style>
