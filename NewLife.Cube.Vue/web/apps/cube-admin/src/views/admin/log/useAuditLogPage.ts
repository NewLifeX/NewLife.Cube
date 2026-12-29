/**
 * 审计日志页状态编排：路由即筛选事实源，列表/概览/元数据独立加载，窄屏详情用抽屉。
 *
 * 任何响应都带版本号丢弃过期结果，避免连续输入时旧请求覆盖新条件。
 */
import { computed, onMounted, reactive, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { useMediaQuery } from '@vueuse/core';
import { ElMessage } from 'element-plus';
import { useListOverview } from '@newlifex/cube-vue/core/composables/useListOverview';
import {
  fetchAuditLogMeta,
  fetchAuditLogs,
  fetchAuditOverview,
  fetchAuditTrend,
} from './auditLog.api';
import {
  buildAuditQuery,
  emptyAuditLogFilters,
  emptyAuditLogMeta,
  formatClock,
  groupAuditLogRowViews,
  hasActiveAuditFilters,
  parseAuditQuery,
  type AuditLogFilters,
  type AuditLogMeta,
  type AuditLogOverview,
  type AuditLogRow,
  type AuditPageState,
  type AuditTrend,
} from './auditLog.logic';

/** 与样式断点保持一致：视口窄于 1200px 时不显示并排详情，改用右侧抽屉。 */
export const AUDIT_NARROW_MEDIA_QUERY = '(max-width: 1199px)';

/** 概览折叠偏好的页面标识：按页保存在共享的列表概览存储中，默认展开。 */
export const AUDIT_OVERVIEW_KEY = 'audit-log';

export interface AuditCopyPayload {
  text: string;
  message: string;
}

function fallbackCopy(text: string): boolean {
  if (typeof document === 'undefined') return false;
  const area = document.createElement('textarea');
  area.value = text;
  area.setAttribute('readonly', '');
  area.style.position = 'fixed';
  area.style.opacity = '0';
  area.style.pointerEvents = 'none';
  document.body.appendChild(area);
  area.select();
  let copied = false;
  try {
    copied = document.execCommand('copy');
  } catch {
    copied = false;
  }
  area.remove();
  return copied;
}

export function useAuditLogPage() {
  const route = useRoute();
  const router = useRouter();
  const { t } = useI18n();

  const state = computed<AuditPageState>(() => parseAuditQuery(route.query));
  const filters = computed<AuditLogFilters>(() => state.value.filters);
  const hasFilters = computed(() => hasActiveAuditFilters(filters.value));

  const rows = ref<AuditLogRow[]>([]);
  const total = ref(0);
  const loading = ref(false);
  const error = ref('');
  const groupNow = ref(new Date());
  const groups = computed(() => groupAuditLogRowViews(rows.value, groupNow.value));
  const selectedId = ref<string | null>(null);
  const selectedRow = computed<AuditLogRow | null>(
    () => rows.value.find((row) => row.id === selectedId.value) ?? null,
  );

  const meta = ref<AuditLogMeta>(emptyAuditLogMeta());
  const metaLoading = ref(false);
  const overview = ref<AuditLogOverview | null>(null);
  const trend = ref<AuditTrend | null>(null);
  const overviewUpdatedAt = ref('');
  const statsLoading = ref(true);
  const statsFailed = ref(false);
  const { collapsed: overviewCollapsed, toggle: toggleOverview } =
    useListOverview(AUDIT_OVERVIEW_KEY);

  const isNarrow = useMediaQuery(AUDIT_NARROW_MEDIA_QUERY);
  const drawerOpen = ref(false);
  const refreshing = computed(() => loading.value || statsLoading.value || metaLoading.value);

  let listVersion = 0;
  let statsVersion = 0;

  async function loadList(): Promise<void> {
    const version = ++listVersion;
    loading.value = true;
    error.value = '';
    groupNow.value = new Date();
    try {
      const result = await fetchAuditLogs(state.value);
      if (version !== listVersion) return;
      rows.value = result.rows;
      total.value = result.total;
      if (!rows.value.some((row) => row.id === selectedId.value)) {
        selectedId.value = rows.value[0]?.id ?? null;
      }
      if (!rows.value.length) drawerOpen.value = false;
    } catch (caught) {
      if (version !== listVersion) return;
      rows.value = [];
      total.value = 0;
      selectedId.value = null;
      drawerOpen.value = false;
      const message = caught instanceof Error ? caught.message.trim() : '';
      error.value = message || t('auditLog.loadFailed');
    } finally {
      if (version === listVersion) loading.value = false;
    }
  }

  async function loadMeta(): Promise<void> {
    metaLoading.value = true;
    try {
      meta.value = await fetchAuditLogMeta();
    } catch {
      // 元数据只影响筛选项与追踪链接，不影响列表；静默降级重试。
      meta.value = emptyAuditLogMeta();
    } finally {
      metaLoading.value = false;
    }
  }

  async function loadOverview(): Promise<void> {
    const version = ++statsVersion;
    statsLoading.value = true;
    const [overviewResult, trendResult] = await Promise.allSettled([
      fetchAuditOverview(),
      fetchAuditTrend(),
    ]);
    if (version !== statsVersion) return;
    if (overviewResult.status === 'fulfilled') {
      overview.value = overviewResult.value;
      statsFailed.value = false;
      overviewUpdatedAt.value = formatClock(new Date());
    } else {
      overview.value = null;
      statsFailed.value = true;
      overviewUpdatedAt.value = '';
    }
    trend.value = trendResult.status === 'fulfilled' ? trendResult.value : null;
    statsLoading.value = false;
  }

  async function refresh(): Promise<void> {
    const tasks: Promise<void>[] = [loadList(), loadOverview()];
    if (!meta.value.loaded) tasks.push(loadMeta());
    await Promise.allSettled(tasks);
  }

  function replaceState(next: AuditPageState): void {
    void router.replace({
      path: route.path,
      query: buildAuditQuery(next),
    });
  }

  function updateFilter(patch: Partial<AuditLogFilters>): void {
    replaceState({
      ...state.value,
      filters: { ...state.value.filters, ...patch },
      page: 1,
    });
  }

  function resetFilters(): void {
    replaceState({
      filters: emptyAuditLogFilters(),
      page: 1,
      pageSize: state.value.pageSize,
    });
  }

  function clearUserScope(): void {
    updateFilter({ userId: '' });
  }

  function setPage(page: number): void {
    if (!Number.isFinite(page) || page < 1 || page === state.value.page) return;
    replaceState({ ...state.value, page: Math.floor(page) });
  }

  function setPageSize(pageSize: number): void {
    if (!Number.isFinite(pageSize) || pageSize < 1) return;
    replaceState({ ...state.value, page: 1, pageSize: Math.floor(pageSize) });
  }

  function selectRow(row: AuditLogRow): void {
    selectedId.value = row.id;
    if (isNarrow.value) drawerOpen.value = true;
  }

  async function copyPayload(payload: AuditCopyPayload): Promise<void> {
    try {
      if (navigator.clipboard?.writeText) {
        await navigator.clipboard.writeText(payload.text);
      } else if (!fallbackCopy(payload.text)) {
        throw new Error('copy unavailable');
      }
      ElMessage.success(payload.message);
    } catch {
      ElMessage.error(t('auditLog.detailCopyFailed'));
    }
  }

  // 地址栏是筛选、页码与每页条数的唯一事实源；外部下钻（如 userId）也会触发重新取数。
  watch(
    () => JSON.stringify(buildAuditQuery(state.value)),
    () => {
      void loadList();
    },
    { immediate: true },
  );

  onMounted(() => {
    void loadMeta();
    void loadOverview();
  });

  return reactive({
    filters,
    state,
    hasFilters,
    rows,
    total,
    loading,
    error,
    groups,
    selectedId,
    selectedRow,
    meta,
    metaLoading,
    overview,
    trend,
    overviewUpdatedAt,
    statsLoading,
    statsFailed,
    overviewCollapsed,
    isNarrow,
    drawerOpen,
    refreshing,
    updateFilter,
    resetFilters,
    clearUserScope,
    setPage,
    setPageSize,
    selectRow,
    toggleOverview,
    refresh,
    retryList: loadList,
    copyPayload,
  });
}
