/**
 * 工作台页面控制器
 *
 * 聚合 useWorkbench 的数据与轮询，管理卡片布局编辑（拖动 / 隐藏 / 保存 / 恢复）
 * 以及页面展示所需的派生状态。PageHome.vue 只负责组合模板。
 */
import { computed, onMounted, onUnmounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { MONITOR_POLL_INTERVAL, useWorkbench } from '../../composables/useWorkbench';
import type { WorkbenchKpi, WorkbenchWidget } from '../../types/workbench';
import { normalizeCols } from './widget';
import {
  arrangeWidgetsForDesign,
  buildWidgetLayout,
  hasWidgetSort,
  mergeWidgetsWithLayout,
  moveWidget,
  type WidgetLayoutMap,
} from './layout';
import {
  formatLongDate,
  greetingKeyForHour,
  isMonitorWidget,
  isWideWidget,
  presentProfileWidget,
} from './presentation';

export function useWorkbenchPage() {
  const router = useRouter();
  const { t } = useI18n();

  /** 设计稿工作台提供 AI 诊断入口：打开壳层 AI 助手面板，不打断当前页 */
  function openDiagnose() {
    window.dispatchEvent(new Event('cube-ai-open'));
  }
  const {
    data,
    loading,
    error,
    monitorPoints,
    hasChartWidget,
    load,
    pollMonitor,
    startMonitorPolling,
    stopMonitorPolling,
    loadLayout,
    saveLayout,
    resetLayout,
  } = useWorkbench();

  const kpis = computed(() => data.value?.kpis ?? []);
  const hasContent = computed(() => kpis.value.length > 0 || (data.value?.widgets?.length ?? 0) > 0);
  const displayName = computed(
    () => data.value?.user?.displayName || data.value?.profile?.displayName || data.value?.user?.name || '-',
  );
  const today = computed(() => formatLongDate(new Date()));
  const greeting = computed(() => t(greetingKeyForHour(new Date().getHours())));
  const subtitle = computed(() => t('dashboard.subtitle'));
  const pollSeconds = Math.max(1, Math.round(MONITOR_POLL_INTERVAL / 1000));

  /** 卡片宽度：12 栅格，沿用后端 Cols（缺省 6） */
  function widgetSpan(widget: WorkbenchWidget): number {
    return normalizeCols(widget.cols);
  }

  /** 个人信息卡的角色名缺失时用 Dashboard 用户角色兜底 */
  function presentWidget(widget: WorkbenchWidget): WorkbenchWidget {
    return presentProfileWidget(widget, data.value);
  }

  function openKpi(kpi: WorkbenchKpi): void {
    if (kpi.url) void router.push(kpi.url);
  }

  /** 手动刷新一次监控曲线，不打断定时轮询 */
  function refreshMonitor(): void {
    void pollMonitor();
  }

  // ── 卡片布局：拖动排序 / 隐藏 / 保存 / 恢复默认 ──

  /** 后端持久化的用户布局 */
  const layout = ref<WidgetLayoutMap>({});
  /** 可见卡片（顺序即显示顺序） */
  const visibleWidgets = ref<WorkbenchWidget[]>([]);
  /** 隐藏卡片 */
  const hiddenWidgets = ref<WorkbenchWidget[]>([]);
  /** 是否处于布局编辑模式 */
  const layoutEditing = ref(false);
  /** 是否有未保存的布局改动 */
  const layoutDirty = ref(false);
  /** 保存中 */
  const savingLayout = ref(false);
  /** 正在拖动的卡片名 */
  const draggingName = ref('');

  /**
   * 把后端卡片列表与用户布局合成到页面状态
   *
   * 没有用户自定义排序时按设计稿默认顺序排；已有排序则完全尊重用户拖拽结果。
   */
  function applyLayout(widgets: WorkbenchWidget[]): void {
    const merged = mergeWidgetsWithLayout(widgets, layout.value);
    visibleWidgets.value = hasWidgetSort(layout.value) ? merged.visible : arrangeWidgetsForDesign(merged.visible);
    hiddenWidgets.value = merged.hidden;
  }

  function toggleLayoutEditing(): void {
    layoutEditing.value = !layoutEditing.value;
    if (!layoutEditing.value) draggingName.value = '';
  }

  function onDragStart(name: string): void {
    draggingName.value = name;
  }

  function onDragEnd(): void {
    draggingName.value = '';
  }

  function onDrop(target: string): void {
    if (!draggingName.value) return;
    visibleWidgets.value = moveWidget(visibleWidgets.value, draggingName.value, target);
    draggingName.value = '';
    layoutDirty.value = true;
  }

  function hideWidget(name: string): void {
    const index = visibleWidgets.value.findIndex((item) => item.name === name);
    if (index < 0) return;

    const [widget] = visibleWidgets.value.splice(index, 1);
    hiddenWidgets.value.push(widget);
    layoutDirty.value = true;
  }

  function showWidget(name: string): void {
    const index = hiddenWidgets.value.findIndex((item) => item.name === name);
    if (index < 0) return;

    const [widget] = hiddenWidgets.value.splice(index, 1);
    visibleWidgets.value.push(widget);
    layoutDirty.value = true;
  }

  async function saveLayoutChanges(): Promise<void> {
    savingLayout.value = true;
    try {
      const map = buildWidgetLayout(visibleWidgets.value, hiddenWidgets.value);
      if (await saveLayout(map)) {
        layout.value = map;
        layoutDirty.value = false;
        ElMessage.success(t('workbench.layoutSaved'));
      } else {
        ElMessage.error(t('workbench.layoutSaveFailed'));
      }
    } finally {
      savingLayout.value = false;
    }
  }

  async function resetLayoutChanges(): Promise<void> {
    savingLayout.value = true;
    try {
      if (await resetLayout()) {
        layout.value = {};
        layoutDirty.value = false;
        applyLayout(data.value?.widgets ?? []);
        ElMessage.success(t('workbench.layoutReset'));
      } else {
        ElMessage.error(t('workbench.layoutSaveFailed'));
      }
    } finally {
      savingLayout.value = false;
    }
  }

  async function loadData(): Promise<void> {
    await load();
    layout.value = await loadLayout();
    applyLayout(data.value?.widgets ?? []);
    if (hasChartWidget.value) startMonitorPolling();
    else stopMonitorPolling();
  }

  async function reload(): Promise<void> {
    await load();
    applyLayout(data.value?.widgets ?? []);
    if (hasChartWidget.value) startMonitorPolling();
    else stopMonitorPolling();
  }

  onMounted(loadData);
  onUnmounted(stopMonitorPolling);

  return reactive({
    data,
    loading,
    error,
    monitorPoints,
    kpis,
    hasContent,
    displayName,
    today,
    greeting,
    subtitle,
    pollSeconds,
    visibleWidgets,
    hiddenWidgets,
    layoutEditing,
    layoutDirty,
    savingLayout,
    draggingName,
    isMonitor: isMonitorWidget,
    isWide: isWideWidget,
    widgetSpan,
    presentWidget,
    openKpi,
    refreshMonitor,
    toggleLayoutEditing,
    onDragStart,
    onDragEnd,
    onDrop,
    hideWidget,
    showWidget,
    saveLayoutChanges,
    resetLayoutChanges,
    reload,
    openDiagnose,
  });
}
