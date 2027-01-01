<script setup lang="ts">
import { computed } from 'vue';
import { ElMessage } from 'element-plus';
import {
  CircleCheck,
  CopyDocument,
  Delete,
  Document,
  Edit,
  List,
  Lock,
  MagicStick,
  Refresh,
  Timer,
  User,
} from '@element-plus/icons-vue';
import type { StudioQuery } from '../api';
import {
  parseQueryFields,
  parseQueryParameters,
  queryLimitViews,
  queryTitle,
} from '../queries/queries.logic';
import { copyTextToClipboard } from '../queries/clipboard';

defineOptions({ name: 'QueryDetailPanel' });

const props = defineProps<{
  query: StudioQuery;
  pageTitle: string;
  toggling?: boolean;
  deleting?: boolean;
}>();

const emit = defineEmits<{
  edit: [];
  remove: [];
  toggle: [query: StudioQuery, value: boolean];
  'go-ai': [];
}>();

const title = computed(() => queryTitle(props.query));
const enabled = computed(() => props.query.enable === true);
const sqlText = computed(() => (props.query.sql || '').trim());
const hasSql = computed(() => sqlText.value.length > 0);
const canToggle = computed(() => props.toggling !== true && (enabled.value || hasSql.value));
const parameterResult = computed(() => parseQueryParameters(props.query.parameters));
const fieldResult = computed(() => parseQueryFields(props.query.fields));
const limits = computed(() => queryLimitViews(props.query));

function onToggle(value: string | number | boolean): void {
  emit('toggle', props.query, value === true);
}

async function copySql(): Promise<void> {
  if (!hasSql.value) return;
  const ok = await copyTextToClipboard(sqlText.value);
  if (ok) ElMessage.success('已复制 SQL 模板');
  else ElMessage.error('复制失败，请手动选择 SQL 复制');
}
</script>

<template>
  <div class="query-detail" role="tabpanel">
    <div class="query-detail-head">
      <div class="query-detail-title-wrap">
        <span class="query-detail-icon">
          <el-icon><Document /></el-icon>
        </span>
        <div class="query-detail-main">
          <div class="query-detail-title">
            <h3>{{ title }}</h3>
            <code class="query-detail-code">{{ query.name || '—' }}</code>
            <span v-if="!enabled" class="ds-pill ds-pill-warning">停用草稿</span>
          </div>
          <p v-if="query.description" class="query-detail-desc">{{ query.description }}</p>
          <p class="query-detail-hint">新查询默认停用，不会自动启用；复核只读 SQL 后再手动开启。</p>
        </div>
      </div>

      <div class="query-detail-controls">
        <span class="ds-pill ds-pill-primary">
          <el-icon><Lock /></el-icon>
          只读 SELECT
        </span>
        <span class="query-state-text" :class="{ 'is-off': !enabled }">{{ enabled ? '已启用' : '已停用' }}</span>
        <el-switch
          :model-value="enabled"
          :loading="props.toggling"
          :disabled="!canToggle"
          aria-label="启用或停用查询"
          @change="onToggle"
        />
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
      </div>
    </div>

    <section class="query-block">
      <div class="query-block-head">
        <h4 class="query-block-title">
          <el-icon><Document /></el-icon>
          SQL 模板
        </h4>
        <el-button v-if="hasSql" size="small" :icon="CopyDocument" @click="copySql">复制</el-button>
      </div>
      <pre v-if="hasSql" class="ds-code-block query-sql">{{ sqlText }}</pre>
      <el-alert
        v-else
        type="warning"
        :closable="false"
        show-icon
        title="还没有 SQL 模板"
        description="请编辑查询补充只读 SQL，或让 AI 起草 SQL 草稿。停用草稿不会被页面调用，也不会自动启用。"
      />
      <div v-if="!hasSql" class="query-empty-actions">
        <el-button size="small" type="primary" :icon="Edit" @click="emit('edit')">编辑查询</el-button>
        <el-button size="small" :icon="MagicStick" @click="emit('go-ai')">让 AI 起草 SQL</el-button>
      </div>
    </section>

    <div class="query-panels">
      <section class="query-panel">
        <div class="query-panel-head">
          <h4>参数</h4>
          <span class="ds-pill">{{ parameterResult.items.length }}</span>
          <span class="ds-muted query-panel-hint">@name 模板参数</span>
        </div>
        <template v-if="parameterResult.ok">
          <p v-if="parameterResult.items.length === 0" class="ds-muted query-panel-empty">
            这条查询没有参数，直接返回结果。
          </p>
          <ul v-else class="query-param-list">
            <li v-for="param in parameterResult.items" :key="param.name" class="query-param">
              <div class="query-param-line">
                <span class="query-param-name">@{{ param.name }}</span>
                <span class="query-param-label">{{ param.label }}</span>
                <span class="ds-pill query-param-pill">{{ param.type }}</span>
                <span class="query-param-required" :class="{ 'is-required': param.required }">
                  {{ param.required ? '必填' : '可选' }}
                </span>
                <span v-if="param.defaultText" class="ds-muted">默认 {{ param.defaultText }}</span>
              </div>
              <div v-if="param.description" class="ds-muted query-param-desc">{{ param.description }}</div>
            </li>
          </ul>
        </template>
        <template v-else>
          <el-alert
            type="warning"
            :closable="false"
            show-icon
            :title="parameterResult.error"
            description="以下是参数定义的原始内容，请检查 JSON。"
          />
          <pre class="ds-code-block query-raw">{{ parameterResult.raw }}</pre>
        </template>
      </section>

      <section class="query-panel">
        <div class="query-panel-head">
          <h4>结果字段白名单</h4>
          <span class="ds-pill">{{ fieldResult.items.length }}</span>
          <span class="ds-muted query-panel-hint">只向前端返回这些字段</span>
        </div>
        <template v-if="fieldResult.ok">
          <p v-if="fieldResult.items.length === 0" class="ds-muted query-panel-empty">
            尚未声明结果字段白名单，接口只返回 SQL 实际列。
          </p>
          <div v-else class="query-field-chips">
            <span v-for="field in fieldResult.items" :key="field.name" class="query-field-chip">
              <strong>{{ field.label }}</strong>
              <code>{{ field.name }}</code>
              <i>{{ field.type || '—' }}</i>
            </span>
          </div>
        </template>
        <template v-else>
          <el-alert
            type="warning"
            :closable="false"
            show-icon
            :title="fieldResult.error"
            description="以下是结果字段的原始内容，请检查 JSON。"
          />
          <pre class="ds-code-block query-raw">{{ fieldResult.raw }}</pre>
        </template>
      </section>
    </div>

    <div class="query-meta-chips">
      <span class="ds-pill"><el-icon><Timer /></el-icon>超时 {{ limits.timeout }}</span>
      <span class="ds-pill"><el-icon><List /></el-icon>最多 {{ limits.maxRows }}</span>
      <span class="ds-pill"><el-icon><Refresh /></el-icon>缓存 {{ limits.cacheSeconds }}</span>
      <span class="ds-pill"><el-icon><User /></el-icon>权限跟随页面菜单</span>
    </div>

    <div class="query-note">
      <el-icon class="query-note-icon"><Lock /></el-icon>
      <div class="query-note-main">
        <div class="query-note-title">
          <el-icon><CircleCheck /></el-icon>
          只读 SQL 保护与查询权限
        </div>
        <ul class="query-note-list">
          <li>只允许单条 <strong>SELECT</strong> 查询，禁止 INSERT / UPDATE / DELETE / DDL 与多语句；保存时由服务端再次校验。</li>
          <li>服务端强制超时、最大行数（{{ limits.maxRows }}）与结果缓存（{{ limits.cacheSeconds }}）。</li>
          <li>
            查询权限跟随所属页面「<strong>{{ pageTitle }}</strong>」的菜单：不单独挂菜单，也不单独授权；能进入页面才能调用该页查询。
          </li>
          <li>标注「服务端注入」的参数（如 @TenantId、@DeptIds、@CustomerId）不接受前台传值，避免越权读取。</li>
        </ul>
      </div>
    </div>
  </div>
</template>

<style scoped>
.query-detail {
  display: flex;
  flex-direction: column;
  gap: 12px;
  min-width: 0;
}

.query-detail-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
  padding-top: 4px;
}

.query-detail-title-wrap {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  min-width: 0;
}

.query-detail-icon {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 32px;
  height: 32px;
  font-size: 15px;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 9px;
}

.query-detail-main {
  display: flex;
  flex-direction: column;
  gap: 3px;
  min-width: 0;
}

.query-detail-title {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-detail-title h3 {
  margin: 0;
  font-size: 15px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-detail-code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.query-detail-desc {
  margin: 0;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-detail-hint {
  margin: 0;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.query-detail-controls {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-state-text {
  font-size: 12px;
  color: var(--el-text-color-regular);
}

.query-state-text.is-off {
  color: var(--el-text-color-secondary);
}

.query-block {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.query-block-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.query-block-title {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  margin: 0;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-sql {
  max-height: 340px;
}

.query-empty-actions {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
}

.query-panels {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.query-panel {
  display: flex;
  flex-direction: column;
  gap: 8px;
  min-width: 0;
  padding: 12px;
  background: var(--el-bg-color);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.query-panel-head {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
}

.query-panel-head h4 {
  margin: 0;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-panel-hint {
  margin-left: auto;
}

.query-panel-empty {
  margin: 0;
  line-height: 1.6;
}

.query-param-list {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.query-param {
  display: flex;
  flex-direction: column;
  gap: 3px;
  min-width: 0;
}

.query-param-line {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 5px;
  font-size: 12px;
}

.query-param-name {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-weight: 600;
  color: var(--el-color-warning);
}

.query-param-label {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.query-param-pill {
  font-size: 11px;
  padding: 0 6px;
}

.query-param-required {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}

.query-param-required.is-required {
  color: var(--el-color-danger);
}

.query-param-desc {
  line-height: 1.5;
}

.query-field-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.query-field-chip {
  display: inline-flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 4px;
  padding: 4px 8px;
  font-size: 12px;
  background: var(--el-fill-color-light);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.query-field-chip strong {
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-field-chip code {
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 11px;
  color: var(--el-text-color-regular);
}

.query-field-chip i {
  font-style: normal;
  font-size: 11px;
  color: var(--el-text-color-secondary);
}

.query-raw {
  max-height: 200px;
}

.query-meta-chips {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
}

.query-meta-chips .ds-pill {
  gap: 3px;
}

.query-note {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  padding: 10px 12px;
  background: var(--el-color-primary-light-9);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
}

.query-note-icon {
  flex-shrink: 0;
  margin-top: 3px;
  font-size: 14px;
  color: var(--el-color-primary);
}

.query-note-main {
  min-width: 0;
}

.query-note-title {
  display: flex;
  align-items: center;
  gap: 4px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.query-note-list {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin: 6px 0 0;
  padding-left: 18px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
}

.query-note-list strong {
  color: var(--el-text-color-primary);
}

@media (max-width: 900px) {
  .query-panels {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
