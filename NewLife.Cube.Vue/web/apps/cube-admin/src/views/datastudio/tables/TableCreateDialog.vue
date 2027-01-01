<script setup lang="ts">
/** 新建数据表弹窗：登记物理表/视图并选择所属连接 */
import { computed, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import {
  createEntity,
  dataStudioApi,
  errorMessage,
  type StudioDatabase,
  type StudioTable,
} from '../api';
import { connectionOptionLabel } from './tables.logic';
import {
  buildTableCreatePayload,
  createDefaultTableForm,
  validateTableCreateForm,
  type TableCreateForm,
  type TableFieldErrorMap,
} from './tableSettings.logic';

defineOptions({ name: 'TableCreateDialog' });

const props = defineProps<{
  modelValue: boolean;
  databases: StudioDatabase[];
  tables: StudioTable[];
  defaultDatabaseId?: number | null;
}>();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  created: [created: { id?: number | string; name: string; databaseId: number }];
}>();

const visible = computed({
  get: () => props.modelValue,
  set: (value: boolean) => emit('update:modelValue', value),
});

const form = ref<TableCreateForm>(createDefaultTableForm([], null));
const errors = ref<TableFieldErrorMap>({});
const submitting = ref(false);
const submitError = ref('');

function resetForm(): void {
  form.value = createDefaultTableForm(props.databases, props.defaultDatabaseId);
  errors.value = {};
  submitError.value = '';
  submitting.value = false;
}

watch(
  () => props.modelValue,
  (open) => {
    if (open) resetForm();
  },
);

function clearError(key: string): void {
  if (!errors.value[key]) return;
  const next = { ...errors.value };
  delete next[key];
  errors.value = next;
}

async function submit(): Promise<void> {
  if (submitting.value) return;
  errors.value = validateTableCreateForm(form.value, props.databases, props.tables);
  if (Object.keys(errors.value).length > 0) {
    ElMessage.error('请先修正表单中的错误');
    return;
  }
  submitting.value = true;
  submitError.value = '';
  try {
    const payload = buildTableCreatePayload(form.value);
    const saved = await createEntity<StudioTable>(dataStudioApi.tables, payload);
    ElMessage.success('数据表已创建，可继续配置字段');
    emit('created', {
      id: saved?.id,
      name: form.value.name.trim(),
      databaseId: Number(form.value.databaseId),
    });
    visible.value = false;
  } catch (err) {
    submitError.value = errorMessage(err);
    ElMessage.error(submitError.value);
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <el-dialog
    v-model="visible"
    title="新建数据表"
    width="640px"
    :close-on-click-modal="false"
    destroy-on-close
    append-to-body
  >
    <div class="ds-table-create">
      <p class="ds-muted ds-create-tip">
        先登记物理表或视图，创建后可直接在字段抽屉里继续完善配置。资源编码稳定且唯一，创建后不建议修改。
      </p>
      <el-alert
        v-if="databases.length === 0"
        type="warning"
        :closable="false"
        show-icon
        title="还没有数据连接"
      >
        <div>
          新建数据表前需要先创建数据连接。
          <router-link to="/DataStudio/StudioDatabase">去数据连接</router-link>
        </div>
      </el-alert>
      <el-form label-position="top" class="ds-create-form" @submit.prevent>
        <div class="ds-form-grid">
          <el-form-item label="所属连接" required :error="errors.databaseId">
            <el-select
              v-model="form.databaseId"
              filterable
              placeholder="选择所属连接"
              style="width: 100%"
              @change="clearError('databaseId')"
            >
              <el-option
                v-for="item in databases"
                :key="String(item.id)"
                :label="connectionOptionLabel(item)"
                :value="Number(item.id)"
              />
            </el-select>
          </el-form-item>
          <el-form-item label="资源编码" required :error="errors.name">
            <el-input
              v-model="form.name"
              placeholder="例如 order_archive"
              autocomplete="off"
              maxlength="100"
              @input="clearError('name')"
            />
            <div class="ds-fctl-hint">
              建议小写字母开头，仅含字母、数字与下划线；同一连接下唯一。
            </div>
          </el-form-item>
          <el-form-item label="显示名" required :error="errors.displayName">
            <el-input
              v-model="form.displayName"
              placeholder="例如 订单归档"
              autocomplete="off"
              maxlength="100"
              @input="clearError('displayName')"
            />
          </el-form-item>
          <el-form-item label="物理表 / 视图" required :error="errors.tableName">
            <el-input
              v-model="form.tableName"
              placeholder="例如 dbo.OrdersArchive"
              autocomplete="off"
              maxlength="200"
              @input="clearError('tableName')"
            />
          </el-form-item>
          <el-form-item label="说明" class="ds-span-2" :error="errors.description">
            <el-input
              v-model="form.description"
              type="textarea"
              :rows="2"
              maxlength="500"
              placeholder="这张表用于什么场景，方便同事识别"
              @input="clearError('description')"
            />
          </el-form-item>
          <el-form-item label="启用状态" class="ds-span-2">
            <el-switch v-model="form.enable" active-text="启用" inactive-text="停用" />
            <div class="ds-fctl-hint">随时可以在数据表列表或表设置中调整启用状态。</div>
          </el-form-item>
        </div>
      </el-form>
      <el-alert v-if="submitError" type="error" :closable="false" show-icon :title="submitError" />
      <p class="ds-muted ds-create-tip">
        系统不会自动修改物理表结构；新表创建后可在字段配置中逐个新增字段。
      </p>
    </div>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button
        type="primary"
        :loading="submitting"
        :disabled="databases.length === 0"
        @click="submit"
      >
        创建并配置字段
      </el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.ds-table-create {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.ds-create-form :deep(.el-form-item) {
  margin-bottom: 4px;
}

.ds-create-tip {
  margin: 0;
  line-height: 1.6;
}

.ds-fctl-hint {
  margin-top: 4px;
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}
</style>
