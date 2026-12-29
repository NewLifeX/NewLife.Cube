<script setup lang="ts">
/**
 * 审计筛选条：关键字（防抖）、结果分段、日期范围默认露出；
 * 类别与操作收进“更多条件”，展开后全部条件同排展示，底部提供收起与重置。
 * 只发出筛选补丁，地址栏与取数由页面 composable 统一处理。
 */
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { ArrowDown, ArrowUp, RefreshLeft, Search } from '@element-plus/icons-vue';
import {
  countHiddenAuditFilters,
  hasActiveAuditFilters,
  normalizeDateRange,
  type AuditLogFilters,
  type AuditOutcome,
  type FilterOption,
} from '../auditLog.logic';
import { installAuditLogMessages } from '../auditLog.messages';

defineOptions({ name: 'AuditLogFilters' });

installAuditLogMessages();

const props = defineProps<{
  filters: AuditLogFilters;
  categories: FilterOption[];
  actions: FilterOption[];
}>();

const emit = defineEmits<{
  change: [patch: Partial<AuditLogFilters>];
  reset: [];
  clearUser: [];
}>();

const { t } = useI18n();

const KEYWORD_DEBOUNCE_MS = 360;
const keywordDraft = ref(props.filters.keyword);
let keywordTimer: ReturnType<typeof setTimeout> | null = null;

const expanded = ref(false);
let userToggled = false;
const hiddenActiveCount = computed(() => countHiddenAuditFilters(props.filters));
const moreLabel = computed(() =>
  hiddenActiveCount.value
    ? t('auditLog.moreFiltersWithCount', { count: hiddenActiveCount.value })
    : t('auditLog.moreFilters'),
);

// 深链首次带入类别/操作时自动展开；用户主动收起后不再抢回。
watch(
  hiddenActiveCount,
  (count) => {
    if (!userToggled && count > 0) expanded.value = true;
  },
  { immediate: true },
);

function toggleExpanded(next: boolean): void {
  userToggled = true;
  expanded.value = next;
}

const outcomeItems = computed<{ value: AuditOutcome; label: string }[]>(() => [
  { value: 'all', label: t('auditLog.allOutcomes') },
  { value: 'success', label: t('auditLog.outcomeSuccess') },
  { value: 'failed', label: t('auditLog.outcomeFailed') },
]);

const dateModel = computed<string[] | null>(() =>
  props.filters.dateRange ? [...props.filters.dateRange] : null,
);
const active = computed(() => hasActiveAuditFilters(props.filters));

function clearKeywordTimer(): void {
  if (keywordTimer !== null) {
    clearTimeout(keywordTimer);
    keywordTimer = null;
  }
}

function emitKeyword(value: string): void {
  const normalized = value.trim();
  if (normalized === props.filters.keyword) return;
  emit('change', { keyword: normalized });
}

function flushKeyword(): void {
  clearKeywordTimer();
  emitKeyword(keywordDraft.value);
}

watch(
  () => props.filters.keyword,
  (next) => {
    if (next !== keywordDraft.value) {
      clearKeywordTimer();
      keywordDraft.value = next;
    }
  },
);

watch(keywordDraft, (next) => {
  clearKeywordTimer();
  if (next.trim() === props.filters.keyword) return;
  keywordTimer = setTimeout(() => {
    keywordTimer = null;
    emitKeyword(next);
  }, KEYWORD_DEBOUNCE_MS);
});

onBeforeUnmount(clearKeywordTimer);

function onCategoryChange(value: unknown): void {
  emit('change', { category: value ? String(value) : '' });
}

function onActionChange(value: unknown): void {
  emit('change', { action: value ? String(value) : '' });
}

function onDateChange(value: unknown): void {
  emit('change', { dateRange: normalizeDateRange(value) });
}
</script>

<template>
  <section
    class="audit-filters"
    :class="{ 'is-expanded': expanded }"
    :aria-label="t('auditLog.filtersLabel')"
  >
    <div class="audit-filters__row">
      <el-input
        v-model="keywordDraft"
        class="audit-filters__search"
        :prefix-icon="Search"
        clearable
        :maxlength="120"
        :placeholder="t('auditLog.searchPlaceholder')"
        :aria-label="t('auditLog.searchLabel')"
        data-testid="audit-search"
        @keyup.enter="flushKeyword"
      />

      <div class="audit-outcome" role="group" :aria-label="t('auditLog.resultLabel')">
        <button
          v-for="item in outcomeItems"
          :key="item.value"
          type="button"
          class="audit-outcome__btn"
          :class="[`is-${item.value}`, { 'is-active': filters.outcome === item.value }]"
          :aria-pressed="filters.outcome === item.value"
          @click="emit('change', { outcome: item.value })"
        >
          {{ item.label }}
        </button>
      </div>

      <el-date-picker
        class="audit-filters__date"
        :model-value="dateModel"
        type="daterange"
        value-format="YYYY-MM-DD"
        unlink-panels
        :range-separator="t('auditLog.rangeSeparator')"
        :start-placeholder="t('auditLog.startDate')"
        :end-placeholder="t('auditLog.endDate')"
        :aria-label="t('auditLog.dateRangeLabel')"
        data-testid="audit-date"
        @update:model-value="onDateChange"
      />

      <div id="audit-filter-advanced" v-show="expanded" class="audit-filters__advanced">
        <el-select
          class="audit-filters__select audit-filters__select--category"
          :model-value="filters.category || undefined"
          filterable
          clearable
          :disabled="!categories.length"
          :placeholder="t('auditLog.allCategories')"
          :aria-label="t('auditLog.categoryLabel')"
          data-testid="audit-category"
          @update:model-value="onCategoryChange"
        >
          <el-option
            v-for="option in categories"
            :key="option.value"
            :label="option.label"
            :value="option.value"
          >
            <span class="audit-filter-option">
              <span class="audit-filter-option__label">{{ option.label }}</span>
              <span v-if="option.countText" class="audit-filter-option__count">
                {{ option.countText }}
              </span>
            </span>
          </el-option>
        </el-select>

        <el-select
          class="audit-filters__select audit-filters__select--action"
          :model-value="filters.action || undefined"
          filterable
          clearable
          :disabled="!actions.length"
          :placeholder="t('auditLog.allActions')"
          :aria-label="t('auditLog.actionLabel')"
          data-testid="audit-action"
          @update:model-value="onActionChange"
        >
          <el-option
            v-for="option in actions"
            :key="option.value"
            :label="option.label"
            :value="option.value"
          >
            <span class="audit-filter-option">
              <span class="audit-filter-option__label">{{ option.label }}</span>
              <span v-if="option.countText" class="audit-filter-option__count">
                {{ option.countText }}
              </span>
            </span>
          </el-option>
        </el-select>
      </div>

      <div v-if="!expanded" class="audit-filters__actions">
        <button
          type="button"
          class="audit-filters__more"
          aria-expanded="false"
          aria-controls="audit-filter-advanced"
          :aria-label="moreLabel"
          :title="moreLabel"
          data-testid="audit-more-filters"
          @click="toggleExpanded(true)"
        >
          <span>{{ t('auditLog.moreFilters') }}</span>
          <span
            v-if="hiddenActiveCount"
            class="audit-filters__more-count"
            data-testid="audit-more-count"
          >
            {{ hiddenActiveCount }}
          </span>
          <el-icon aria-hidden="true"><ArrowDown /></el-icon>
        </button>
        <el-button
          class="audit-filters__reset"
          :icon="RefreshLeft"
          :disabled="!active"
          data-testid="audit-reset"
          @click="$emit('reset')"
        >
          {{ t('auditLog.resetFilters') }}
        </el-button>
      </div>
    </div>

    <div v-if="expanded" class="audit-filters__footer" data-testid="audit-filter-footer">
      <button
        type="button"
        class="audit-filters__collapse"
        aria-expanded="true"
        aria-controls="audit-filter-advanced"
        data-testid="audit-collapse-filters"
        @click="toggleExpanded(false)"
      >
        <el-icon aria-hidden="true"><ArrowUp /></el-icon>
        <span>{{ t('auditLog.lessFilters') }}</span>
      </button>
      <el-button
        class="audit-filters__reset"
        :icon="RefreshLeft"
        :disabled="!active"
        data-testid="audit-reset"
        @click="$emit('reset')"
      >
        {{ t('auditLog.resetFilters') }}
      </el-button>
    </div>

    <div v-if="filters.userId" class="audit-filters__scope">
      <span class="audit-filters__scope-chip">
        {{ t('auditLog.userScope', { id: filters.userId }) }}
      </span>
      <button type="button" class="audit-filters__scope-clear" @click="$emit('clearUser')">
        {{ t('auditLog.clearUserScope') }}
      </button>
    </div>
  </section>
</template>

<style scoped lang="scss">
.audit-filters {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-width: 0;
  padding: 10px 12px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-bg-color);
  box-shadow: var(--el-box-shadow-lighter);
}

.audit-filters__row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  min-width: 0;
}

.audit-filters__search {
  flex: 1 1 220px;
  min-width: 190px;
  max-width: 340px;
}

.audit-filters__advanced {
  display: contents;
}

.audit-filters__select {
  flex: none;
}

.audit-filters__select--category {
  width: 128px;
}

.audit-filters__select--action {
  width: 144px;
}

.audit-outcome {
  display: inline-flex;
  align-items: center;
  flex: none;
  gap: 2px;
  height: 36px;
  box-sizing: border-box;
  padding: 3px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-fill-color-light);
}

.audit-outcome__btn {
  height: 28px;
  padding: 0 11px;
  border: 0;
  border-radius: 7px;
  background: transparent;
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
    box-shadow 0.15s;
}

.audit-outcome__btn:hover {
  background: var(--el-fill-color);
  color: var(--el-text-color-primary);
}

.audit-outcome__btn:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.audit-outcome__btn.is-active {
  background: var(--el-bg-color);
  color: var(--el-color-primary);
  box-shadow: var(--el-box-shadow-lighter);
}

.audit-outcome__btn.is-success.is-active {
  color: var(--el-color-success);
}

.audit-outcome__btn.is-failed.is-active {
  color: var(--el-color-danger);
}

.audit-filters :deep(.audit-filters__date) {
  flex: 0 1 242px;
  width: 242px;
  min-width: 0;
  max-width: 100%;
  box-sizing: border-box;
}

.audit-filters :deep(.audit-filters__date .el-range-input) {
  font-size: 12px;
}

.audit-filters :deep(.audit-filters__date .el-range-separator) {
  color: var(--el-text-color-placeholder);
  font-size: 12px;
}

.audit-filters__actions {
  display: flex;
  align-items: center;
  flex: none;
  flex-wrap: wrap;
  gap: 8px;
  margin-left: auto;
}

.audit-filters__more,
.audit-filters__collapse {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  height: 32px;
  padding: 0 8px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  font: inherit;
  font-size: 12.5px;
  font-weight: 550;
  white-space: nowrap;
  cursor: pointer;
}

.audit-filters__more:hover,
.audit-filters__collapse:hover {
  background: var(--el-fill-color-light);
  color: var(--el-color-primary);
}

.audit-filters__more:focus-visible,
.audit-filters__collapse:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.audit-filters__more .el-icon,
.audit-filters__collapse .el-icon {
  font-size: 12px;
}

.audit-filters__more-count {
  display: inline-grid;
  place-items: center;
  min-width: 18px;
  height: 18px;
  padding: 0 4px;
  box-sizing: border-box;
  border-radius: 999px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 11px;
  font-weight: 650;
  font-variant-numeric: tabular-nums;
  line-height: 18px;
}

.audit-filters__footer {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 8px;
  min-width: 0;
  padding-top: 2px;
}

.audit-filters__reset {
  flex: none;
  margin-left: auto;
}

.audit-filters__scope {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  padding-top: 2px;
}

.audit-filters__scope-chip {
  display: inline-flex;
  align-items: center;
  min-height: 24px;
  padding: 0 9px;
  border-radius: 7px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 550;
}

.audit-filters__scope-clear {
  padding: 2px 4px;
  border: 0;
  border-radius: 5px;
  background: transparent;
  color: var(--el-color-primary);
  font: inherit;
  font-size: 12px;
  cursor: pointer;
}

.audit-filters__scope-clear:hover {
  text-decoration: underline;
}

.audit-filters__scope-clear:focus-visible {
  outline: 2px solid var(--el-color-primary);
  outline-offset: 1px;
}

.audit-filter-option {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  width: 100%;
}

.audit-filter-option__label {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.audit-filter-option__count {
  flex: none;
  color: var(--el-text-color-placeholder);
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
}

@media (max-width: 760px) {
  .audit-filters {
    padding: 10px;
  }

  .audit-filters__search {
    flex-basis: 100%;
    max-width: none;
  }

  .audit-filters__select {
    flex: 1 1 132px;
    width: auto;
    min-width: 0;
  }

  .audit-outcome {
    flex: 1 1 auto;
    justify-content: stretch;
  }

  .audit-outcome__btn {
    flex: 1 1 0;
    padding: 0 8px;
  }

  .audit-filters :deep(.audit-filters__date) {
    flex: 0 1 100%;
    width: 100%;
  }

  .audit-filters__actions {
    flex: 1 1 100%;
  }
}
</style>
