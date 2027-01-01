<script setup lang="ts">
/** 数据连接卡片：安全提示、引用数据表数量、测试结果内联展示与编辑/删除入口 */
import { computed } from 'vue';
import {
  ArrowRight,
  CircleCheckFilled,
  CircleCloseFilled,
  Delete,
  Edit,
  Grid,
  Key,
  Lightning,
  Link,
  Loading,
  Lock,
  Refresh,
  WarningFilled,
} from '@element-plus/icons-vue';
import type { DataStudioConnectionTestResult, StudioDatabase } from '../api';
import { formatDateTime } from '../datastudio.logic';
import {
  connectionTitle,
  dbTypeLabel,
  describeConnectionTest,
  formatDbShort,
  type TableReferenceCount,
} from './connections.logic';

defineOptions({ name: 'ConnectionCard' });

const props = defineProps<{
  connection: StudioDatabase;
  tableCount: TableReferenceCount;
  testing: boolean;
  testResult?: DataStudioConnectionTestResult | null;
  actionError?: string;
  deleting?: boolean;
}>();

const emit = defineEmits<{
  test: [];
  edit: [];
  delete: [];
  viewTables: [];
}>();

const title = computed(() => connectionTitle(props.connection));
const manual = computed(() => Boolean(props.connection.isManual));
const enabled = computed(() => Boolean(props.connection.enable));
const typeShort = computed(() => formatDbShort(props.connection.dbType));
const typeLabel = computed(() => dbTypeLabel(props.connection.dbType));
const testView = computed(() => describeConnectionTest(props.testResult));
const description = computed(() => (props.connection.description || '').trim());
const tableCountText = computed(() =>
  props.tableCount.total > 0 ? `查看 ${props.tableCount.total} 张数据表` : '去登记数据表',
);
</script>

<template>
  <article class="ds-conn-card">
    <div class="ds-conn-head">
      <span class="ds-conn-icon" aria-hidden="true">{{ typeShort }}</span>
      <div class="ds-conn-titles">
        <div class="ds-conn-name">{{ title }}</div>
        <div class="ds-conn-code">{{ connection.name || '—' }}</div>
      </div>
      <span class="ds-pill" :class="enabled ? 'ds-pill-success' : ''">{{
        enabled ? '已启用' : '已停用'
      }}</span>
    </div>

    <div class="ds-conn-tags">
      <span class="ds-pill">{{ typeLabel }}</span>
      <span v-if="manual" class="ds-pill ds-pill-warning"
        ><el-icon><Key /></el-icon>手工连接</span
      >
      <span v-else class="ds-pill ds-pill-primary"
        ><el-icon><Refresh /></el-icon>自动同步</span
      >
    </div>

    <p class="ds-conn-desc" :class="{ 'is-empty': !description }">
      {{ description || '未填写说明' }}
    </p>

    <div class="ds-conn-facts">
      <div class="ds-conn-fact">
        <el-icon><Lock /></el-icon>
        <span v-if="manual"><b>连接串已加密保存</b>，保存后不再回显明文</span>
        <span v-else><b>只保存连接名</b>，连接串由配置中心维护，不落数据工坊库</span>
      </div>
      <div class="ds-conn-fact">
        <el-icon><Link /></el-icon>
        <span v-if="manual"
          >连接名 <code>{{ connection.name || '—' }}</code> · 手工接入</span
        >
        <span v-else
          >DAL 连接名 <code>{{ connection.name || '—' }}</code> · 由配置中心自动同步</span
        >
      </div>
      <div class="ds-conn-fact">
        <el-icon><Refresh /></el-icon>
        <span>最近更新：{{ formatDateTime(connection.updateTime) }}</span>
      </div>
    </div>

    <div class="ds-conn-extra">
      <span v-if="tableCount.total > 0" class="ds-pill ds-pill-primary">
        <el-icon><Grid /></el-icon>{{ tableCount.total }} 张数据表
      </span>
      <span v-else class="ds-pill"
        ><el-icon><Grid /></el-icon>尚未登记数据表</span
      >
      <span v-if="tableCount.total > 0" class="ds-muted">{{ tableCount.enabled }} 张启用</span>
      <span class="ds-pill" :class="manual ? 'ds-pill-success' : ''">
        {{ manual ? '明文不回显' : '连接串不落库' }}
      </span>
    </div>

    <div v-if="testing" class="ds-conn-testing">
      <el-icon class="is-loading"><Loading /></el-icon>
      <span>正在测试连接，请稍候…</span>
    </div>
    <div
      v-if="testView"
      class="ds-conn-test-result"
      :class="testView.success ? 'is-success' : 'is-error'"
    >
      <el-icon v-if="testView.success"><CircleCheckFilled /></el-icon>
      <el-icon v-else><CircleCloseFilled /></el-icon>
      <span>{{ testView.text }}</span>
    </div>
    <div v-if="actionError" class="ds-conn-error">
      <el-icon><WarningFilled /></el-icon>
      <span>{{ actionError }}</span>
    </div>

    <div class="ds-conn-foot">
      <el-button link type="primary" @click="emit('viewTables')">
        {{ tableCountText }}
        <el-icon class="el-icon--right"><ArrowRight /></el-icon>
      </el-button>
      <div class="ds-conn-actions">
        <el-button size="small" :icon="Lightning" :loading="testing" @click="emit('test')">
          {{ testing ? '测试中' : '测试连接' }}
        </el-button>
        <el-tooltip content="编辑连接" placement="top" :show-after="200">
          <el-button circle size="small" :icon="Edit" aria-label="编辑连接" @click="emit('edit')" />
        </el-tooltip>
        <template v-if="manual">
          <el-tooltip content="删除连接" placement="top" :show-after="200">
            <el-button
              circle
              size="small"
              type="danger"
              plain
              :icon="Delete"
              aria-label="删除连接"
              :loading="deleting"
              @click="emit('delete')"
            />
          </el-tooltip>
        </template>
        <template v-else>
          <el-tooltip
            content="自动同步连接由配置中心管理，不能在数据工坊删除"
            placement="top"
            :show-after="200"
          >
            <span class="ds-conn-lock">
              <el-button
                circle
                size="small"
                :icon="Lock"
                disabled
                aria-label="自动同步连接不可删除"
              />
            </span>
          </el-tooltip>
        </template>
      </div>
    </div>
  </article>
</template>

<style scoped>
.ds-conn-card {
  display: flex;
  flex-direction: column;
  gap: 10px;
  min-width: 0;
  padding: 16px;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  box-shadow: var(--el-box-shadow-lighter);
}

.ds-conn-head {
  display: flex;
  align-items: center;
  gap: 10px;
}

.ds-conn-icon {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: none;
  width: 44px;
  height: 44px;
  font-size: 12px;
  font-weight: 700;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 10px;
}

.ds-conn-titles {
  flex: 1;
  min-width: 0;
}

.ds-conn-name {
  overflow: hidden;
  font-size: 15px;
  font-weight: 600;
  line-height: 1.5;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--el-text-color-primary);
}

.ds-conn-code {
  overflow: hidden;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  line-height: 1.4;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: var(--el-text-color-secondary);
}

.ds-conn-tags {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
}

.ds-conn-desc {
  margin: 0;
  min-height: 20px;
  font-size: 12px;
  line-height: 1.7;
  color: var(--el-text-color-regular);
  word-break: break-word;
}

.ds-conn-desc.is-empty {
  color: var(--el-text-color-placeholder);
}

.ds-conn-facts {
  display: flex;
  flex-direction: column;
  gap: 6px;
  padding: 10px 12px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.ds-conn-fact {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
  word-break: break-word;
}

.ds-conn-fact .el-icon {
  flex: none;
  margin-top: 3px;
  color: var(--el-color-primary);
}

.ds-conn-fact code {
  padding: 1px 4px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 11px;
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-conn-extra {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-wrap: wrap;
  font-size: 12px;
}

.ds-conn-testing {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 8px 10px;
  font-size: 12px;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-lighter);
  border-radius: 8px;
}

.ds-conn-test-result {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  padding: 8px 10px;
  font-size: 12px;
  line-height: 1.6;
  border-radius: 8px;
  word-break: break-word;
}

.ds-conn-test-result.is-success {
  color: var(--el-color-success);
  background: var(--el-color-success-light-9);
  border: 1px solid var(--el-color-success-light-7);
}

.ds-conn-test-result.is-error {
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
  border: 1px solid var(--el-color-danger-light-7);
}

.ds-conn-error {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  padding: 8px 10px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-color-danger);
  background: var(--el-color-danger-light-9);
  border: 1px solid var(--el-color-danger-light-7);
  border-radius: 8px;
  word-break: break-word;
}

.ds-conn-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  flex-wrap: wrap;
  margin-top: auto;
  padding-top: 10px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.ds-conn-actions {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.ds-conn-lock {
  display: inline-flex;
}
</style>
