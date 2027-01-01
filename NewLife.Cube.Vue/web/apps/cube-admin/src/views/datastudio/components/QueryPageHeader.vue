<script setup lang="ts">
import { computed, type Component } from 'vue';
import {
  Clock,
  CopyDocument,
  DataLine,
  Delete,
  Document,
  Edit,
  Finished,
  Grid,
  Link,
  Monitor,
  Tickets,
  View,
} from '@element-plus/icons-vue';
import type { DataStudioPage } from '../api';
import { formatDateTime, formatRelativeTime, pageKindLabel, pageKindTag } from '../datastudio.logic';
import {
  normalizePageKind,
  pageKindTone,
  pageTitle,
  resolvePageRoute,
  toFiniteNumber,
} from '../queries/queries.logic';

defineOptions({ name: 'QueryPageHeader' });

const props = defineProps<{
  page: DataStudioPage;
  queryCount: number;
  toggling?: boolean;
  deleting?: boolean;
  draftVersionCount?: number | null;
  versionsLoading?: boolean;
  versionsError?: string;
}>();

const emit = defineEmits<{
  edit: [];
  remove: [];
  toggle: [value: boolean];
  copy: [];
  open: [];
  approve: [];
  'retry-versions': [];
}>();

const kindIcons: Record<string, Component> = {
  query: Grid,
  dashboard: DataLine,
  custom: Monitor,
};

const kind = computed(() => normalizePageKind(props.page.kind));
const kindTone = computed(() => pageKindTone(kind.value));
const kindLabel = computed(() => pageKindLabel(kind.value));
const kindPillClass = computed(() => `ds-pill-${pageKindTag(kind.value)}`);
const kindIcon = computed<Component>(() => kindIcons[kind.value] ?? Grid);
const title = computed(() => pageTitle(props.page));
const routeText = computed(() => resolvePageRoute(props.page));
const isCustom = computed(() => kind.value === 'custom');
const enabled = computed(() => props.page.enable === true);
const publishedVersion = computed(() => toFiniteNumber(props.page.publishedVersion));
const draftCount = computed(() => toFiniteNumber(props.draftVersionCount));
const draftPending = computed(() => props.draftVersionCount === null || props.draftVersionCount === undefined);
const updatedText = computed(() => formatRelativeTime(props.page.updateTime ?? null));
const updatedFull = computed(() => formatDateTime(props.page.updateTime ?? null));

function onToggle(value: string | number | boolean): void {
  emit('toggle', value === true);
}
</script>

<template>
  <section class="ds-card query-page-card">
    <div class="query-page-main">
      <div class="query-page-title-row">
        <span class="query-page-icon" :class="`query-tone-${kindTone}`">
          <el-icon :size="18"><component :is="kindIcon" /></el-icon>
        </span>
        <h2 class="query-page-title">{{ title }}</h2>
        <span class="ds-pill" :class="kindPillClass">{{ kindLabel }}</span>
        <span class="ds-pill" :class="enabled ? 'ds-pill-success' : ''">{{ enabled ? '已启用' : '已停用' }}</span>
      </div>

      <p v-if="page.description" class="query-page-desc">{{ page.description }}</p>

      <div class="query-page-meta">
        <span class="query-code-chip"><code>{{ page.code || '—' }}</code></span>
        <span class="query-meta-item">
          <el-icon><Link /></el-icon>
          <code class="query-mono">{{ routeText || '未设置路由' }}</code>
        </span>
        <span class="query-meta-item">
          <el-icon><Tickets /></el-icon>
          {{ queryCount }} 个查询
        </span>
        <span class="query-meta-item" :title="updatedFull">
          <el-icon><Clock /></el-icon>
          更新于 {{ updatedText }}
        </span>
      </div>

      <div v-if="isCustom" class="query-html-strip" :class="{ 'is-off': !enabled }">
        <span class="query-html-strip-icon">
          <el-icon><Document /></el-icon>
        </span>
        <div class="query-html-strip-main">
          <div class="query-html-strip-title">
            <template v-if="!enabled">
              页面已下线
              <span v-if="publishedVersion > 0" class="ds-pill">已发布版本 v{{ publishedVersion }}</span>
              <span v-else class="ds-pill">尚未发布</span>
            </template>
            <template v-else-if="publishedVersion > 0">
              已发布版本 v{{ publishedVersion }}
              <span class="ds-pill ds-pill-success">当前生效</span>
            </template>
            <template v-else>
              尚未发布
              <span class="ds-pill">前台不可访问</span>
            </template>

            <span v-if="versionsLoading || (draftPending && !versionsError)" class="ds-pill">正在读取待审批草稿…</span>
            <span v-else-if="versionsError" class="ds-pill ds-pill-warning">待审批草稿数读取失败</span>
            <span v-else class="ds-pill" :class="draftCount > 0 ? 'ds-pill-warning' : ''">
              待审批草稿 {{ draftCount }} 个
            </span>
          </div>
          <div class="query-html-strip-sub">
            <template v-if="versionsError">
              {{ versionsError }}
              <el-button link type="primary" size="small" @click="emit('retry-versions')">重试</el-button>
            </template>
            <template v-else>
              自定义 HTML 需要「创建草稿 → 审批通过 → 发布」三步；发布前必须人工审批，已发布版本不可修改。
            </template>
          </div>
        </div>
        <div class="query-html-strip-actions">
          <el-button size="small" :icon="Finished" @click="emit('approve')">去审批</el-button>
        </div>
      </div>
    </div>

    <div class="query-page-actions">
      <el-button size="small" :icon="View" :disabled="!routeText" @click="emit('open')">打开页面</el-button>
      <el-button size="small" :icon="CopyDocument" :disabled="!routeText" @click="emit('copy')">复制路由</el-button>
      <el-button size="small" :icon="Edit" :disabled="props.toggling || props.deleting" @click="emit('edit')">
        编辑
      </el-button>
      <el-button
        size="small"
        type="danger"
        plain
        :icon="Delete"
        :loading="props.deleting"
        :disabled="props.toggling"
        @click="emit('remove')"
      >
        删除
      </el-button>
      <span class="query-page-switch">
        <span class="query-page-switch-text" :class="{ 'is-off': !enabled }">{{ enabled ? '已启用' : '已停用' }}</span>
        <el-switch
          :model-value="enabled"
          :loading="props.toggling"
          :disabled="props.deleting"
          aria-label="启用或停用页面"
          @change="onToggle"
        />
      </span>
    </div>
  </section>
</template>

<style scoped>
.query-page-card {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
}

.query-page-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 8px;
  min-width: 0;
}

.query-page-title-row {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-page-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  width: 34px;
  height: 34px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 9px;
}

.query-page-icon.query-tone-primary {
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
}

.query-page-icon.query-tone-success {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
}

.query-page-icon.query-tone-info {
  color: var(--el-color-info);
  background: var(--el-color-info-light-9);
}

.query-page-title {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
  color: var(--el-text-color-primary);
}

.query-page-desc {
  margin: 0;
  font-size: 13px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-page-meta {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px 12px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.query-code-chip {
  padding: 1px 8px;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-light);
  border-radius: 6px;
}

.query-code-chip code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
}

.query-meta-item {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
}

.query-mono {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  word-break: break-all;
}

.query-html-strip {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 10px 12px;
  margin-top: 2px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.query-html-strip.is-off {
  opacity: 0.86;
}

.query-html-strip-icon {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 30px;
  height: 30px;
  font-size: 15px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 8px;
}

.query-html-strip-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.query-html-strip-title {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-html-strip-sub {
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-html-strip-actions {
  flex-shrink: 0;
}

.query-page-actions {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-page-switch {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-left: 2px;
}

.query-page-switch-text {
  font-size: 12px;
  color: var(--el-text-color-regular);
}

.query-page-switch-text.is-off {
  color: var(--el-text-color-secondary);
}

@media (max-width: 640px) {
  .query-page-actions {
    width: 100%;
  }

  .query-html-strip {
    flex-wrap: wrap;
  }

  .query-html-strip-actions {
    width: 100%;
    padding-left: 40px;
  }
}
</style>
