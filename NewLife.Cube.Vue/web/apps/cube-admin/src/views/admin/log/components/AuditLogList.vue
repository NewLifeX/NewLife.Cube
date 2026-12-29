<script setup lang="ts">
/**
 * 事件账本：按自然日分组的审计记录列表、空态、局部加载遮罩与分页。
 * 桌面端选中行驱动右侧常驻详情；窄屏由父级在选中后打开抽屉。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import PageHelpButton from '@newlifex/cube-vue/core/views/components/PageHelpButton.vue';
import {
  ArrowDown,
  CircleCheckFilled,
  CircleCloseFilled,
  Loading,
  Lock,
  Refresh,
  RefreshLeft,
  RefreshRight,
  Sort,
  Tickets,
} from '@element-plus/icons-vue';
import {
  PAGE_SIZE_OPTIONS,
  type AuditLogDateGroupView,
  type AuditLogRow,
  type AuditLogRowView,
} from '../auditLog.logic';
import { installAuditLogMessages } from '../auditLog.messages';

defineOptions({ name: 'AuditLogList' });

installAuditLogMessages();

const props = defineProps<{
  groups: AuditLogDateGroupView[];
  total: number;
  page: number;
  pageSize: number;
  loading: boolean;
  error: string;
  hasFilters: boolean;
  selectedId: string | null;
  dense?: boolean;
  refreshing: boolean;
  overviewCollapsed: boolean;
}>();

const emit = defineEmits<{
  select: [row: AuditLogRow];
  pageChange: [page: number];
  pageSizeChange: [size: number];
  retry: [];
  clearFilters: [];
  refresh: [];
  expandOverview: [];
}>();

const { t, locale } = useI18n();

const formattedTotal = computed(() => {
  try {
    return new Intl.NumberFormat(locale.value).format(props.total);
  } catch {
    return props.total.toLocaleString();
  }
});
const totalParts = computed(() => {
  const marker = '__audit_total__';
  const template = t('auditLog.ledgerTotal', { total: marker });
  const parts: Array<{ kind: 'text' | 'number'; value: string }> = [];
  for (const segment of template.split(/(__audit_total__)/g)) {
    if (!segment) continue;
    if (segment === marker) parts.push({ kind: 'number', value: formattedTotal.value });
    else parts.push({ kind: 'text', value: segment });
  }
  if (!parts.some((part) => part.kind === 'number')) {
    parts.push({ kind: 'number', value: formattedTotal.value });
  }
  return parts;
});

function groupLabel(group: AuditLogDateGroupView): string {
  if (group.isToday) return t('auditLog.dateTodayWithDate', { date: group.shortDate });
  if (group.isYesterday) return t('auditLog.dateYesterdayWithDate', { date: group.shortDate });
  return group.isCurrentYear ? group.shortDate : group.fullDate;
}

function rowAria(row: AuditLogRowView): string {
  return t('auditLog.rowAria', {
    action: row.action || t('auditLog.unknownAction'),
    time: row.timeText,
    result: row.success ? t('auditLog.outcomeSuccess') : t('auditLog.outcomeFailed'),
  });
}

function onPageChange(next: number): void {
  if (next === props.page) return;
  emit('pageChange', next);
}

function onPageSizeChange(next: number): void {
  if (next === props.pageSize) return;
  emit('pageSizeChange', next);
}
</script>

<template>
  <section class="audit-ledger" :class="{ 'is-dense': dense }" aria-labelledby="audit-ledger-title">
    <header class="audit-ledger__head">
      <div class="audit-ledger__heading">
        <h2 id="audit-ledger-title" class="audit-ledger__title">{{ t('auditLog.ledgerTitle') }}</h2>
        <span class="audit-ledger__sort">
          <el-icon aria-hidden="true"><Sort /></el-icon>
          {{ t('auditLog.newestFirst') }}
        </span>
      </div>

      <div class="audit-ledger__tools">
        <button
          v-if="overviewCollapsed"
          type="button"
          class="audit-ledger__overview-btn"
          data-role="overview-toggle"
          data-overview-state="collapsed"
          aria-expanded="false"
          aria-controls="audit-overview-panel"
          :title="t('auditLog.expandOverviewHint')"
          data-testid="audit-overview-toggle"
          @click="$emit('expandOverview')"
        >
          <el-icon aria-hidden="true"><ArrowDown /></el-icon>
          <span>{{ t('auditLog.expandOverview') }}</span>
        </button>
        <PageHelpButton :title="t('auditLog.title')" :description="t('auditLog.pageHelp')" />
        <el-tooltip :content="t('auditLog.readonlyHint')" placement="bottom-end" :show-after="250">
          <span
            class="audit-ledger__readonly"
            tabindex="0"
            role="note"
            :aria-label="t('auditLog.readonlyHint')"
            :title="t('auditLog.readonlyHint')"
            data-testid="audit-readonly"
          >
            <el-icon aria-hidden="true"><Lock /></el-icon>
            <span>{{ t('auditLog.readonly') }}</span>
          </span>
        </el-tooltip>
        <el-button
          :icon="Refresh"
          :loading="refreshing"
          data-testid="audit-refresh"
          @click="$emit('refresh')"
        >
          {{ t('auditLog.refresh') }}
        </el-button>
      </div>
    </header>

    <div class="audit-ledger__body" :aria-busy="loading">
      <div v-if="loading && !groups.length" class="audit-ledger__skeleton" aria-hidden="true">
        <div v-for="item in 4" :key="item" class="audit-row-skeleton">
          <el-skeleton animated>
            <template #template>
              <div class="audit-row-skeleton__layout">
                <el-skeleton-item variant="circle" class="audit-row-skeleton__dot" />
                <div class="audit-row-skeleton__main">
                  <el-skeleton-item variant="text" class="audit-row-skeleton__title" />
                  <el-skeleton-item variant="text" class="audit-row-skeleton__summary" />
                  <el-skeleton-item variant="text" class="audit-row-skeleton__meta" />
                </div>
                <el-skeleton-item variant="text" class="audit-row-skeleton__time" />
              </div>
            </template>
          </el-skeleton>
        </div>
      </div>

      <div v-else-if="!groups.length" class="audit-ledger__state">
        <div class="audit-state__icon" aria-hidden="true">
          <el-icon><Tickets /></el-icon>
        </div>
        <strong class="audit-state__title">
          {{ error ? t('auditLog.loadFailed') : t('auditLog.ledgerEmptyTitle') }}
        </strong>
        <p class="audit-state__hint">{{ error || t('auditLog.ledgerEmptyHint') }}</p>
        <el-button
          v-if="error"
          type="primary"
          plain
          :icon="RefreshRight"
          data-testid="audit-list-retry"
          @click="$emit('retry')"
        >
          {{ t('auditLog.retry') }}
        </el-button>
        <el-button
          v-else-if="hasFilters"
          type="primary"
          plain
          :icon="RefreshLeft"
          data-testid="audit-empty-clear"
          @click="$emit('clearFilters')"
        >
          {{ t('auditLog.clearAllFilters') }}
        </el-button>
      </div>

      <template v-else>
        <div v-for="group in groups" :key="group.key" class="audit-group">
          <div class="audit-group__head">
            <span class="audit-group__date">{{ groupLabel(group) }}</span>
            <span class="audit-group__line" aria-hidden="true" />
          </div>
          <div class="audit-rows" role="listbox" :aria-label="t('auditLog.ledgerAria')">
            <button
              v-for="row in group.rows"
              :key="row.id"
              type="button"
              role="option"
              class="audit-row"
              :class="{ 'is-active': row.id === selectedId, 'is-failed': !row.success }"
              :aria-selected="row.id === selectedId"
              :aria-label="rowAria(row)"
              :data-log-id="row.id"
              @click="emit('select', row)"
            >
              <span class="audit-row__rail" aria-hidden="true">
                <span class="audit-row__dot">
                  <el-icon>
                    <CircleCheckFilled v-if="row.success" />
                    <CircleCloseFilled v-else />
                  </el-icon>
                </span>
              </span>

              <span class="audit-row__main">
                <span class="audit-row__top">
                  <strong class="audit-row__action">
                    {{ row.action || t('auditLog.unknownAction') }}
                  </strong>
                  <span class="audit-row__category">
                    {{ row.category || t('auditLog.unknownCategory') }}
                  </span>
                </span>
                <span class="audit-row__summary">
                  {{ row.summary || t('auditLog.detailEmptyRemark') }}
                </span>
                <span class="audit-row__meta">
                  <span class="audit-row__actor">
                    <span class="audit-row__avatar" aria-hidden="true">{{ row.initial }}</span>
                    <span class="audit-row__name">
                      {{ row.userName || t('auditLog.unknownUser') }}
                    </span>
                  </span>
                  <span class="audit-row__sep" aria-hidden="true">·</span>
                  <span class="audit-row__place">
                    {{ row.createAddress || row.createIP || t('auditLog.unknownSource') }}
                  </span>
                </span>
              </span>

              <span class="audit-row__aside">
                <time class="audit-row__time">{{ row.timeText }}</time>
                <span class="audit-row__result">
                  {{ row.success ? t('auditLog.outcomeSuccess') : t('auditLog.outcomeFailed') }}
                </span>
              </span>
            </button>
          </div>
        </div>
      </template>

      <div v-if="loading && groups.length" class="audit-ledger__veil" aria-hidden="true">
        <el-icon class="audit-ledger__spinner"><Loading /></el-icon>
      </div>
    </div>

    <footer class="audit-ledger__foot">
      <span class="audit-ledger__foot-count" aria-live="polite" data-testid="audit-total">
        <template v-for="(part, index) in totalParts" :key="index">
          <strong v-if="part.kind === 'number'" class="audit-ledger__foot-num">
            {{ part.value }}
          </strong>
          <template v-else>{{ part.value }}</template>
        </template>
      </span>
      <div v-if="total > 0" class="audit-ledger__pager">
        <el-pagination
          size="small"
          :current-page="page"
          :page-size="pageSize"
          :page-sizes="[...PAGE_SIZE_OPTIONS]"
          :pager-count="5"
          :total="total"
          layout="sizes, prev, pager, next"
          @current-change="onPageChange"
          @size-change="onPageSizeChange"
        />
      </div>
    </footer>
  </section>
</template>

<style scoped lang="scss">
.audit-ledger {
  display: flex;
  flex-direction: column;
  min-width: 0;
  min-height: 0;
}

.audit-ledger__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex: none;
  flex-wrap: wrap;
  gap: 6px 12px;
  min-height: 48px;
  box-sizing: border-box;
  padding: 10px 18px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.audit-ledger__heading {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  min-width: 0;
}

.audit-ledger__title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 15px;
  font-weight: 600;
  line-height: 1.4;
}

.audit-ledger__tools {
  display: flex;
  align-items: center;
  flex: 0 1 auto;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 6px 8px;
  min-width: 0;
}

.audit-ledger__overview-btn {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  height: 28px;
  padding: 0 9px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 9px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 550;
  line-height: 28px;
  white-space: nowrap;
  cursor: pointer;
  transition:
    background-color 0.15s,
    color 0.15s,
    border-color 0.15s;
}

.audit-ledger__overview-btn:hover {
  border-color: var(--el-color-primary-light-5);
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
}

.audit-ledger__overview-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.audit-ledger__overview-btn .el-icon {
  font-size: 12px;
}

.audit-ledger__readonly {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  height: 28px;
  padding: 0 10px;
  border: 1px solid color-mix(in srgb, var(--el-color-success) 20%, transparent);
  border-radius: 999px;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 12px;
  font-weight: 550;
  white-space: nowrap;
  cursor: default;
  outline: none;
}

.audit-ledger__readonly:focus-visible {
  box-shadow: 0 0 0 2px color-mix(in srgb, var(--el-color-success) 26%, transparent);
}

.audit-ledger__readonly .el-icon {
  font-size: 13px;
}

.audit-ledger__sort {
  display: inline-flex;
  align-items: center;
  gap: 3px;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  white-space: nowrap;
}

.audit-ledger__body {
  position: relative;
  flex: 1;
  min-height: 0;
  overflow-y: auto;
  overscroll-behavior: contain;
  padding: 2px 8px 8px;
  scrollbar-width: thin;
  scrollbar-color: var(--el-border-color-dark) transparent;
}

.audit-group + .audit-group {
  margin-top: 2px;
}

.audit-group__head {
  position: sticky;
  top: 0;
  z-index: 2;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 9px 10px 5px;
  background: var(--el-bg-color);
}

.audit-group__date {
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  letter-spacing: 0.02em;
  line-height: 18px;
}

.audit-group__line {
  flex: 1;
  height: 1px;
  background: var(--el-border-color-lighter);
}

.audit-row {
  position: relative;
  display: grid;
  grid-template-columns: 26px minmax(0, 1fr) auto;
  align-items: start;
  column-gap: 9px;
  width: 100%;
  box-sizing: border-box;
  padding: 10px 10px 10px 8px;
  border: 1px solid transparent;
  border-radius: 12px;
  background: transparent;
  color: inherit;
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.audit-row + .audit-row {
  margin-top: 2px;
}

.audit-ledger.is-dense .audit-group__head {
  padding-top: 7px;
  padding-bottom: 4px;
}

.audit-ledger.is-dense .audit-row {
  padding-top: 7px;
  padding-bottom: 7px;
}

.audit-ledger.is-dense .audit-row + .audit-row {
  margin-top: 1px;
}

.audit-ledger.is-dense .audit-row__main {
  gap: 2px;
}

.audit-row:hover {
  background: var(--el-fill-color-light);
}

.audit-row:focus-visible {
  outline: none;
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 2px color-mix(in srgb, var(--el-color-primary) 18%, transparent);
}

.audit-row.is-active {
  border-color: color-mix(in srgb, var(--el-color-primary) 26%, transparent);
  background: var(--el-color-primary-light-9);
}

.audit-row.is-active::before {
  position: absolute;
  top: 14px;
  bottom: 14px;
  left: 0;
  width: 3px;
  border-radius: 0 3px 3px 0;
  background: var(--el-color-primary);
  content: '';
}

.audit-row.is-failed.is-active {
  border-color: color-mix(in srgb, var(--el-color-danger) 24%, transparent);
  background: color-mix(in srgb, var(--el-color-danger-light-9) 72%, var(--el-bg-color));
}

.audit-row.is-failed.is-active::before {
  background: var(--el-color-danger);
}

.audit-row__rail {
  display: flex;
  justify-content: center;
  padding-top: 1px;
}

.audit-row__dot {
  display: grid;
  place-items: center;
  width: 24px;
  height: 24px;
  border-radius: 50%;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 16px;
}

.audit-row.is-failed .audit-row__dot {
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
}

.audit-row__main {
  display: flex;
  flex-direction: column;
  gap: 3px;
  min-width: 0;
}

.audit-row__top {
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
}

.audit-row__action {
  overflow: hidden;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
  line-height: 1.45;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-row__category {
  flex: none;
  padding: 1px 6px;
  border-radius: 5px;
  background: var(--el-fill-color);
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  font-weight: 500;
  line-height: 1.55;
  white-space: nowrap;
}

.audit-row.is-active .audit-row__category {
  background: color-mix(in srgb, var(--el-bg-color) 72%, transparent);
  color: var(--el-text-color-regular);
}

.audit-row__summary {
  display: -webkit-box;
  overflow: hidden;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  line-height: 1.55;
  overflow-wrap: anywhere;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
  line-clamp: 2;
}

.audit-row__meta {
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  line-height: 1.4;
}

.audit-row__actor {
  display: inline-flex;
  align-items: center;
  flex: 0 1 auto;
  gap: 5px;
  min-width: 0;
}

.audit-row__avatar {
  display: grid;
  place-items: center;
  width: 18px;
  height: 18px;
  flex: none;
  border-radius: 6px;
  background: var(--el-fill-color-darker);
  color: var(--el-text-color-regular);
  font-size: 10px;
  font-weight: 650;
  line-height: 18px;
}

.audit-row.is-active .audit-row__avatar {
  background: var(--el-bg-color);
  color: var(--el-color-primary);
}

.audit-row__name {
  overflow: hidden;
  max-width: 150px;
  color: var(--el-text-color-regular);
  font-weight: 500;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-row__sep {
  flex: none;
  color: var(--el-text-color-placeholder);
}

.audit-row__place {
  overflow: hidden;
  min-width: 0;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-row__aside {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  flex: none;
  gap: 4px;
  padding-top: 1px;
}

.audit-row__time {
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
  line-height: 1.45;
  white-space: nowrap;
}

.audit-row__result {
  display: inline-flex;
  align-items: center;
  height: 19px;
  padding: 0 6px;
  border-radius: 6px;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 10.5px;
  font-weight: 600;
  line-height: 19px;
  white-space: nowrap;
}

.audit-row.is-failed .audit-row__result {
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
}

.audit-row.is-active .audit-row__result {
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.audit-ledger__foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex: none;
  flex-wrap: wrap;
  gap: 6px 12px;
  min-height: 48px;
  box-sizing: border-box;
  padding: 8px 14px 8px 18px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.audit-ledger__foot-count {
  display: inline-block;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.5;
  font-variant-numeric: tabular-nums;
  white-space: pre;
}

.audit-ledger__foot-num {
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 650;
  letter-spacing: 0.01em;
}

.audit-ledger__pager {
  min-width: 0;
}

.audit-ledger__pager :deep(.el-pagination) {
  flex-wrap: wrap;
  row-gap: 6px;
  justify-content: flex-end;
}

.audit-ledger__state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 280px;
  padding: 28px 20px;
  box-sizing: border-box;
  text-align: center;
}

.audit-state__icon {
  display: grid;
  place-items: center;
  width: 46px;
  height: 46px;
  border-radius: 15px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-placeholder);
  font-size: 21px;
}

.audit-state__title {
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 600;
  line-height: 1.5;
}

.audit-state__hint {
  max-width: 360px;
  margin: 0 0 6px;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.7;
}

.audit-ledger__skeleton {
  padding: 10px 6px 4px;
}

.audit-row-skeleton {
  padding: 12px 6px;
}

.audit-row-skeleton__layout {
  display: grid;
  grid-template-columns: 26px minmax(0, 1fr) 56px;
  align-items: start;
  column-gap: 9px;
}

.audit-row-skeleton__dot {
  width: 24px;
  height: 24px;
}

.audit-row-skeleton__main {
  display: flex;
  flex-direction: column;
  gap: 8px;
  padding-top: 2px;
}

.audit-row-skeleton__title {
  width: 36%;
  height: 14px;
}

.audit-row-skeleton__summary {
  width: 86%;
  height: 12px;
}

.audit-row-skeleton__meta {
  width: 56%;
  height: 11px;
}

.audit-row-skeleton__time {
  width: 48px;
  height: 11px;
}

.audit-ledger__veil {
  position: absolute;
  inset: 0;
  z-index: 4;
  display: grid;
  place-items: center;
  border-radius: 12px;
  background: color-mix(in srgb, var(--el-bg-color) 62%, transparent);
  backdrop-filter: blur(1px);
}

.audit-ledger__spinner {
  color: var(--el-color-primary);
  font-size: 24px;
  animation: audit-spin 0.9s linear infinite;
}

@keyframes audit-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 760px) {
  .audit-ledger__head {
    padding: 10px 14px;
  }

  .audit-ledger__body {
    padding: 2px 6px 8px;
  }

  .audit-row {
    grid-template-columns: 24px minmax(0, 1fr) auto;
    column-gap: 7px;
    padding: 10px 8px 10px 6px;
  }

  .audit-row__summary {
    -webkit-line-clamp: 3;
    line-clamp: 3;
  }

  .audit-ledger__foot {
    padding: 8px 10px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .audit-ledger__spinner {
    animation: none;
  }
}
</style>
