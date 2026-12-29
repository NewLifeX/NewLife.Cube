<script setup lang="ts">
/**
 * 审计日志专用工作区（Admin/Log）。
 *
 * 该页需要“概览 → 筛选 → 事件账本 → 上下文取证”的连续操作，元数据动态列表无法表达，
 * 因此采用 M3 整页定制；数据、筛选和明文证据仍全部来自既有 Admin/Log 接口。
 */
import { nextTick, ref } from 'vue';
import { useI18n } from 'vue-i18n';
import { Close } from '@element-plus/icons-vue';
import { installAuditLogMessages } from './auditLog.messages';
import { useAuditLogPage } from './useAuditLogPage';
import AuditLogHeader from './components/AuditLogHeader.vue';
import AuditLogStats from './components/AuditLogStats.vue';
import AuditLogFilters from './components/AuditLogFilters.vue';
import AuditLogList from './components/AuditLogList.vue';
import AuditLogDetail from './components/AuditLogDetail.vue';

defineOptions({ name: 'AdminLogPage' });

installAuditLogMessages();

const { t } = useI18n();
const page = useAuditLogPage();
const rootEl = ref<HTMLElement | null>(null);

/** 折叠/展开概览后，把焦点交给新出现的那个切换按钮，键盘用户不会丢失位置。 */
async function toggleOverview(): Promise<void> {
  page.toggleOverview();
  await nextTick();
  const state = page.overviewCollapsed ? 'collapsed' : 'expanded';
  rootEl.value
    ?.querySelector<HTMLElement>(`[data-role="overview-toggle"][data-overview-state="${state}"]`)
    ?.focus();
}
</script>

<template>
  <div
    ref="rootEl"
    class="audit-page"
    :class="{ 'is-narrow': page.isNarrow, 'is-overview-collapsed': page.overviewCollapsed }"
    data-cy="audit-log-page"
    data-testid="audit-log-page"
  >
    <AuditLogHeader />

    <AuditLogStats
      :overview="page.overview"
      :trend="page.trend"
      :loading="page.statsLoading"
      :failed="page.statsFailed"
      :updated-at="page.overviewUpdatedAt"
      :collapsed="page.overviewCollapsed"
      @toggle="toggleOverview"
    />

    <AuditLogFilters
      :filters="page.filters"
      :categories="page.meta.categories"
      :actions="page.meta.actions"
      @change="page.updateFilter"
      @reset="page.resetFilters"
      @clear-user="page.clearUserScope"
    />

    <el-alert
      v-if="page.error && page.rows.length"
      class="audit-page__alert"
      type="error"
      show-icon
      :closable="false"
      :title="page.error"
    />

    <div class="audit-workspace">
      <AuditLogList
        :groups="page.groups"
        :total="page.total"
        :page="page.state.page"
        :page-size="page.state.pageSize"
        :loading="page.loading"
        :error="page.error"
        :has-filters="page.hasFilters"
        :selected-id="page.selectedId"
        :dense="page.overviewCollapsed"
        :refreshing="page.refreshing"
        :overview-collapsed="page.overviewCollapsed"
        @select="page.selectRow"
        @page-change="page.setPage"
        @page-size-change="page.setPageSize"
        @retry="page.retryList"
        @clear-filters="page.resetFilters"
        @refresh="page.refresh"
        @expand-overview="toggleOverview"
      />

      <aside class="audit-detail-pane" :aria-label="t('auditLog.detailTitle')">
        <AuditLogDetail
          :row="page.selectedRow"
          :loading="page.loading && !page.rows.length"
          :trace-url-template="page.meta.traceUrlTemplate"
          @copy="page.copyPayload"
        />
      </aside>
    </div>

    <!-- 窄屏：列表独占工作区，选中事件后以抽屉呈现同一详情组件 -->
    <el-drawer
      v-model="page.drawerOpen"
      :with-header="false"
      size="min(480px, 92vw)"
      body-class="audit-drawer-body"
    >
      <div class="audit-drawer">
        <div class="audit-drawer__bar">
          <span class="audit-drawer__title">{{ t('auditLog.detailTitle') }}</span>
          <el-button
            circle
            text
            :icon="Close"
            :aria-label="t('auditLog.detailClose')"
            @click="page.drawerOpen = false"
          />
        </div>
        <div class="audit-drawer__body">
          <AuditLogDetail
            v-if="page.selectedRow"
            :key="page.selectedRow.id"
            :row="page.selectedRow"
            :loading="false"
            :trace-url-template="page.meta.traceUrlTemplate"
            @copy="page.copyPayload"
          />
        </div>
      </div>
    </el-drawer>
  </div>
</template>

<style scoped lang="scss">
.audit-page {
  display: flex;
  flex-direction: column;
  gap: 12px;
  height: 100%;
  width: 100%;
  max-width: var(--cube-layout-content-max-width, 1530px);
  min-height: 0;
  min-width: 0;
  margin: 0 auto;
  box-sizing: border-box;
  color: var(--el-text-color-primary);
}

.audit-workspace {
  display: grid;
  grid-template-columns: minmax(0, 1.08fr) minmax(380px, 0.92fr);
  flex: 1 1 0;
  height: auto;
  min-height: 360px;
  overflow: hidden;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.audit-detail-pane {
  min-width: 0;
  min-height: 0;
  overflow: hidden;
  border-left: 1px solid var(--el-border-color-lighter);
}

.audit-page__alert {
  margin: 0;
}

.audit-page.is-narrow .audit-workspace {
  grid-template-columns: minmax(0, 1fr);
  height: auto;
}

.audit-page.is-narrow {
  height: auto;
}

.audit-page.is-narrow .audit-detail-pane {
  display: none;
}

.audit-page.is-narrow .audit-ledger {
  height: min(64dvh, 620px);
  min-height: 430px;
}

.audit-page.is-narrow.is-overview-collapsed .audit-ledger {
  height: min(72dvh, 720px);
  min-height: 460px;
}

.audit-drawer {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
  background: var(--el-bg-color);
}

.audit-drawer__bar {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex: none;
  min-height: 46px;
  box-sizing: border-box;
  padding: 6px 10px 6px 16px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.audit-drawer__title {
  color: var(--el-text-color-regular);
  font-size: 13px;
  font-weight: 600;
}

.audit-drawer__body {
  flex: 1;
  min-height: 0;
  overflow: hidden;
}

:global(.audit-drawer-body) {
  display: flex;
  flex-direction: column;
  padding: 0 !important;
  overflow: hidden;
}

@media (max-width: 760px) {
  .audit-page {
    gap: 10px;
  }

  .audit-workspace {
    border-radius: 14px;
  }

  .audit-page.is-narrow .audit-ledger {
    height: min(58dvh, 560px);
    min-height: 400px;
  }

  .audit-page.is-narrow.is-overview-collapsed .audit-ledger {
    height: min(70dvh, 680px);
    min-height: 460px;
  }
}
</style>
