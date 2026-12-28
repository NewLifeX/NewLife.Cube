<script setup lang="ts">
/**
 * 工作台首页
 *
 * 数据全部来自后端 `Admin/Index/Dashboard` 聚合端点（KPI + Widget 内容卡 + 快捷入口 + 个人信息），
 * 性能监控卡按 5 秒轮询 `Admin/Index/MonitorData`。页面只组合模板，
 * 数据 / 轮询 / 布局编排集中在 `useWorkbenchPage` 与 `workbench/*` 子组件。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import WorkbenchHero from './workbench/WorkbenchHero.vue';
import WorkbenchKpiGrid from './workbench/WorkbenchKpiGrid.vue';
import WorkbenchWidgetCard from './workbench/WorkbenchWidgetCard.vue';
import WorkbenchMonitor from './workbench/WorkbenchMonitor.vue';
import WorkbenchWidgetBody from './workbench/WorkbenchWidgetBody.vue';
import WorkbenchHiddenCards from './workbench/WorkbenchHiddenCards.vue';
import { useWorkbenchPage } from './workbench/useWorkbenchPage';
import { isLinkedKpi } from './workbench/presentation';
import { FOCUS_OVERVIEW_IDS, useFocusMode } from '../composables/useFocusMode';

defineOptions({ name: 'PageHome' });

const { t } = useI18n();
const page = useWorkbenchPage();
const { active: focusActive, toggle: toggleFocus } = useFocusMode();
/** 专注态只收起纯信息 KPI；`aria-controls` 只列实际存在且会被折叠的容器。 */
const overviewControls = computed(() => {
  const ids: string[] = [FOCUS_OVERVIEW_IDS.workbenchHero];
  if (page.kpis.some((kpi) => !isLinkedKpi(kpi))) ids.push(FOCUS_OVERVIEW_IDS.workbenchKpis);
  return ids.join(' ');
});
</script>

<template>
  <div class="workbench" :class="{ 'workbench--focus': focusActive }" data-cy="workbench">
    <div v-if="page.loading && !page.data" class="wb-skeleton" aria-busy="true">
      <el-skeleton animated>
        <template #template>
          <el-skeleton-item variant="rect" class="wb-skeleton-hero" />
          <div class="wb-skeleton-row">
            <el-skeleton-item v-for="item in 6" :key="item" variant="rect" class="wb-skeleton-kpi" />
          </div>
          <el-skeleton-item variant="rect" class="wb-skeleton-card" />
        </template>
      </el-skeleton>
    </div>

    <el-result
      v-else-if="page.error && !page.data"
      class="wb-result"
      icon="error"
      :title="t('home.loadFailed')"
      :sub-title="page.error"
    >
      <template #extra>
        <el-button type="primary" @click="page.reload">{{ t('home.retry') }}</el-button>
      </template>
    </el-result>

    <template v-else-if="page.data">
      <WorkbenchHero
        :greeting="page.greeting"
        :display-name="page.displayName"
        :today="page.today"
        :subtitle="page.subtitle"
        :editing="page.layoutEditing"
        :saving="page.savingLayout"
        :dirty="page.layoutDirty"
        :loading="page.loading"
        :focus-active="focusActive"
        :overview-controls="overviewControls"
        @toggle-edit="page.toggleLayoutEditing"
        @save="page.saveLayoutChanges"
        @reset="page.resetLayoutChanges"
        @refresh="page.reload"
        @toggle-focus="toggleFocus"
      />

      <el-alert
        v-if="page.error"
        class="wb-alert"
        data-cy="workbench-error"
        type="warning"
        :title="page.error"
        show-icon
        :closable="false"
      />

      <WorkbenchKpiGrid
        :focus-active="focusActive"
        :kpis="page.kpis"
        @open="page.openKpi"
      />

      <el-alert
        v-if="page.layoutEditing"
        class="wb-alert"
        data-cy="workbench-layout-hint"
        type="info"
        :title="t('workbench.dragHint')"
        show-icon
        :closable="false"
      />

      <WorkbenchHiddenCards v-if="page.layoutEditing" :widgets="page.hiddenWidgets" @show="page.showWidget" />

      <section v-if="page.visibleWidgets.length" class="wb-grid" data-cy="workbench-widgets">
        <WorkbenchWidgetCard
          v-for="widget in page.visibleWidgets"
          :key="widget.name"
          :widget="widget"
          :span="page.widgetSpan(widget)"
          :editing="page.layoutEditing"
          :dragging="page.draggingName === widget.name"
          :class="{ 'wb-card--wide': page.isWide(widget) }"
          @dragstart="page.onDragStart"
          @dragend="page.onDragEnd"
          @drop="page.onDrop"
          @hide="page.hideWidget"
        >
          <WorkbenchMonitor
            v-if="page.isMonitor(widget)"
            :points="page.monitorPoints"
            :seconds="page.pollSeconds"
            @refresh="page.refreshMonitor"
          />
          <WorkbenchWidgetBody v-else :widget="page.presentWidget(widget)" />
        </WorkbenchWidgetCard>
      </section>

      <el-empty v-if="!page.hasContent" class="wb-empty" :description="t('home.empty')" />
    </template>
  </div>
</template>

<style lang="scss" scoped>
.workbench {
  display: flex;
  flex-direction: column;
  gap: 14px;
  width: 100%;
  max-width: 1530px;
  min-width: 0;
  margin: 0 auto;
  color: var(--el-text-color-primary);
}

.workbench--focus {
  gap: 10px;
}

.wb-skeleton {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.wb-skeleton :deep(.el-skeleton) {
  display: flex;
  flex-direction: column;
  gap: 14px;
}

.wb-skeleton-hero {
  width: 100%;
  height: 116px;
  border-radius: 18px;
}

.wb-skeleton-row {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.wb-skeleton-kpi {
  width: 100%;
  height: 106px;
  border-radius: 14px;
}

.wb-skeleton-card {
  width: 100%;
  height: 288px;
  border-radius: 15px;
}

.wb-result {
  padding: 24px 0;
  border: 1px solid var(--el-border-color);
  border-radius: 15px;
  background: var(--el-bg-color);
  box-shadow: var(--wb-shadow-card);
}

.wb-alert {
  margin: 0;
}

.wb-grid {
  display: grid;
  grid-template-columns: repeat(12, minmax(0, 1fr));
  align-items: stretch;
  gap: 14px;
}

.wb-empty {
  padding: 24px 0;
  border: 1px dashed var(--el-border-color-dark);
  border-radius: 15px;
  background: var(--el-bg-color);
}

@media (max-width: 1240px) {
  .wb-skeleton-row {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 760px) {
  .workbench {
    gap: 12px;
  }

  .wb-skeleton-row {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 9px;
  }

  .wb-grid {
    gap: 12px;
  }
}
</style>
