<script setup lang="ts">
/**
 * 审计事件详情：结构化变更前后对照、操作上下文与始终只读的原始记录。
 *
 * 桌面端常驻于事件账本右侧；窄屏由父级复用在抽屉内。
 * 原文只经文本插值输出，不使用 v-html，避免历史日志里的 HTML 被解释执行。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import {
  ArrowDown,
  CircleCheckFilled,
  CircleCloseFilled,
  CopyDocument,
  Document,
  Right,
  TopRight,
} from '@element-plus/icons-vue';
import {
  buildCopySummary,
  dateOfLogTime,
  formatDetailTime,
  initialOf,
  isTimeOnly,
  parseStructuredRemark,
  resolveTraceUrl,
  shortenMiddle,
  type AuditLogRow,
  type CopySummaryLabels,
} from '../auditLog.logic';
import { installAuditLogMessages } from '../auditLog.messages';

defineOptions({ name: 'AuditLogDetail' });

installAuditLogMessages();

const props = defineProps<{
  row: AuditLogRow | null;
  loading: boolean;
  traceUrlTemplate: string;
}>();

const emit = defineEmits<{
  copy: [payload: { text: string; message: string }];
}>();

const { t } = useI18n();

const parts = computed(() => (props.row ? parseStructuredRemark(props.row.remark) : null));
const traceUrl = computed(() =>
  props.row ? resolveTraceUrl(props.traceUrlTemplate, props.row.traceId) : '',
);
const dateCaption = computed(() => {
  const row = props.row;
  if (!row?.createTime) return '';
  return isTimeOnly(row.createTime) ? t('auditLog.dateToday') : dateOfLogTime(row.createTime);
});
const narrative = computed(() => {
  const row = props.row;
  if (!row) return '';
  const params = {
    user: row.userName || t('auditLog.unknownUser'),
    action: row.action || t('auditLog.unknownAction'),
  };
  return row.success
    ? t('auditLog.detailNarrativeSuccess', params)
    : t('auditLog.detailNarrativeFailed', params);
});

function copyId(): void {
  const row = props.row;
  if (!row?.id) return;
  emit('copy', { text: row.id, message: t('auditLog.detailCopied') });
}

function copySummary(): void {
  const row = props.row;
  if (!row) return;
  const labels: CopySummaryLabels = {
    title: t('auditLog.copyTitle'),
    eventId: t('auditLog.detailEventId'),
    time: t('auditLog.detailTime'),
    actor: t('auditLog.detailActor'),
    category: t('auditLog.categoryLabel'),
    action: t('auditLog.actionLabel'),
    result: t('auditLog.resultLabel'),
    success: t('auditLog.outcomeSuccess'),
    failed: t('auditLog.outcomeFailed'),
    source: t('auditLog.detailSource'),
    detail: t('auditLog.detailContentTitle'),
    unknownUser: t('auditLog.unknownUser'),
    unknownCategory: t('auditLog.unknownCategory'),
    unknownAction: t('auditLog.unknownAction'),
    unknownSource: t('auditLog.unknownSource'),
    emptyRemark: t('auditLog.detailEmptyRemark'),
    today: t('auditLog.dateToday'),
    trace: t('auditLog.detailTrace'),
  };
  emit('copy', {
    text: buildCopySummary(row, labels),
    message: t('auditLog.detailSummaryCopied'),
  });
}
</script>

<template>
  <div v-if="loading" class="audit-detail audit-detail--state" aria-busy="true">
    <div class="audit-detail__state-inner">
      <el-skeleton animated>
        <template #template>
          <div class="audit-detail-skeleton__head">
            <el-skeleton-item variant="circle" class="audit-detail-skeleton__glyph" />
            <div class="audit-detail-skeleton__title-group">
              <el-skeleton-item variant="text" class="audit-detail-skeleton__eyebrow" />
              <el-skeleton-item variant="h3" class="audit-detail-skeleton__title" />
            </div>
          </div>
          <el-skeleton-item variant="text" class="audit-detail-skeleton__hint" />
          <el-skeleton-item variant="rect" class="audit-detail-skeleton__block" />
          <el-skeleton-item variant="rect" class="audit-detail-skeleton__block" />
          <el-skeleton-item variant="text" class="audit-detail-skeleton__line" />
          <el-skeleton-item variant="text" class="audit-detail-skeleton__line" />
        </template>
      </el-skeleton>
    </div>
  </div>

  <div v-else-if="!row" class="audit-detail audit-detail--empty" data-testid="audit-detail-empty">
    <div class="audit-detail__empty-art" aria-hidden="true">
      <el-icon><Document /></el-icon>
    </div>
    <strong class="audit-detail__empty-title">{{ t('auditLog.detailEmptyTitle') }}</strong>
    <p class="audit-detail__empty-hint">{{ t('auditLog.detailEmptyHint') }}</p>
  </div>

  <article v-else class="audit-detail" data-testid="audit-detail">
    <header class="audit-detail__header">
      <div class="audit-detail__headline">
        <span class="audit-detail__glyph" :class="{ 'is-failed': !row.success }" aria-hidden="true">
          <el-icon>
            <CircleCheckFilled v-if="row.success" />
            <CircleCloseFilled v-else />
          </el-icon>
        </span>
        <div class="audit-detail__title-copy">
          <div class="audit-detail__eyebrow">
            <span>{{ row.category || t('auditLog.unknownCategory') }}</span>
            <template v-if="dateCaption">
              <span aria-hidden="true">·</span>
              <span>{{ dateCaption }}</span>
            </template>
          </div>
          <h2 class="audit-detail__title">{{ row.action || t('auditLog.unknownAction') }}</h2>
        </div>
        <el-tooltip
          :content="t('auditLog.detailCopySummary')"
          placement="bottom-end"
          :show-after="200"
        >
          <el-button
            class="audit-detail__copy"
            circle
            text
            :icon="CopyDocument"
            :aria-label="t('auditLog.detailCopySummary')"
            data-testid="audit-copy-summary"
            @click="copySummary"
          />
        </el-tooltip>
      </div>

      <div class="audit-detail__verdict">
        <span class="audit-detail__badge" :class="{ 'is-failed': !row.success }">
          {{ row.success ? t('auditLog.detailOutcomeSuccess') : t('auditLog.detailOutcomeFailed') }}
        </span>
        <p class="audit-detail__narrative">{{ narrative }}</p>
      </div>
    </header>

    <div class="audit-detail__body">
      <section class="detail-section" aria-labelledby="audit-detail-content-title">
        <div class="detail-section__head">
          <h3 id="audit-detail-content-title" class="detail-section__title">
            {{ t('auditLog.detailContentTitle') }}
          </h3>
          <span v-if="parts?.length" class="detail-section__count">
            {{ t('auditLog.detailContentCount', { count: parts.length }) }}
          </span>
        </div>

        <div v-if="parts?.length" class="change-list">
          <div
            v-for="(part, index) in parts"
            :key="`${part.label}-${index}`"
            class="change-item"
            :class="{ 'is-changed': part.changed }"
          >
            <div class="change-item__head">
              <span class="change-item__label">{{ part.label }}</span>
              <span v-if="part.changed" class="change-item__tag">
                {{ t('auditLog.detailChanged') }}
              </span>
            </div>
            <div v-if="part.changed" class="change-item__diff">
              <div class="diff-panel diff-panel--before">
                <span class="diff-panel__caption">{{ t('auditLog.detailBefore') }}</span>
                <span class="diff-panel__value">{{ part.before || '—' }}</span>
              </div>
              <span class="diff-panel__arrow" aria-hidden="true">
                <el-icon><Right /></el-icon>
              </span>
              <div class="diff-panel diff-panel--after">
                <span class="diff-panel__caption">{{ t('auditLog.detailAfter') }}</span>
                <span class="diff-panel__value">{{ part.after || '—' }}</span>
              </div>
            </div>
            <div v-else class="change-item__single">
              <span class="diff-panel__value">{{ part.value || '—' }}</span>
            </div>
          </div>
        </div>

        <div v-else-if="row.remark.trim()" class="detail-prose">{{ row.remark }}</div>

        <div v-else class="detail-empty-remark">
          <span class="detail-empty-remark__icon" aria-hidden="true">
            <el-icon><Document /></el-icon>
          </span>
          <span>{{ t('auditLog.detailEmptyRemark') }}</span>
        </div>
      </section>

      <section class="detail-section" aria-labelledby="audit-detail-context-title">
        <div class="detail-section__head">
          <h3 id="audit-detail-context-title" class="detail-section__title">
            {{ t('auditLog.detailContextTitle') }}
          </h3>
        </div>
        <dl class="detail-meta">
          <div class="detail-meta__row">
            <dt>{{ t('auditLog.detailActor') }}</dt>
            <dd>
              <span class="detail-avatar" aria-hidden="true">{{ initialOf(row.userName) }}</span>
              <span>{{ row.userName || t('auditLog.unknownUser') }}</span>
            </dd>
          </div>
          <div class="detail-meta__row">
            <dt>{{ t('auditLog.detailSource') }}</dt>
            <dd>
              <span>{{ row.createAddress || t('auditLog.unknownSource') }}</span>
              <code v-if="row.createIP" class="detail-chip detail-mono">{{ row.createIP }}</code>
            </dd>
          </div>
          <div class="detail-meta__row">
            <dt>{{ t('auditLog.detailTime') }}</dt>
            <dd class="detail-meta__time">
              {{ formatDetailTime(row.createTime, t('auditLog.dateToday')) }}
            </dd>
          </div>
          <div class="detail-meta__row">
            <dt>{{ t('auditLog.detailEventId') }}</dt>
            <dd>
              <code class="detail-id detail-mono">{{ row.id }}</code>
              <el-tooltip :content="t('auditLog.detailCopyId')" placement="top" :show-after="200">
                <button
                  type="button"
                  class="audit-icon-btn"
                  :aria-label="t('auditLog.detailCopyId')"
                  data-testid="audit-copy-id"
                  @click="copyId"
                >
                  <el-icon><CopyDocument /></el-icon>
                </button>
              </el-tooltip>
            </dd>
          </div>
          <div v-if="row.traceId" class="detail-meta__row">
            <dt>{{ t('auditLog.detailTrace') }}</dt>
            <dd>
              <el-tooltip
                v-if="traceUrl"
                :content="t('auditLog.detailTraceHint')"
                placement="top"
                :show-after="200"
              >
                <a
                  class="detail-trace-link"
                  :href="traceUrl"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  <span class="detail-mono">{{ shortenMiddle(row.traceId) }}</span>
                  <el-icon aria-hidden="true"><TopRight /></el-icon>
                </a>
              </el-tooltip>
              <code v-else class="detail-chip detail-mono">{{ row.traceId }}</code>
            </dd>
          </div>
        </dl>
      </section>

      <details class="raw-record">
        <summary class="raw-record__summary">
          <span class="raw-record__summary-main">
            <el-icon aria-hidden="true"><Document /></el-icon>
            <span>{{ t('auditLog.detailRawTitle') }}</span>
          </span>
          <span class="raw-record__meta">
            <span class="raw-record__count">
              {{ t('auditLog.detailRawCount', { count: row.remark.length }) }}
            </span>
            <el-icon class="raw-record__chevron" aria-hidden="true"><ArrowDown /></el-icon>
          </span>
        </summary>
        <pre v-if="row.remark" class="raw-record__body">{{ row.remark }}</pre>
        <p v-else class="raw-record__empty">{{ t('auditLog.detailRawEmpty') }}</p>
      </details>
    </div>
  </article>
</template>

<style scoped lang="scss">
.audit-detail {
  display: flex;
  flex-direction: column;
  width: 100%;
  height: 100%;
  min-width: 0;
  min-height: 0;
  background: var(--el-bg-color);
}

.audit-detail--empty {
  align-items: center;
  justify-content: center;
  gap: 8px;
  padding: 28px;
  box-sizing: border-box;
  text-align: center;
}

.audit-detail__empty-art {
  display: grid;
  place-items: center;
  width: 52px;
  height: 52px;
  margin-bottom: 4px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 17px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-placeholder);
  font-size: 23px;
}

.audit-detail__empty-title {
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 600;
}

.audit-detail__empty-hint {
  max-width: 280px;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.7;
}

.audit-detail__header {
  flex: none;
  padding: 16px 20px 13px;
  border-bottom: 1px solid var(--el-border-color-lighter);
  background: linear-gradient(
    180deg,
    color-mix(in srgb, var(--el-color-primary-light-9) 52%, var(--el-bg-color)) 0%,
    var(--el-bg-color) 100%
  );
}

.audit-detail__headline {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  min-width: 0;
}

.audit-detail__glyph {
  display: grid;
  place-items: center;
  width: 36px;
  height: 36px;
  flex: none;
  border-radius: 12px;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 22px;
}

.audit-detail__glyph.is-failed {
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
}

.audit-detail__title-copy {
  flex: 1;
  min-width: 0;
  padding-top: 1px;
}

.audit-detail__eyebrow {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px;
  margin-bottom: 2px;
  color: var(--el-text-color-secondary);
  font-size: 11.5px;
  font-weight: 500;
  line-height: 1.5;
}

.audit-detail__title {
  margin: 0;
  overflow-wrap: anywhere;
  color: var(--el-text-color-primary);
  font-size: 19px;
  font-weight: 650;
  letter-spacing: -0.01em;
  line-height: 1.35;
}

.audit-detail__copy {
  flex: none;
  margin: -2px -4px 0 0;
  color: var(--el-text-color-secondary);
}

.audit-detail__verdict {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  margin-top: 10px;
  padding-left: 46px;
}

.audit-detail__badge {
  display: inline-flex;
  align-items: center;
  flex: none;
  height: 22px;
  padding: 0 8px;
  border-radius: 7px;
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
  font-size: 11px;
  font-weight: 600;
  line-height: 22px;
  white-space: nowrap;
}

.audit-detail__badge.is-failed {
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
}

.audit-detail__narrative {
  margin: 1px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.65;
}

.audit-detail__body {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 18px;
  min-height: 0;
  overflow-y: auto;
  overscroll-behavior: contain;
  padding: 16px 20px 24px;
  scrollbar-width: thin;
  scrollbar-color: var(--el-border-color-dark) transparent;
}

.audit-detail__body > * {
  flex: 0 0 auto;
}

.detail-section {
  min-width: 0;
}

.detail-section__head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 9px;
}

.detail-section__title {
  margin: 0;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 650;
  line-height: 1.5;
}

.detail-section__count {
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.change-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.change-item {
  min-width: 0;
  padding: 10px 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 11px;
  background: var(--el-fill-color-light);
}

.change-item__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-width: 0;
}

.change-item__label {
  overflow-wrap: anywhere;
  color: var(--el-text-color-regular);
  font-size: 12px;
  font-weight: 600;
  line-height: 1.5;
}

.change-item__tag {
  flex: none;
  padding: 1px 6px;
  border-radius: 5px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 10.5px;
  font-weight: 550;
  line-height: 1.55;
  white-space: nowrap;
}

.change-item__diff {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 16px minmax(0, 1fr);
  align-items: stretch;
  gap: 5px;
  margin-top: 8px;
}

.diff-panel {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;
  padding: 7px 9px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-bg-color);
}

.diff-panel--before {
  color: var(--el-text-color-secondary);
}

.diff-panel--after {
  border-color: color-mix(in srgb, var(--el-color-primary) 28%, transparent);
  color: var(--el-text-color-primary);
}

.diff-panel__caption {
  color: var(--el-text-color-placeholder);
  font-size: 10.5px;
  font-weight: 500;
  line-height: 1.4;
}

.diff-panel__value {
  color: inherit;
  font-size: 12.5px;
  font-variant-numeric: tabular-nums;
  line-height: 1.6;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  user-select: text;
}

.diff-panel--after .diff-panel__value {
  font-weight: 550;
}

.diff-panel__arrow {
  display: grid;
  place-items: center;
  align-self: center;
  color: var(--el-color-primary);
  font-size: 13px;
}

.change-item__single {
  margin-top: 7px;
  padding: 8px 10px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--el-bg-color);
  color: var(--el-text-color-primary);
  font-size: 12.5px;
  line-height: 1.6;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  user-select: text;
}

.detail-prose {
  margin: 0;
  padding: 12px 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 11px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 13px;
  line-height: 1.8;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  user-select: text;
}

.detail-empty-remark {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 12px 14px;
  border: 1px dashed var(--el-border-color);
  border-radius: 11px;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
  line-height: 1.6;
}

.detail-empty-remark__icon {
  display: inline-flex;
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 15px;
}

.detail-meta {
  display: flex;
  flex-direction: column;
  margin: 0;
  border-top: 1px solid var(--el-border-color-lighter);
}

.detail-meta__row {
  display: grid;
  grid-template-columns: 78px minmax(0, 1fr);
  align-items: center;
  gap: 10px;
  min-height: 38px;
  padding: 7px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

.detail-meta__row dt {
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.5;
}

.detail-meta__row dd {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px 8px;
  min-width: 0;
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 12.5px;
  line-height: 1.5;
}

.detail-avatar {
  display: inline-grid;
  place-items: center;
  width: 24px;
  height: 24px;
  flex: none;
  border-radius: 8px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 650;
  line-height: 24px;
}

.detail-mono {
  font-family: ui-monospace, SFMono-Regular, Consolas, 'Liberation Mono', Menlo, monospace;
}

.detail-chip {
  padding: 2px 6px;
  border-radius: 5px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 11.5px;
  overflow-wrap: anywhere;
}

.detail-meta__time {
  font-variant-numeric: tabular-nums;
}

.detail-id {
  overflow-wrap: anywhere;
  color: var(--el-text-color-regular);
  font-size: 11.5px;
  line-height: 1.6;
  user-select: text;
}

.audit-icon-btn {
  display: inline-grid;
  place-items: center;
  width: 24px;
  height: 24px;
  flex: none;
  padding: 0;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font-size: 13px;
  cursor: pointer;
  transition:
    background-color 0.15s,
    color 0.15s;
}

.audit-icon-btn:hover {
  background: var(--el-fill-color);
  color: var(--el-color-primary);
}

.audit-icon-btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.detail-trace-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  max-width: 100%;
  padding: 2px 7px;
  border-radius: 6px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11.5px;
  text-decoration: none;
  transition:
    background-color 0.15s,
    box-shadow 0.15s;
}

.detail-trace-link:hover {
  background: var(--el-color-primary-light-8);
}

.detail-trace-link:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.detail-trace-link .el-icon {
  flex: none;
  font-size: 11px;
}

.raw-record {
  overflow: hidden;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 11px;
  background: var(--el-bg-color);
}

.raw-record__summary {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 10px 12px;
  list-style: none;
  cursor: pointer;
  user-select: none;
}

.raw-record__summary::-webkit-details-marker {
  display: none;
}

.raw-record__summary:hover {
  background: var(--el-fill-color-light);
}

.raw-record__summary:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: -2px;
}

.raw-record__summary-main {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: var(--el-text-color-regular);
  font-size: 12.5px;
  font-weight: 600;
}

.raw-record__meta {
  display: inline-flex;
  align-items: center;
  flex: none;
  gap: 6px;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  white-space: nowrap;
}

.raw-record__count {
  font-variant-numeric: tabular-nums;
}

.raw-record__chevron {
  font-size: 12px;
  transition: transform 0.18s ease;
}

.raw-record[open] .raw-record__chevron {
  transform: rotate(180deg);
}

.raw-record__body {
  max-height: 240px;
  margin: 0;
  overflow: auto;
  padding: 10px 12px 12px;
  border-top: 1px solid var(--el-border-color-lighter);
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-family: ui-monospace, SFMono-Regular, Consolas, 'Liberation Mono', Menlo, monospace;
  font-size: 12px;
  line-height: 1.7;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  user-select: text;
}

.raw-record__empty {
  margin: 0;
  padding: 10px 12px;
  border-top: 1px solid var(--el-border-color-lighter);
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.audit-detail--state {
  overflow: hidden;
}

.audit-detail__state-inner {
  flex: 1;
  padding: 22px 20px;
}

.audit-detail-skeleton__head {
  display: flex;
  align-items: center;
  gap: 10px;
}

.audit-detail-skeleton__glyph {
  width: 36px;
  height: 36px;
  flex: none;
}

.audit-detail-skeleton__title-group {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 6px;
  min-width: 0;
}

.audit-detail-skeleton__eyebrow {
  width: 38%;
  height: 11px;
}

.audit-detail-skeleton__title {
  width: 46%;
  height: 20px;
}

.audit-detail-skeleton__hint {
  width: 88%;
  margin-top: 16px;
}

.audit-detail-skeleton__block {
  width: 100%;
  height: 72px;
  margin-top: 18px;
  border-radius: 11px;
}

.audit-detail-skeleton__block + .audit-detail-skeleton__block {
  margin-top: 8px;
}

.audit-detail-skeleton__line {
  width: 72%;
  margin-top: 16px;
}

@media (max-width: 600px) {
  .audit-detail__header {
    padding: 15px 16px 12px;
  }

  .audit-detail__verdict {
    padding-left: 0;
  }

  .audit-detail__body {
    padding: 14px 16px 22px;
  }

  .detail-meta__row {
    grid-template-columns: 70px minmax(0, 1fr);
    gap: 8px;
  }
}

@media (max-width: 460px) {
  .change-item__diff {
    grid-template-columns: minmax(0, 1fr);
  }

  .diff-panel__arrow {
    transform: rotate(90deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .raw-record__chevron {
    transition: none;
  }
}
</style>
