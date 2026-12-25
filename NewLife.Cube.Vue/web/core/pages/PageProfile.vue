<!--
  个人中心 — 当前登录用户的资料总览（只读）

  展示 /Auth/Info 返回的当前用户信息：头像 / 显示名 / 登录名 / 角色 / 在线状态、基本资料、
  邮箱手机验证状态、登录与注册统计、租户摘要。安全相关（改密码、验证/更换邮箱手机）跳转安全中心。
  右侧附账号摘要与本机外观偏好入口（主题/语言）；不伪造活动或资料编辑接口。
  数据在挂载时直接拉 /Auth/Info（与 ProfileSecurity 同范式），不依赖导航守卫是否已填充 store。
-->
<template>
  <div v-loading="loading" class="account-page profile-page">
    <header class="page-heading">
      <div class="page-heading-copy">
        <div class="page-kicker">{{ t('profile.title') }}</div>
        <h1 class="page-title">{{ displayName }}</h1>
        <p v-if="subtitle" class="page-subtitle">{{ subtitle }}</p>
      </div>
      <div class="page-actions">
        <el-button data-role="export-personal" :loading="exporting" @click="exportPersonal">
          <el-icon><Download /></el-icon>
          <span>{{ t('profile.exportData') }}</span>
        </el-button>
        <el-button type="primary" @click="goSecurity">
          <el-icon><Lock /></el-icon>
          <span>{{ t('userMenu.security') }}</span>
        </el-button>
      </div>
    </header>

    <div class="profile-layout">
      <div class="profile-main">
        <!-- 基本资料网格 -->
        <section class="account-card profile-info-card">
          <header class="section-card-head">
            <div>
              <h2>{{ t('profile.basic') }}</h2>
            </div>
            <span class="account-pill" :class="info?.online ? 'success' : 'muted'">
              <i></i>{{ info?.online ? t('profile.online') : t('profile.offline') }}
            </span>
          </header>

          <dl class="profile-fields">
            <div>
              <dt>{{ t('profile.displayName') }}</dt>
              <dd>{{ info?.displayName || '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('user.userName') }}</dt>
              <dd class="mono">{{ info?.name || '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('profile.role') }}</dt>
              <dd>{{ info?.roleNames || '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('common.status') }}</dt>
              <dd>
                <span
                  v-if="info?.enable == null"
                  class="field-plain"
                >-</span>
                <span v-else class="account-pill" :class="info.enable ? 'success' : 'muted'">
                  <i></i>{{ info.enable ? t('profile.enabled') : t('profile.disabled') }}
                </span>
              </dd>
            </div>

            <div>
              <dt>{{ t('security.mail') }}</dt>
              <dd class="profile-contact">
                <span>{{ info?.mail || t('security.unbound') }}</span>
                <el-tag
                  v-if="info?.mail"
                  :type="info.mailVerified ? 'success' : 'warning'"
                  size="small"
                  effect="light"
                >
                  {{ info.mailVerified ? t('security.verified') : t('security.unverified') }}
                </el-tag>
              </dd>
            </div>
            <div>
              <dt>{{ t('security.mobile') }}</dt>
              <dd class="profile-contact">
                <span>{{ info?.mobile || t('security.unbound') }}</span>
                <el-tag
                  v-if="info?.mobile"
                  :type="info.mobileVerified ? 'success' : 'warning'"
                  size="small"
                  effect="light"
                >
                  {{ info.mobileVerified ? t('security.verified') : t('security.unverified') }}
                </el-tag>
              </dd>
            </div>
            <div>
              <dt>{{ t('profile.logins') }}</dt>
              <dd class="mono">{{ info?.logins ?? '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('profile.lastLogin') }}</dt>
              <dd class="mono">{{ dateText(info?.lastLogin) }}</dd>
            </div>
          </dl>

          <!-- 我的租户：沿用 /Auth/Info 的 tenants 摘要与查看全部入口 -->
          <div v-if="info?.enableTenant" class="profile-tenant">
            <div class="profile-tenant-head">
              <h3>{{ t('tenant.myTenants') }}</h3>
              <el-button link type="primary" @click="goTenants">
                {{ t('tenant.viewAll') }}
              </el-button>
            </div>
            <div class="tenant-current">
              <span class="tenant-label">{{ t('tenant.currentTenant') }}</span>
              <el-tag type="success" effect="light">
                {{ info?.tenantName || t('tenant.systemConsole') }}
              </el-tag>
            </div>
            <div v-if="info?.tenants?.length" class="tenant-tags">
              <el-tag
                v-for="item in info.tenants"
                :key="item.id"
                :type="item.id === info.tenantId ? 'success' : 'info'"
                size="small"
                effect="light"
              >
                {{ item.name || item.code || `#${item.id}` }}
              </el-tag>
            </div>
            <div v-else class="tenant-empty">{{ t('tenant.noTenants') }}</div>
          </div>
        </section>

        <!-- 登录信息：设计稿的「最近活动」没有活动接口，这里只展示真实登录/注册时间线 -->
        <section class="account-card profile-activity-card">
          <header class="section-card-head">
            <div>
              <h2>{{ t('profile.loginInfo') }}</h2>
            </div>
            <span class="profile-login-count">
              {{ t('profile.logins') }} {{ info?.logins ?? '-' }}
            </span>
          </header>
          <div class="activity-list">
            <div v-for="entry in timeline" :key="entry.kind" class="activity-row">
              <span class="activity-mark" :class="{ online: entry.kind === 'login' }">
                <el-icon>
                  <CircleCheck v-if="entry.kind === 'login'" />
                  <Clock v-else />
                </el-icon>
              </span>
              <div class="activity-main">
                <strong>{{ timelineTitle(entry.kind) }}</strong>
                <span>{{ timelineDetail(entry.kind, entry.ip) }}</span>
              </div>
              <time>{{ entry.time }}</time>
            </div>
          </div>
        </section>
      </div>

      <aside class="profile-side">
        <!-- 账号摘要 -->
        <section class="account-card profile-summary-card">
          <div class="profile-summary-top">
            <span class="profile-avatar">
              <img
                v-if="avatarUrl && !avatarError"
                :src="avatarUrl"
                :alt="displayName"
                class="profile-avatar-img"
                @error="avatarError = true"
              />
              <span v-else class="profile-avatar-initial">{{ initial }}</span>
            </span>
            <div class="profile-summary-name">
              <strong>{{ displayName }}</strong>
              <span>{{ info?.roleNames || t('userMenu.user') }}</span>
            </div>
            <span class="account-pill" :class="info?.online ? 'success' : 'muted'">
              <i></i>{{ info?.online ? t('profile.online') : t('profile.offline') }}
            </span>
          </div>

          <div v-if="roleList.length || info?.enableTenant" class="profile-summary-tags">
            <span v-for="role in roleList" :key="role" class="role-tag">{{ role }}</span>
            <span v-if="info?.enableTenant" class="role-tag">
              {{ info?.tenantName || t('tenant.systemConsole') }}
            </span>
          </div>

          <dl class="profile-summary-list">
            <div>
              <dt>{{ t('common.status') }}</dt>
              <dd>
                <span
                  v-if="info?.enable == null"
                  class="field-plain"
                >-</span>
                <span v-else class="account-pill" :class="info.enable ? 'success' : 'muted'">
                  <i></i>{{ info.enable ? t('profile.enabled') : t('profile.disabled') }}
                </span>
              </dd>
            </div>
            <div>
              <dt>{{ t('profile.lastLogin') }}</dt>
              <dd class="mono">{{ dateText(info?.lastLogin) }}</dd>
            </div>
            <div>
              <dt>{{ t('profile.lastLoginIP') }}</dt>
              <dd class="mono">{{ info?.lastLoginIP || '-' }}</dd>
            </div>
            <div>
              <dt>{{ t('profile.registerTime') }}</dt>
              <dd class="mono">{{ dateText(info?.registerTime) }}</dd>
            </div>
          </dl>

          <el-button class="summary-action" @click="goSecurity">
            <span>{{ t('profile.securityManage') }}</span>
            <el-icon class="el-icon--right"><ArrowRight /></el-icon>
          </el-button>
        </section>

        <!-- 本机偏好入口：主题打开新壳层的外观抽屉，语言使用全局语言切换器 -->
        <section class="account-card profile-pref-card">
          <header class="pref-head">
            <div>
              <h2>{{ t('appearance.trigger') }}</h2>
              <p>{{ t('appearance.themeHint') }}</p>
            </div>
          </header>

          <button type="button" class="pref-row pref-row-action" data-role="open-appearance" @click="openAppearance">
            <span class="pref-row-icon tone-blue">
              <el-icon><Brush /></el-icon>
            </span>
            <span class="pref-row-copy">
              <strong>{{ t('theme.switch') }}</strong>
              <small>{{ appearanceLabel }}</small>
            </span>
            <el-icon class="pref-arrow"><ArrowRight /></el-icon>
          </button>

          <div class="pref-row pref-language-row">
            <span class="pref-row-icon tone-teal">
              <el-icon><ChatDotRound /></el-icon>
            </span>
            <LanguageSwitch class="pref-language-switch" />
          </div>

          <p class="pref-note">
            <el-icon><InfoFilled /></el-icon>
            <span>{{ t('appearance.subtitle') }}</span>
          </p>
        </section>
      </aside>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import {
  ArrowRight,
  Brush,
  ChatDotRound,
  CircleCheck,
  Clock,
  Download,
  InfoFilled,
  Lock,
} from '@element-plus/icons-vue';
import request from '../utils/request';
import { resolveAssetUrl } from '../utils/url';
import { useTheme } from '../composables/useTheme';
import { useVueShell } from '../layouts/VueLayout/composables/useVueShell';
import LanguageSwitch from '../components/LanguageSwitch.vue';
import { downloadPersonalData } from './profileExport.logic';
import {
  buildProfileSubtitleParts,
  buildProfileTimeline,
  formatProfileDate,
  profileInitial,
  splitRoleNames,
  type ProfileInfo,
} from './profileView.logic';

defineOptions({ name: 'PageProfile' });

const { t } = useI18n();
const router = useRouter();
const { currentTheme } = useTheme();
const { openAppearance } = useVueShell();

/** 当前用户信息 */
const info = ref<ProfileInfo | null>(null);
/** 加载中 */
const loading = ref(false);
/** 头像加载失败标志（回退首字母） */
const avatarError = ref(false);
const exporting = ref(false);

const displayName = computed(
  () => info.value?.displayName || info.value?.name || t('userMenu.user'),
);
const initial = computed(() => profileInitial(displayName.value));
// 头像地址后端以 / 开头返回时统一拼接 baseUrl，口径与 UserProfile 组件一致
const avatarUrl = computed(() =>
  info.value?.id ? resolveAssetUrl(`/Cube/Avatar/${info.value.id}`) : '',
);
const subtitle = computed(() =>
  buildProfileSubtitleParts({
    roleNames: info.value?.roleNames,
    enableTenant: info.value?.enableTenant,
    tenantName: info.value?.tenantName,
    systemConsoleName: t('tenant.systemConsole'),
    registerTime: info.value?.registerTime,
    registerLabel: t('profile.registerTime'),
  }).join(' · '),
);
const roleList = computed(() => splitRoleNames(info.value?.roleNames));
const timeline = computed(() => buildProfileTimeline(info.value));
const appearanceLabel = computed(
  () => `${t(`theme.${currentTheme.value.family}`)} · ${t(`appearance.${currentTheme.value.mode}`)}`,
);

/** 后端未填写的日期返回 0001-01-01，统一显示为占位符 */
const dateText = (value?: string) => formatProfileDate(value);
const timelineTitle = (kind: 'login' | 'register') =>
  kind === 'login' ? t('profile.lastLogin') : t('profile.registerTime');
const timelineDetail = (kind: 'login' | 'register', ip: string) =>
  kind === 'login' ? `${t('profile.lastLoginIP')} · ${ip}` : `${t('profile.registerIP')} · ${ip}`;

/** 下载当前用户自己的个人数据 */
async function exportPersonal(): Promise<void> {
  exporting.value = true;
  try {
    await downloadPersonalData((url, config) => request.get(url, config));
    ElMessage.success(t('profile.exportSuccess'));
  } catch {
    ElMessage.error(t('profile.exportFailed'));
  } finally {
    exporting.value = false;
  }
}

/** 跳转安全中心（改密码 / 验证更换邮箱手机） */
function goSecurity(): void {
  router.push('/profile/security').catch(() => {});
}

/** 跳转「我的租户」列表页 */
function goTenants(): void {
  router.push('/profile/tenants').catch(() => {});
}

/** 拉取当前用户信息（只读展示；挂载即取，独立于导航守卫） */
async function fetchInfo(): Promise<void> {
  loading.value = true;
  try {
    const res = (await request.get('/Auth/Info')) as unknown as {
      code?: number;
      data?: ProfileInfo;
    };
    if (res?.code === 0 && res.data) {
      info.value = res.data;
    } else {
      ElMessage.error(t('profile.loadFailed'));
    }
  } catch (err: unknown) {
    console.error('Failed to load profile:', err);
    ElMessage.error(t('profile.loadFailed'));
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  fetchInfo();
});
</script>

<style lang="scss" scoped>
.account-page {
  width: 100%;
  max-width: var(--cube-layout-content-max-width, 1530px);
  min-width: 0;
  margin: 0 auto;
  box-sizing: border-box;
  color: var(--el-text-color-primary);
}

.profile-page {
  display: flex;
  flex-direction: column;
  gap: 13px;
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
  overflow-wrap: anywhere;
}

.page-subtitle {
  margin: 4px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
  overflow-wrap: anywhere;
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

.account-card {
  min-width: 0;
  padding: 18px 20px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;
}

.section-card-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 14px;

  h2 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 15px;
    font-weight: 600;
    line-height: 1.4;
  }

  p {
    margin: 4px 0 0;
    color: var(--el-text-color-secondary);
    font-size: 12px;
    line-height: 1.55;
  }
}

.account-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 24px;
  flex: none;
  padding: 0 9px;
  border-radius: 999px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-weight: 500;
  line-height: 1;
  white-space: nowrap;

  > i {
    width: 5px;
    height: 5px;
    flex: none;
    border-radius: 50%;
    background: currentColor;
  }

  &.success {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }

  &.pending {
    background: var(--el-color-warning-light-9);
    color: var(--el-color-warning);
  }

  &.danger {
    background: var(--el-color-danger-light-9);
    color: var(--el-color-danger);
  }

  &.muted {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-secondary);
  }
}

.profile-layout {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 300px;
  gap: 14px;
  align-items: start;
}

.profile-main,
.profile-side {
  display: flex;
  flex-direction: column;
  gap: 14px;
  min-width: 0;
}

/* ───────── 资料网格 ───────── */
.profile-fields {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px 20px;
  margin: 0;

  > div {
    display: flex;
    flex-direction: column;
    gap: 5px;
    min-width: 0;
  }

  dt {
    color: var(--el-text-color-secondary);
    font-size: 12px;
    line-height: 1.4;
  }

  dd {
    margin: 0;
    min-width: 0;
    color: var(--el-text-color-primary);
    font-size: 13px;
    font-weight: 500;
    line-height: 1.5;
    overflow-wrap: anywhere;
  }
}

.profile-contact {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px 8px;
}

.field-plain {
  color: var(--el-text-color-secondary);
}

.mono {
  font-variant-numeric: tabular-nums;
  letter-spacing: 0.01em;
}

/* ───────── 我的租户 ───────── */
.profile-tenant {
  display: flex;
  flex-direction: column;
  gap: 10px;
  margin-top: 18px;
  padding-top: 16px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.profile-tenant-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;

  h3 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 14px;
    font-weight: 600;
  }
}

.tenant-current {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.tenant-label {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.tenant-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.tenant-empty {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

/* ───────── 登录信息时间线 ───────── */
.profile-login-count {
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.activity-list {
  display: flex;
  flex-direction: column;
}

.activity-row {
  display: flex;
  align-items: center;
  gap: 12px;
  min-height: 44px;
  padding: 10px 0;
  border-bottom: 1px solid var(--el-border-color-extra-light);

  &:last-child {
    border-bottom: 0;
  }
}

.activity-mark {
  display: grid;
  place-items: center;
  width: 34px;
  height: 34px;
  flex: none;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 50%;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);

  &.online {
    border-color: transparent;
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary);
  }
}

.activity-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
  line-height: 1.4;

  strong {
    color: var(--el-text-color-primary);
    font-size: 13px;
    font-weight: 550;
  }

  span {
    color: var(--el-text-color-secondary);
    font-size: 12px;
    overflow-wrap: anywhere;
  }
}

.activity-row time {
  color: var(--el-text-color-placeholder);
  font-size: 12px;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

/* ───────── 账号摘要 ───────── */
.profile-summary-top {
  display: flex;
  align-items: center;
  gap: 10px;
}

.profile-avatar {
  display: grid;
  place-items: center;
  width: 46px;
  height: 46px;
  flex: none;
  overflow: hidden;
  border-radius: 14px;
  background: var(--wb-avatar-admin-bg);
  color: var(--wb-avatar-admin-ink);
}

.profile-avatar-img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.profile-avatar-initial {
  font-size: 17px;
  font-weight: 600;
  line-height: 1;
}

.profile-summary-name {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 2px;
  min-width: 0;

  strong {
    overflow: hidden;
    color: var(--el-text-color-primary);
    font-size: 15px;
    font-weight: 600;
    text-overflow: ellipsis;
    white-space: nowrap;
  }

  span {
    overflow: hidden;
    color: var(--el-text-color-secondary);
    font-size: 12px;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}

.profile-summary-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
  margin: 12px 0 6px;
  padding-bottom: 12px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.role-tag {
  display: inline-flex;
  align-items: center;
  max-width: 100%;
  padding: 3px 9px;
  border-radius: 999px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11.5px;
  line-height: 1.4;
  overflow-wrap: anywhere;
}

.profile-summary-list {
  display: flex;
  flex-direction: column;
  margin: 0;

  > div {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    padding: 8px 0;
    font-size: 12px;
  }

  dt {
    color: var(--el-text-color-secondary);
    white-space: nowrap;
  }

  dd {
    margin: 0;
    min-width: 0;
    color: var(--el-text-color-primary);
    font-weight: 500;
    text-align: right;
    overflow-wrap: anywhere;
  }
}

.summary-action {
  width: 100%;
  margin-top: 6px;
  background: var(--el-fill-color-lighter);
  border-color: var(--el-border-color-lighter);
  color: var(--el-text-color-regular);
}

/* ───────── 本机偏好 ───────── */
.pref-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 2px;

  h2 {
    margin: 0;
    color: var(--el-text-color-primary);
    font-size: 14px;
    font-weight: 600;
  }

  p {
    margin: 3px 0 0;
    color: var(--el-text-color-secondary);
    font-size: 11.5px;
    line-height: 1.55;
  }
}

.pref-row {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  padding: 10px 0;
  border: 0;
  border-bottom: 1px solid var(--el-border-color-extra-light);
  background: transparent;
  color: var(--el-text-color-regular);
  font-family: inherit;
  text-align: left;
  box-sizing: border-box;
}

.pref-row-action {
  cursor: pointer;

  &:hover strong,
  &:focus-visible strong {
    color: var(--el-color-primary);
  }

  &:focus-visible {
    outline: 2px solid var(--wb-focus-ring);
    outline-offset: 2px;
    border-radius: 8px;
  }
}

.pref-row-icon {
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  border-radius: 9px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 15px;

  &.tone-teal {
    background: var(--el-color-success-light-9);
    color: var(--el-color-success);
  }
}

.pref-row-copy {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 1px;
  min-width: 0;

  strong {
    color: var(--el-text-color-primary);
    font-size: 12.5px;
    font-weight: 550;
    transition: color var(--el-transition-duration-fast);
  }

  small {
    color: var(--el-text-color-secondary);
    font-size: 11.5px;
    overflow-wrap: anywhere;
  }
}

.pref-arrow {
  margin-left: auto;
  color: var(--el-text-color-placeholder);
}

.pref-language-row {
  gap: 10px;
}

.pref-language-switch {
  flex: 1;
  min-width: 0;

  :deep(.language-switch) {
    width: 100%;
  }

  :deep(.el-dropdown) {
    width: 100%;
  }

  :deep(.el-dropdown-link) {
    justify-content: space-between;
    width: 100%;
    color: var(--el-text-color-primary);
    font-size: 12.5px;
    font-weight: 550;
    cursor: pointer;
  }
}

.pref-note {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  margin: 12px 0 0;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  line-height: 1.6;

  .el-icon {
    flex: none;
    margin-top: 2px;
  }
}

@media (max-width: 1100px) {
  .profile-layout {
    grid-template-columns: 1fr;
  }

  .profile-side {
    display: grid;
    grid-template-columns: 1fr 1fr;
    align-items: start;
  }
}

@media (max-width: 992px) {
  .profile-side {
    grid-template-columns: 1fr;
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

  .profile-fields {
    grid-template-columns: 1fr 1fr;
    gap: 14px 16px;
  }

  .account-card {
    padding: 16px;
    border-radius: 14px;
  }
}

@media (max-width: 480px) {
  .profile-fields {
    gap: 12px 14px;
  }

  .activity-row {
    align-items: flex-start;
  }
}
</style>
