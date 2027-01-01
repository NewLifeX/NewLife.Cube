<script setup lang="ts">
/** 表设置与行级权限面板：基础信息、行级权限与危险区（保存与删除由抽屉统一处理） */
import { computed } from 'vue';
import { Delete, Grid, Lock, WarningFilled } from '@element-plus/icons-vue';
import {
  ROW_FILTER_PLACEHOLDER,
  describeRowPermission,
  type TableSettingsDraft,
} from '../tables/tableSettings.logic';

defineOptions({ name: 'TableSettingsPanel' });

const props = defineProps<{
  modelValue: TableSettingsDraft;
  databaseLabel: string;
  errors: Record<string, string>;
  fieldCount: number;
}>();

const emit = defineEmits<{
  'update:modelValue': [value: TableSettingsDraft];
  delete: [];
}>();

const permissionSummary = computed(() =>
  describeRowPermission(props.modelValue.rowFilter, props.modelValue.systemRoles),
);

function patch<K extends keyof TableSettingsDraft>(key: K, value: TableSettingsDraft[K]): void {
  emit('update:modelValue', { ...props.modelValue, [key]: value });
}
</script>

<template>
  <div class="ds-settings">
    <el-alert type="info" :closable="false" show-icon class="ds-perm-tip">
      <template #title>行级权限在服务端生效</template>
      <div>
        行级权限在服务端拼接到查询条件，只返回当前用户可见的数据；表达式可使用
        {#TenantId}、{#UserId}、{#DeptIds} 等服务端变量。配置了豁免角色的用户不受该过滤限制。
      </div>
      <div class="ds-perm-tip-example">
        示例：<code>TenantId = {#TenantId}</code> 只返回当前租户数据；<code
          >DeptId IN ({#DeptIds})</code
        >
        按可访问部门过滤。<b>查询权限跟随页面菜单</b>，能进入页面才能调用该页查询。
      </div>
    </el-alert>

    <section class="ds-settings-section">
      <div class="ds-settings-title">
        <el-icon><Grid /></el-icon>
        <span>基础信息</span>
      </div>
      <div class="ds-form-grid">
        <div class="ds-fctl">
          <label class="ds-fctl-label">显示名 <span class="ds-required">*</span></label>
          <el-input
            :model-value="modelValue.displayName"
            placeholder="面向业务人员的数据表名称"
            maxlength="100"
            @update:model-value="(value: string) => patch('displayName', value)"
          />
          <div v-if="errors.displayName" class="ds-fctl-error">{{ errors.displayName }}</div>
        </div>
        <div class="ds-fctl">
          <label class="ds-fctl-label">资源编码</label>
          <el-input :model-value="modelValue.name" disabled />
          <div class="ds-fctl-hint">稳定且唯一，创建后不建议修改。</div>
        </div>
        <div class="ds-fctl">
          <label class="ds-fctl-label">物理表 / 视图 <span class="ds-required">*</span></label>
          <el-input
            :model-value="modelValue.tableName"
            placeholder="例如 dbo.Orders"
            maxlength="200"
            @update:model-value="(value: string) => patch('tableName', value)"
          />
          <div v-if="errors.tableName" class="ds-fctl-error">{{ errors.tableName }}</div>
        </div>
        <div class="ds-fctl">
          <label class="ds-fctl-label">所属连接</label>
          <el-input :model-value="databaseLabel" disabled />
          <div class="ds-fctl-hint">所属连接在新建数据表时确定，这里仅展示。</div>
        </div>
        <div class="ds-fctl">
          <label class="ds-fctl-label">排序</label>
          <el-input-number
            :model-value="modelValue.sort"
            :min="0"
            :step="1"
            :precision="0"
            controls-position="right"
            style="width: 100%"
            @update:model-value="(value: number | undefined) => patch('sort', Number(value ?? 0))"
          />
          <div v-if="errors.sort" class="ds-fctl-error">{{ errors.sort }}</div>
        </div>
        <div class="ds-fctl">
          <label class="ds-fctl-label">启用状态</label>
          <div class="ds-toggle-tile">
            <div class="ds-toggle-text">
              <div class="ds-toggle-title">启用数据表</div>
              <div class="ds-toggle-hint">停用后不影响物理表，但前台页面与查询不能再引用</div>
            </div>
            <el-switch
              :model-value="modelValue.enable"
              @update:model-value="
                (value: string | number | boolean) => patch('enable', Boolean(value))
              "
            />
          </div>
        </div>
        <div class="ds-fctl ds-span-2">
          <label class="ds-fctl-label">说明</label>
          <el-input
            :model-value="modelValue.description"
            type="textarea"
            :rows="2"
            maxlength="500"
            placeholder="这张表用于什么场景，方便同事识别"
            @update:model-value="(value: string) => patch('description', value)"
          />
          <div v-if="errors.description" class="ds-fctl-error">{{ errors.description }}</div>
        </div>
      </div>
    </section>

    <section class="ds-settings-section">
      <div class="ds-settings-title-row">
        <div class="ds-settings-title">
          <el-icon><Lock /></el-icon>
          <span>行级权限</span>
        </div>
        <span class="ds-muted">留空表示不限制行</span>
      </div>
      <div class="ds-form-grid">
        <div class="ds-fctl ds-span-2">
          <label class="ds-fctl-label">过滤表达式（RowFilter）</label>
          <el-input
            :model-value="modelValue.rowFilter"
            type="textarea"
            :rows="3"
            maxlength="1000"
            :placeholder="ROW_FILTER_PLACEHOLDER"
            @update:model-value="(value: string) => patch('rowFilter', value)"
          />
          <div v-if="errors.rowFilter" class="ds-fctl-error">{{ errors.rowFilter }}</div>
          <div class="ds-fctl-hint">
            支持服务端变量，如
            <code>{#TenantId}</code
            >、<code>{#UserId}</code>、<code>{#DeptIds}</code>；由服务端拼接，不信任前端传参。
          </div>
        </div>
        <div class="ds-fctl ds-span-2">
          <label class="ds-fctl-label">豁免角色（SystemRoles）</label>
          <el-input
            :model-value="modelValue.systemRoles"
            maxlength="500"
            placeholder="例如 管理员, 财务审计"
            @update:model-value="(value: string) => patch('systemRoles', value)"
          />
          <div v-if="errors.systemRoles" class="ds-fctl-error">{{ errors.systemRoles }}</div>
          <div class="ds-fctl-hint">
            逗号分隔；拥有这些角色的用户不受行级过滤限制。留空表示所有用户都受限。
          </div>
        </div>
      </div>
      <div class="ds-perm-summary">
        <el-icon><Lock /></el-icon>
        <span>{{ permissionSummary }}</span>
      </div>
    </section>

    <section class="ds-settings-section ds-danger-zone">
      <div class="ds-danger-main">
        <div class="ds-settings-title ds-danger-title">
          <el-icon><WarningFilled /></el-icon>
          <span>删除数据表</span>
        </div>
        <p class="ds-danger-desc">
          删除后，其下
          {{ fieldCount }}
          个字段配置与关联的查询引用将一并失效，且不可撤销。物理库中的数据不会被删除；如果只是暂时不用，建议先关闭启用开关。
        </p>
      </div>
      <el-button type="danger" plain :icon="Delete" @click="emit('delete')">删除数据表</el-button>
    </section>
  </div>
</template>

<style scoped>
.ds-settings {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.ds-perm-tip {
  align-items: flex-start;
}

.ds-perm-tip-example {
  margin-top: 4px;
  line-height: 1.7;
}

.ds-perm-tip code,
.ds-fctl-hint code,
.ds-perm-summary code {
  padding: 1px 4px;
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  color: var(--el-text-color-primary);
  background: var(--el-fill-color-light);
  border-radius: 4px;
}

.ds-settings-section {
  padding: 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
  background: var(--el-bg-color);
}

.ds-settings-title-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  margin-bottom: 10px;
}

.ds-settings-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-bottom: 10px;
  font-size: 14px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.ds-settings-title-row .ds-settings-title {
  margin-bottom: 0;
}

.ds-fctl {
  display: flex;
  flex-direction: column;
  gap: 4px;
  min-width: 0;
}

.ds-fctl-label {
  font-size: 13px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
}

.ds-required {
  color: var(--el-color-danger);
}

.ds-fctl-hint {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}

.ds-fctl-error {
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-color-danger);
}

.ds-toggle-tile {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  min-height: 32px;
  padding: 6px 10px;
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.ds-toggle-text {
  min-width: 0;
}

.ds-toggle-title {
  font-size: 12px;
  font-weight: 600;
  line-height: 1.5;
  color: var(--el-text-color-primary);
}

.ds-toggle-hint {
  font-size: 11px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}

.ds-perm-summary {
  display: flex;
  align-items: flex-start;
  gap: 6px;
  margin-top: 10px;
  padding: 10px 12px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.ds-danger-zone {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  flex-wrap: wrap;
  border-color: var(--el-color-danger-light-7);
  background: var(--el-color-danger-light-9);
}

.ds-danger-main {
  flex: 1;
  min-width: 240px;
}

.ds-danger-title {
  margin-bottom: 4px;
  color: var(--el-color-danger);
}

.ds-danger-desc {
  margin: 0;
  font-size: 12px;
  line-height: 1.7;
  color: var(--el-text-color-regular);
}
</style>
