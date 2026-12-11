<script setup lang="ts">
/**
 * TenantSwitcher - 顶部栏租户切换器（对齐 ACE 皮肤右上角租户菜单）
 *
 * 展示当前租户名称；点击展开可切换的租户列表。租户内始终提供「系统后台」入口，
 * 可随时退出当前租户回到管理后台，避免进入租户后看不到管理后台数据。
 *
 * 数据来自 /Auth/Info（userStore.userInfo 的 enableTenant / tenantId / tenants）。
 * 多租户开关打开即渲染（即便只有单个租户），让用户始终能确认当前租户并进入管理后台。
 */
import { computed, onMounted, onUnmounted, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { useUserStore } from '../stores/user';
import { switchTenant, isRequestLayerError } from '../utils/loginApi';

const { t } = useI18n();
const userStore = useUserStore();

const open = ref(false);
const switching = ref(false);
const rootRef = ref<HTMLElement | null>(null);

/** 多租户字段由后端 /Auth/Info 下发，store 类型未声明时按接口形状读取 */
const info = computed(() => userStore.userInfo as unknown as {
  enableTenant?: boolean;
  tenantId?: number;
  tenants?: Array<{ id: number; name?: string; code?: string }>;
} | null);

const tenants = computed(() => info.value?.tenants ?? []);
const currentTenantId = computed(() => info.value?.tenantId ?? 0);

/** 当前租户名。租户 0 显示「系统后台」 */
const currentName = computed(() => {
  if (currentTenantId.value === 0) return t('tenant.systemConsole');
  const hit = tenants.value.find((item) => item.id === currentTenantId.value);
  return hit?.name || hit?.code || `#${currentTenantId.value}`;
});

/** 可切换目标：租户内始终补「管理后台（0）」返回入口，并排除当前租户（点了也不会切换） */
const switchTargets = computed(() => {
  const list = tenants.value
    .filter((item) => item.id !== currentTenantId.value)
    .map((item) => ({ id: item.id, name: item.name || item.code || `#${item.id}` }));
  // 管理后台入口对所有用户可见：非系统管理员进入后看不到系统菜单，但可查看个人资料与日志
  if (currentTenantId.value !== 0) list.unshift({ id: 0, name: t('tenant.systemConsole') });
  return list;
});

/** 多租户开关打开即显示当前租户，即便只有单个租户：用户需要知道自己在哪个租户，且可据此进入管理后台 */
const visible = computed(() => info.value?.enableTenant === true);

function toggle(): void {
  if (!visible.value) return;
  open.value = !open.value;
}

function close(): void {
  open.value = false;
}

/** 切换租户后回首页：目标租户可能没有当前路由的菜单，整页刷新到当前路径会白屏 */
async function choose(tenantId: number): Promise<void> {
  if (switching.value || tenantId === currentTenantId.value) return;
  switching.value = true;
  try {
    const res = await switchTenant(tenantId);
    if (res?.code === 0) {
      close();
      window.location.href = '/';
    } else {
      ElMessage.error(res?.message || t('tenant.switchFailed'));
    }
  } catch (err: unknown) {
    // 业务/网络错误已由统一请求层提示，这里只兜底请求层无法提示的异常
    if (!isRequestLayerError(err)) ElMessage.error(t('tenant.switchFailed'));
  } finally {
    switching.value = false;
  }
}

function onClickOutside(e: MouseEvent): void {
  if (rootRef.value && !rootRef.value.contains(e.target as Node)) close();
}

onMounted(() => document.addEventListener('click', onClickOutside));
onUnmounted(() => document.removeEventListener('click', onClickOutside));
</script>

<template>
  <div v-if="visible" ref="rootRef" class="tenant-switcher" data-cy="tenant-switcher">
    <button
      type="button"
      class="tenant-trigger"
      :class="{ active: open }"
      :title="switching ? t('tenant.switching') : currentName"
      :disabled="switching"
      @click="toggle"
    >
      <span v-if="switching" class="tenant-spinner" aria-hidden="true" />
      <svg v-else width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
        <path d="M3 21h18" />
        <path d="M5 21V7l7-4 7 4v14" />
        <path d="M9 21v-6h6v6" />
      </svg>
      <span class="tenant-label">{{ switching ? t('tenant.switching') : currentName }}</span>
      <svg class="tenant-chevron" :class="{ open }" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5">
        <path d="M6 9l6 6 6-6" />
      </svg>
    </button>

    <Transition name="tenant-fade">
      <ul v-if="open" class="tenant-dropdown">
        <li class="tenant-title">{{ t('tenant.switch') }}</li>
        <li v-for="item in switchTargets" :key="item.id">
          <button
            type="button"
            class="tenant-option"
            :class="{ active: item.id === currentTenantId }"
            :disabled="switching"
            :data-cy="`tenant-switch-${item.id}`"
            @click="choose(item.id)"
          >
            <span class="tenant-option-name">{{ item.name }}</span>
          </button>
        </li>
      </ul>
    </Transition>
  </div>
</template>

<style lang="scss" scoped>
.tenant-switcher {
  position: relative;
  display: flex;
  align-items: center;
}

.tenant-trigger {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  height: 32px;
  padding: 0 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: transparent;
  color: var(--el-text-color-regular);
  font-size: 13px;
  cursor: pointer;
  max-width: 200px;

  &:hover,
  &.active {
    color: var(--el-color-primary);
    border-color: var(--el-color-primary-light-5);
    background: var(--el-color-primary-light-9);
  }
}

.tenant-label {
  max-width: 150px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.tenant-chevron {
  transition: transform 0.15s ease;
  &.open {
    transform: rotate(180deg);
  }
}

.tenant-spinner {
  width: 12px;
  height: 12px;
  flex-shrink: 0;
  border: 2px solid currentColor;
  border-right-color: transparent;
  border-radius: 50%;
  animation: tenant-spin 0.7s linear infinite;
}

@keyframes tenant-spin {
  to {
    transform: rotate(360deg);
  }
}

.tenant-dropdown {
  position: absolute;
  top: calc(100% + 6px);
  right: 0;
  z-index: 2100;
  min-width: 180px;
  margin: 0;
  padding: 6px;
  list-style: none;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--el-box-shadow);
}

.tenant-title {
  padding: 4px 8px 6px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.tenant-option {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  width: 100%;
  padding: 6px 8px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--el-text-color-regular);
  font-size: 13px;
  text-align: left;
  cursor: pointer;

  &:hover {
    background: var(--el-fill-color-light);
  }

  &.active {
    color: var(--el-color-primary);
  }

  &:disabled {
    cursor: not-allowed;
    opacity: 0.6;
  }
}

.tenant-option-name {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.tenant-fade-enter-active,
.tenant-fade-leave-active {
  transition: opacity 0.15s ease;
}

.tenant-fade-enter-from,
.tenant-fade-leave-to {
  opacity: 0;
}
</style>
