<script setup lang="ts">
import { computed } from 'vue';
import { useRouter } from 'vue-router';
import {
  ArrowRight,
  Check,
  CircleCheck,
  Clock,
  Close,
  Coin,
  DataLine,
  Document,
  Grid,
  InfoFilled,
  Key,
  Lightning,
  MagicStick,
  RefreshRight,
  User,
  Warning,
} from '@element-plus/icons-vue';
import type { DataStudioAiSuggestion } from '../api';
import {
  formatDateTime,
  parseMetadataSuggestion,
  suggestionKindLabel,
  suggestionStatusLabel,
  suggestionStatusTag,
  type MetadataSuggestion,
} from '../datastudio.logic';
import {
  acceptActionLabel,
  joinDdlStatements,
  metadataColumnFlags,
  parseDdlSuggestionView,
  parseHtmlSuggestionView,
  parseSqlSuggestionView,
  suggestionFooter,
  suggestionKindTone,
  type SuggestionFooterAction,
} from './aiWorkbench.logic';
import AiCodeCard from './AiCodeCard.vue';
import AiKindIcon from './AiKindIcon.vue';

defineOptions({ name: 'AiSuggestionDetail' });

const props = defineProps<{ suggestion: DataStudioAiSuggestion }>();

const emit = defineEmits<{
  accept: [suggestion: DataStudioAiSuggestion];
  reject: [suggestion: DataStudioAiSuggestion];
  'execute-ddl': [suggestion: DataStudioAiSuggestion];
  'go-generate': [];
  'go-versions': [pageCode: string];
}>();

const router = useRouter();

const kind = computed(() => (props.suggestion.kind || '').trim().toLowerCase());
const status = computed(() => (props.suggestion.status || '').trim().toLowerCase());
const target = computed(
  () => props.suggestion.targetName || suggestionKindLabel(props.suggestion.kind) || '未命名建议',
);
const kindTone = computed(() => suggestionKindTone(props.suggestion.kind));
const metadata = computed<MetadataSuggestion>(() =>
  kind.value === 'metadata' ? parseMetadataSuggestion(props.suggestion.resultJson) : { table: {}, columns: [] },
);
const sql = computed(() => parseSqlSuggestionView(props.suggestion.resultJson));
const html = computed(() => parseHtmlSuggestionView(props.suggestion.resultJson));
const ddl = computed(() => parseDdlSuggestionView(props.suggestion.resultJson));
const footer = computed(() => suggestionFooter(props.suggestion));
const ddlStatementsText = computed(() => joinDdlStatements(ddl.value.statements));
const rollbackText = computed(() => joinDdlStatements(ddl.value.rollback));
const hasMetadataTableSuggestion = computed(() => !!(metadata.value.table.displayName || metadata.value.table.description));
const htmlStats = computed(() => {
  const content = html.value.html;
  if (!content) return '无内容';
  return `${content.split('\n').length} 行 · ${content.length} 字符`;
});
const tableActionLabel = computed(() => (status.value === 'executed' ? '去数据表登记' : '去数据表查看'));

const reviewEntries = computed<{ label: string; value: string }[]>(() => {
  const suggestion = props.suggestion;
  const entries: { label: string; value: string }[] = [];
  if (suggestion.reviewedBy) entries.push({ label: '审核人', value: suggestion.reviewedBy });
  if (suggestion.reviewedTime) entries.push({ label: '审核时间', value: formatDateTime(suggestion.reviewedTime) });
  if (suggestion.executedBy) entries.push({ label: '执行人', value: suggestion.executedBy });
  if (suggestion.executedTime) entries.push({ label: '执行时间', value: formatDateTime(suggestion.executedTime) });
  if (suggestion.backupPath) entries.push({ label: '备份', value: suggestion.backupPath });
  return entries;
});

const remarkText = computed(() => {
  const suggestion = props.suggestion;
  // 执行失败的 DDL 已用独立提示块展示失败原因，避免重复
  if (kind.value === 'ddl' && status.value === 'failed') return '';
  return suggestion.reviewRemark || suggestion.remark || '';
});
const remarkLabel = computed(() => (props.suggestion.reviewRemark ? '审核意见' : '备注'));

function onAction(action: SuggestionFooterAction): void {
  const suggestion = props.suggestion;
  if (action === 'accept') emit('accept', suggestion);
  else if (action === 'reject') emit('reject', suggestion);
  else if (action === 'execute-ddl') emit('execute-ddl', suggestion);
  else if (action === 'goto-generate') emit('go-generate');
  else if (action === 'goto-versions') emit('go-versions', suggestion.targetName || '');
  else if (action === 'goto-tables') void router.push('/DataStudio/StudioTable');
  else if (action === 'goto-queries') void router.push('/DataStudio/StudioPage');
}
</script>

<template>
  <article class="ds-card ds-ai-detail" aria-label="建议详情">
    <header class="ds-ai-detail-head">
      <AiKindIcon :kind="props.suggestion.kind" size="lg" />
      <div class="ds-ai-detail-head-main">
        <h3 class="ds-ai-detail-title">{{ target }}</h3>
        <div class="ds-ai-detail-sub">
          <span class="ds-pill ds-ai-kind-pill" :class="`is-${kindTone}`">
            {{ suggestionKindLabel(props.suggestion.kind) }}
          </span>
          <span class="ds-ai-status" :class="`is-${suggestionStatusTag(props.suggestion.status)}`">
            {{ suggestionStatusLabel(props.suggestion.status) }}
          </span>
          <span v-if="kind === 'ddl' && status === 'pending'" class="ds-pill ds-pill-danger">
            物理变更 · 需二次确认
          </span>
        </div>
      </div>
      <span class="ds-ai-detail-id">#{{ props.suggestion.id ?? '—' }}</span>
    </header>

    <div class="ds-ai-detail-meta">
      <span>
        <el-icon><MagicStick /></el-icon>
        模型 <b>{{ props.suggestion.model || '—' }}</b>
      </span>
      <span>
        <el-icon><User /></el-icon>
        创建人 <b>{{ props.suggestion.createUser || '—' }}</b>
      </span>
      <span>
        <el-icon><Clock /></el-icon>
        创建时间 <b>{{ formatDateTime(props.suggestion.createTime) }}</b>
      </span>
    </div>

    <div class="ds-ai-prompt-box">
      <span>需求 / 提示</span>
      <p>{{ props.suggestion.prompt || '未填写额外需求' }}</p>
    </div>

    <div class="ds-ai-detail-body">
      <!-- 元数据建议 -->
      <template v-if="kind === 'metadata'">
        <div v-if="hasMetadataTableSuggestion" class="ds-ai-callout ds-ai-callout--info">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body">
            <b>表级建议：</b>显示名「{{ metadata.table.displayName || '—' }}」；说明「{{
              metadata.table.description || '—'
            }}」。
          </div>
        </div>
        <div v-if="metadata.columns.length" class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><Grid /></el-icon>
              字段展示配置预览
            </h4>
            <span class="ds-ai-hint">{{ metadata.columns.length }} 个字段 · 物理表结构不变</span>
          </div>
          <div class="ds-ai-table-scroll">
            <table class="ds-ai-table">
              <thead>
                <tr>
                  <th>字段</th>
                  <th>显示名</th>
                  <th>说明</th>
                  <th>展示配置</th>
                </tr>
              </thead>
              <tbody>
                <tr v-for="column in metadata.columns" :key="column.name">
                  <td><code>{{ column.name }}</code></td>
                  <td>{{ column.displayName || '—' }}</td>
                  <td>{{ column.description || '—' }}</td>
                  <td>
                    <div class="ds-ai-field-chips">
                      <span
                        v-for="flag in metadataColumnFlags(column)"
                        :key="flag.label"
                        class="ds-pill"
                        :class="flag.on ? 'ds-ai-flag-on' : 'ds-ai-flag-off'"
                      >
                        {{ flag.label }}
                      </span>
                    </div>
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
        </div>
        <div v-else class="ds-ai-callout ds-ai-callout--info ds-ai-gap-top">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body">
            {{ hasMetadataTableSuggestion ? '该建议只包含表级信息，没有字段级变更。' : '该建议没有可预览的字段变更。' }}
          </div>
        </div>
      </template>

      <!-- SQL 草稿 -->
      <template v-if="kind === 'sql'">
        <div v-if="sql.notes" class="ds-ai-callout ds-ai-callout--info">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body"><b>生成说明：</b>{{ sql.notes }}</div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><DataLine /></el-icon>
              SQL 预览
            </h4>
            <span class="ds-ai-hint">只读查询草稿</span>
          </div>
          <AiCodeCard label="AI 草稿 · 只读 SELECT" lang="SQL" :code="sql.sql" />
        </div>
        <div class="ds-ai-panels">
          <div class="ds-ai-subcard">
            <div class="ds-ai-subcard-head">
              <h5>参数声明</h5>
              <span class="ds-ai-count">{{ sql.parameters.length }}</span>
            </div>
            <div v-if="sql.parameters.length" class="ds-ai-param-list">
              <div v-for="param in sql.parameters" :key="param.name" class="ds-ai-param-item">
                <span class="ds-ai-param-name">@{{ param.name }}</span>
                <span class="ds-ai-param-label">{{ param.label }}</span>
                <span>{{ param.type }}</span>
                <span :class="{ 'ds-ai-param-required': param.required }">{{ param.required ? '必填' : '可选' }}</span>
                <span v-if="param.defaultText !== undefined" class="ds-ai-param-default">默认 {{ param.defaultText }}</span>
                <span v-if="param.description" class="ds-ai-param-note">{{ param.description }}</span>
              </div>
            </div>
            <div v-else class="ds-ai-hint">没有声明参数。</div>
          </div>
          <div class="ds-ai-subcard">
            <div class="ds-ai-subcard-head">
              <h5>结果字段白名单</h5>
              <span class="ds-ai-count">{{ sql.fields.length }}</span>
            </div>
            <div v-if="sql.fields.length" class="ds-ai-field-chips">
              <span v-for="field in sql.fields" :key="field.name" class="ds-ai-field-chip">
                <b>{{ field.label }}</b>
                <code v-if="field.label !== field.name">{{ field.name }}</code>
                <i v-if="field.type">{{ field.type }}</i>
              </span>
            </div>
            <div v-else class="ds-ai-hint">尚未声明结果字段白名单。</div>
          </div>
        </div>
        <div v-if="status === 'pending'" class="ds-ai-callout ds-ai-callout--warning ds-ai-gap-top">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            <b>接受后不会立即生效：</b>AI 草稿只写入这条停用的查询草稿，不会自动启用或发布；请到「查询与看板」人工复核 SQL
            与结果字段后再启用。
          </div>
        </div>
      </template>

      <!-- HTML 草稿 -->
      <template v-if="kind === 'html'">
        <div v-if="html.notes" class="ds-ai-callout ds-ai-callout--info">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body"><b>版本说明：</b>{{ html.notes }}</div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><Document /></el-icon>
              HTML 草稿预览
            </h4>
            <span class="ds-ai-hint">{{ htmlStats }} · 在沙箱 iframe 中运行，不能访问同源与外网</span>
          </div>
          <AiCodeCard label="AI 草稿 · HTML" lang="HTML" :code="html.html" tall />
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><Key /></el-icon>
              动作白名单
            </h4>
            <span class="ds-ai-hint">仅允许调用本页已启用的查询</span>
          </div>
          <div class="ds-ai-subcard">
            <div v-if="html.allowList.length" class="ds-ai-field-chips">
              <code v-for="name in html.allowList" :key="name" class="ds-ai-allow-code">{{ name }}</code>
            </div>
            <div v-else class="ds-ai-hint">建议未预置白名单；接受时可从本页已启用的查询中选择，未选择时草稿版本不能调用数据接口。</div>
            <div class="ds-ai-hint ds-ai-gap-top">
              接受后会创建新的草稿版本，<b>不会自动审批或发布</b>；只有白名单内且已启用的页面查询才能被页面调用。
            </div>
          </div>
        </div>
        <div v-if="status === 'pending'" class="ds-ai-callout ds-ai-callout--warning ds-ai-gap-top">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            <b>接受只创建草稿：</b>新版本需要在「HTML 版本」中审批通过、再发布后才会对前台生效；已发布版本内容不可修改。
          </div>
        </div>
      </template>

      <!-- AI 建模 / DDL 草稿 -->
      <template v-if="kind === 'ddl'">
        <div v-if="ddl.summary || ddl.databaseName" class="ds-ai-callout ds-ai-callout--info">
          <el-icon><InfoFilled /></el-icon>
          <div class="ds-ai-callout-body">
            <template v-if="ddl.summary"><b>变更说明：</b>{{ ddl.summary }} </template>
            <template v-if="ddl.databaseName">
              目标连接：<b>{{ ddl.databaseName }}</b><span v-if="ddl.dbType">（{{ ddl.dbType }}）</span>。
            </template>
          </div>
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><Coin /></el-icon>
              变更语句
            </h4>
            <span class="ds-ai-hint">{{ ddl.tableName || '目标表' }}</span>
          </div>
          <AiCodeCard label="DDL 预览" lang="SQL" :code="ddlStatementsText" />
        </div>
        <div class="ds-ai-section">
          <div class="ds-ai-section-head">
            <h4>
              <el-icon><RefreshRight /></el-icon>
              回滚语句
            </h4>
            <span class="ds-ai-hint">执行前随表结构一起写入备份文件</span>
          </div>
          <AiCodeCard v-if="rollbackText" label="回滚预览" lang="SQL" :code="rollbackText" />
          <div v-else class="ds-ai-hint">未提供回滚语句，执行前仍会写入表结构备份。</div>
        </div>
        <div class="ds-ai-callout ds-ai-callout--warning ds-ai-gap-top">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            <b>DDL 是物理变更：</b>仅允许 CREATE TABLE / CREATE INDEX / ALTER TABLE ADD
            COLUMN。<b>接受只代表审批通过，不会立即执行</b>；执行前会自动备份表结构与回滚语句，但仍需人工二次确认。
          </div>
        </div>
        <div v-if="status === 'accepted'" class="ds-ai-callout ds-ai-callout--danger ds-ai-gap-top">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            <b>已审批，尚未执行。</b>请确认目标连接与语句无误后，点击下方「执行 DDL」并再次确认；执行后无法自动撤销。
          </div>
        </div>
        <div v-if="status === 'executed'" class="ds-ai-callout ds-ai-callout--success ds-ai-gap-top">
          <el-icon><CircleCheck /></el-icon>
          <div class="ds-ai-callout-body">
            <b>DDL 已执行</b> · 执行人 {{ props.suggestion.executedBy || '—' }} ·
            {{ formatDateTime(props.suggestion.executedTime) }}<br />
            执行前已备份表结构与回滚语句：<code class="ds-ai-inline-code">{{ props.suggestion.backupPath || '—' }}</code>。物理表结构已变化，<b>还需到「数据表」登记该表</b>才能配置字段与页面。
          </div>
        </div>
        <div v-if="status === 'failed'" class="ds-ai-callout ds-ai-callout--danger ds-ai-gap-top">
          <el-icon><Warning /></el-icon>
          <div class="ds-ai-callout-body">
            <b>执行失败：</b>{{ props.suggestion.remark || '未返回失败原因。' }}<br />
            未完成物理变更，可查看错误后重新生成草稿或联系管理员。
          </div>
        </div>
      </template>
    </div>

    <div v-if="reviewEntries.length" class="ds-ai-review-meta">
      <span v-for="entry in reviewEntries" :key="entry.label">{{ entry.label }} <b>{{ entry.value }}</b></span>
    </div>
    <div v-if="remarkText" class="ds-ai-review-remark">
      <b>{{ remarkLabel }}</b>{{ remarkText }}
    </div>

    <footer class="ds-ai-detail-foot">
      <div class="ds-ai-detail-foot-note">{{ footer.note }}</div>
      <div class="ds-ai-detail-actions">
        <template v-if="footer.actions.includes('reject')">
          <el-button type="danger" plain :icon="Close" @click="onAction('reject')">驳回</el-button>
        </template>
        <template v-if="footer.actions.includes('accept')">
          <el-button :type="kind === 'ddl' ? 'warning' : 'primary'" :icon="Check" @click="onAction('accept')">
            {{ footer.acceptLabel || acceptActionLabel(props.suggestion.kind) }}
          </el-button>
        </template>
        <template v-if="footer.actions.includes('execute-ddl')">
          <el-button type="danger" :icon="Lightning" @click="onAction('execute-ddl')">执行 DDL</el-button>
        </template>
        <template v-if="footer.actions.includes('goto-queries')">
          <el-button :icon="ArrowRight" @click="onAction('goto-queries')">去查询与看板复核</el-button>
        </template>
        <template v-if="footer.actions.includes('goto-versions')">
          <el-button :icon="RefreshRight" @click="onAction('goto-versions')">去 HTML 版本审批</el-button>
        </template>
        <template v-if="footer.actions.includes('goto-tables')">
          <el-button :icon="Grid" @click="onAction('goto-tables')">{{ tableActionLabel }}</el-button>
        </template>
        <template v-if="footer.actions.includes('goto-generate')">
          <el-button :icon="MagicStick" @click="onAction('goto-generate')">重新生成草稿</el-button>
        </template>
      </div>
    </footer>
  </article>
</template>
