<script setup lang="ts">
/**
 * 近 7 天审计概览：四个指标卡，附真实趋势迷你柱图与成功率进度条。
 * 指标来自 Admin/Log/stats/overview 与 chart/trend，不随下方筛选变化。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import {
  ArrowUp,
  Document,
  InfoFilled,
  TrendCharts,
  User,
  WarningFilled,
} from '@element-plus/icons-vue';
import {
  formatCount,
  toSparkBars,
  type AuditLogOverview,
  type AuditTrend,
} from '../auditLog.logic';
import { installAuditLogMessages } from '../auditLog.messages';

defineOptions({ name: 'AuditLogStats' });

installAuditLogMessages();

const props = defineProps<{
  overview: AuditLogOverview | null;
  trend: AuditTrend | null;
  loading: boolean;
  failed: boolean;
  updatedAt: string;
  collapsed: boolean;
}>();

const emit = defineEmits<{ toggle: [] }>();

const { t } = useI18n();

const totalBars = computed(() => toSparkBars(props.trend?.total ?? []));
const failedBars = computed(() => toSparkBars(props.trend?.failed ?? []));
const successCount = computed(() => {
  const { total, failed } = props.overview ?? {};
  if (total === null || total === undefined || failed === null || failed === undefined) return null;
  return Math.max(0, total - failed);
});
const rateValue = computed(() => {
  const rate = props.overview?.rate;
  if (rate === null || rate === undefined || !Number.isFinite(rate)) return null;
  return Math.min(100, Math.max(0, rate));
});
const rateText = computed(() => {
  const rate = props.overview?.rate;
  return rate === null || rate === undefined || !Number.isFinite(rate) ? '—' : `${rate}%`;
});
</script>

<template>
  <section
    v-show="!collapsed"
    class="audit-overview"
    aria-labelledby="audit-overview-title"
    data-testid="audit-overview"
  >
    <div class="audit-overview__head">
      <div class="audit-overview__title-wrap">
        <h2 id="audit-overview-title" class="audit-overview__title">
          {{ t('auditLog.overviewTitle') }}
        </h2>
        <el-tooltip :content="t('auditLog.overviewInfo')" placement="top" :show-after="200">
          <span class="audit-overview__info" tabindex="0" :aria-label="t('auditLog.overviewInfo')">
            <el-icon aria-hidden="true"><InfoFilled /></el-icon>
          </span>
        </el-tooltip>
        <span v-if="failed && !loading" class="audit-overview__warning" role="status">
          {{ t('auditLog.overviewUnavailable') }}
        </span>
      </div>

      <div class="audit-overview__actions">
        <span v-if="updatedAt && !loading" class="audit-overview__updated">
          {{ t('auditLog.overviewUpdated', { time: updatedAt }) }}
        </span>
        <button
          v-if="!collapsed"
          type="button"
          class="audit-overview__toggle"
          data-role="overview-toggle"
          data-overview-state="expanded"
          aria-expanded="true"
          aria-controls="audit-overview-panel"
          :title="t('auditLog.overviewToggleHint')"
          data-testid="audit-overview-toggle"
          @click="emit('toggle')"
        >
          <el-icon aria-hidden="true"><ArrowUp /></el-icon>
          <span>{{ t('auditLog.collapseOverview') }}</span>
        </button>
      </div>
    </div>

    <div id="audit-overview-panel" class="audit-overview__panel" data-testid="audit-overview-panel">
      <div v-if="loading" class="audit-stats" aria-busy="true">
        <div v-for="item in 4" :key="item" class="audit-stat audit-stat--skeleton">
          <el-skeleton animated>
            <template #template>
              <div class="audit-stat__skeleton-top">
                <el-skeleton-item variant="circle" class="audit-stat__skeleton-icon" />
                <el-skeleton-item variant="text" class="audit-stat__skeleton-label" />
              </div>
              <el-skeleton-item variant="h1" class="audit-stat__skeleton-value" />
              <el-skeleton-item variant="text" class="audit-stat__skeleton-note" />
            </template>
          </el-skeleton>
        </div>
      </div>

      <div v-else class="audit-stats">
        <article class="audit-stat audit-stat--total" data-testid="audit-stat-total">
          <div class="audit-stat__head">
            <span class="audit-stat__icon"
              ><el-icon aria-hidden="true"><Document /></el-icon
            ></span>
            <span class="audit-stat__label">{{ t('auditLog.metricTotal') }}</span>
          </div>
          <div class="audit-stat__body">
            <div class="audit-stat__value">
              {{ formatCount(overview?.total) }}
              <small v-if="overview?.total !== null && overview?.total !== undefined">
                {{ t('auditLog.metricTotalUnit') }}
              </small>
            </div>
            <div v-if="totalBars.length" class="audit-spark" aria-hidden="true">
              <span
                v-for="(bar, index) in totalBars"
                :key="index"
                :style="{ height: `${bar.height}%` }"
              />
            </div>
          </div>
          <div class="audit-stat__note">{{ t('auditLog.metricTotalNote') }}</div>
        </article>

        <article class="audit-stat audit-stat--users" data-testid="audit-stat-users">
          <div class="audit-stat__head">
            <span class="audit-stat__icon"
              ><el-icon aria-hidden="true"><User /></el-icon
            ></span>
            <span class="audit-stat__label">{{ t('auditLog.metricUsers') }}</span>
          </div>
          <div class="audit-stat__body">
            <div class="audit-stat__value">
              {{ formatCount(overview?.users) }}
              <small v-if="overview?.users !== null && overview?.users !== undefined">
                {{ t('auditLog.metricUsersUnit') }}
              </small>
            </div>
          </div>
          <div class="audit-stat__note">{{ t('auditLog.metricUsersNote') }}</div>
        </article>

        <article class="audit-stat audit-stat--failed" data-testid="audit-stat-failed">
          <div class="audit-stat__head">
            <span class="audit-stat__icon"
              ><el-icon aria-hidden="true"><WarningFilled /></el-icon
            ></span>
            <span class="audit-stat__label">{{ t('auditLog.metricFailed') }}</span>
          </div>
          <div class="audit-stat__body">
            <div class="audit-stat__value">
              {{ formatCount(overview?.failed) }}
              <small v-if="overview?.failed !== null && overview?.failed !== undefined">
                {{ t('auditLog.metricFailedUnit') }}
              </small>
            </div>
            <div
              v-if="failedBars.length"
              class="audit-spark audit-spark--danger"
              aria-hidden="true"
            >
              <span
                v-for="(bar, index) in failedBars"
                :key="index"
                :style="{ height: `${bar.height}%` }"
              />
            </div>
          </div>
          <div class="audit-stat__note">{{ t('auditLog.metricFailedNote') }}</div>
        </article>

        <article class="audit-stat audit-stat--rate" data-testid="audit-stat-rate">
          <div class="audit-stat__head">
            <span class="audit-stat__icon"
              ><el-icon aria-hidden="true"><TrendCharts /></el-icon
            ></span>
            <span class="audit-stat__label">{{ t('auditLog.metricRate') }}</span>
          </div>
          <div class="audit-stat__body">
            <div class="audit-stat__value">{{ rateText }}</div>
            <div
              v-if="rateValue !== null"
              class="audit-meter"
              role="progressbar"
              :aria-label="t('auditLog.metricRate')"
              aria-valuemin="0"
              aria-valuemax="100"
              :aria-valuenow="Math.round(rateValue)"
            >
              <span :style="{ width: `${rateValue}%` }" />
            </div>
          </div>
          <div class="audit-stat__note">
            {{
              successCount !== null
                ? t('auditLog.metricRateNote', {
                    success: formatCount(successCount),
                    total: formatCount(overview?.total),
                  })
                : ''
            }}
          </div>
        </article>
      </div>
    </div>
  </section>
</template>
<style scoped lang="scss">
.audit-overview {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-width: 0;
}

.audit-overview__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 12px;
  min-height: 18px;
}

.audit-overview__title-wrap {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  flex: 1 1 auto;
  gap: 5px;
  min-width: 0;
}

.audit-overview__actions {
  display: flex;
  align-items: center;
  flex: none;
  gap: 8px;
  margin-left: auto;
}

.audit-overview__title {
  margin: 0;
  color: var(--el-text-color-regular);
  font-size: 12px;
  font-weight: 600;
  line-height: 18px;
}

.audit-overview__info {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  color: var(--el-text-color-placeholder);
  font-size: 13px;
  cursor: help;
  border-radius: 50%;
  outline: none;
}

.audit-overview__info:focus-visible {
  color: var(--el-color-primary);
  box-shadow: 0 0 0 2px color-mix(in srgb, var(--el-color-primary) 24%, transparent);
}

.audit-overview__warning {
  margin-left: 6px;
  color: var(--el-color-warning);
  font-size: 11.5px;
}

.audit-overview__updated {
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.audit-overview__toggle {
  display: inline-flex;
  align-items: center;
  flex: none;
  gap: 3px;
  height: 26px;
  padding: 0 7px;
  border: 1px solid transparent;
  border-radius: 7px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font: inherit;
  font-size: 11.5px;
  font-weight: 550;
  line-height: 26px;
  white-space: nowrap;
  cursor: pointer;
  transition:
    background-color 0.15s,
    color 0.15s,
    border-color 0.15s;
}

.audit-overview__toggle:hover {
  border-color: var(--el-border-color-lighter);
  background: var(--el-fill-color-light);
  color: var(--el-color-primary);
}

.audit-overview__toggle:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.audit-overview__toggle .el-icon {
  font-size: 12px;
}

.audit-overview__panel {
  min-width: 0;
}

.audit-stats {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
}

.audit-stat {
  display: flex;
  flex-direction: column;
  gap: 5px;
  min-width: 0;
  min-height: 102px;
  box-sizing: border-box;
  padding: 12px 16px 11px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.audit-stat__head {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.audit-stat__icon {
  display: grid;
  place-items: center;
  width: 28px;
  height: 28px;
  flex: none;
  border-radius: 9px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 15px;
}

.audit-stat__label {
  overflow: hidden;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 550;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-stat__body {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: 10px;
  min-height: 34px;
}

.audit-stat__value {
  display: flex;
  align-items: baseline;
  gap: 4px;
  color: var(--el-text-color-primary);
  font-size: 26px;
  font-weight: 650;
  font-variant-numeric: tabular-nums;
  letter-spacing: -0.02em;
  line-height: 1.15;
  white-space: nowrap;
}

.audit-stat__value small {
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  font-weight: 500;
  letter-spacing: 0;
}

.audit-stat__note {
  overflow: hidden;
  min-height: 16px;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-stat--users .audit-stat__icon {
  background: var(--el-color-info-light-9);
  color: var(--el-color-info);
}

.audit-stat--failed .audit-stat__icon {
  background: var(--el-color-danger-light-9);
  color: var(--el-color-danger);
}

.audit-stat--rate .audit-stat__icon {
  background: var(--el-color-success-light-9);
  color: var(--el-color-success);
}

.audit-spark {
  display: flex;
  align-items: flex-end;
  gap: 3px;
  width: 64px;
  height: 28px;
  flex: none;
  padding-bottom: 1px;
}

.audit-spark span {
  flex: 1 1 0;
  min-width: 2px;
  min-height: 3px;
  border-radius: 3px 3px 1px 1px;
  background: color-mix(in srgb, var(--el-color-primary) 26%, transparent);
}

.audit-spark span:last-child {
  background: var(--el-color-primary);
}

.audit-spark--danger span {
  background: color-mix(in srgb, var(--el-color-danger) 24%, transparent);
}

.audit-spark--danger span:last-child {
  background: var(--el-color-danger);
}

.audit-meter {
  flex: 1 1 72px;
  height: 6px;
  max-width: 92px;
  margin-bottom: 6px;
  overflow: hidden;
  border-radius: 999px;
  background: var(--el-fill-color);
}

.audit-meter span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: var(--el-color-primary);
}

.audit-stat--skeleton {
  justify-content: space-between;
}

.audit-stat__skeleton-top {
  display: flex;
  align-items: center;
  gap: 8px;
}

.audit-stat__skeleton-icon {
  width: 28px;
  height: 28px;
  flex: none;
}

.audit-stat__skeleton-label {
  width: 72px;
}

.audit-stat__skeleton-value {
  width: 104px;
  height: 26px;
  margin: 4px 0;
}

.audit-stat__skeleton-note {
  width: 132px;
}

@media (max-width: 1100px) {
  .audit-stats {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 480px) {
  .audit-stats {
    gap: 8px;
  }

  .audit-stat {
    min-height: 94px;
    padding: 11px 12px 10px;
    border-radius: 14px;
  }

  .audit-stat__icon {
    width: 26px;
    height: 26px;
    font-size: 14px;
  }

  .audit-stat__value {
    font-size: 23px;
  }

  .audit-spark {
    width: 44px;
    height: 24px;
    gap: 2px;
  }

  .audit-meter {
    max-width: 52px;
  }
}
</style>
