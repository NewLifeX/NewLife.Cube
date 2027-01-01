<script setup lang="ts">
/** 新建/编辑数据连接弹窗：手工连接加密保存连接串，自动同步连接只登记连接名 */
import { computed, ref, watch } from 'vue';
import { ElMessage } from 'element-plus';
import {
  createEntity,
  dataStudioApi,
  errorMessage,
  updateEntity,
  type StudioDatabase,
} from '../api';
import {
  buildConnectionPayload,
  createConnectionForm,
  dbTypeOptionsWith,
  isConnectionNameReadonly,
  validateConnectionForm,
  type ConnectionFormErrors,
  type ConnectionFormModel,
} from '../connections/connections.logic';

defineOptions({ name: 'ConnectionFormDialog' });

const props = defineProps<{
  modelValue: boolean;
  connection: StudioDatabase | null;
  connections: StudioDatabase[];
}>();

const emit = defineEmits<{
  'update:modelValue': [value: boolean];
  saved: [mode: 'create' | 'edit', id?: number | string];
}>();

const visible = computed({
  get: () => props.modelValue,
  set: (value: boolean) => emit('update:modelValue', value),
});

const form = ref<ConnectionFormModel>(createConnectionForm());
const errors = ref<ConnectionFormErrors>({});
const saving = ref(false);
const submitError = ref('');

const editing = computed(() => props.connection != null && props.connection.id != null);
const editingId = computed(() => props.connection?.id ?? null);
const nameReadonly = computed(() => isConnectionNameReadonly(editing.value, form.value.isManual));
const hasStoredSecret = computed(() => editing.value && Boolean(props.connection?.isManual));
const dbTypeOptions = computed(() => dbTypeOptionsWith(form.value.dbType));
const dialogTitle = computed(() => (editing.value ? '编辑数据连接' : '新建数据连接'));
const modeHint = computed(() =>
  form.value.isManual
    ? '手工连接：连接字符串使用服务端密钥加密保存；保存后任何接口都不会再返回明文，编辑时留空即保持原值。'
    : '自动同步连接：只保存连接名，连接字符串由配置中心维护，数据工坊库不落库。',
);

function resetForm(): void {
  form.value = createConnectionForm(props.connection);
  errors.value = {};
  submitError.value = '';
  saving.value = false;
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
  if (saving.value) return;
  const isEdit = editing.value;
  const validation = validateConnectionForm(form.value, {
    editing: isEdit,
    editingId: editingId.value,
    originalIsManual: Boolean(props.connection?.isManual),
    existing: props.connections,
  });
  errors.value = validation;
  if (Object.keys(validation).length > 0) {
    ElMessage.error('请先修正表单中的错误');
    return;
  }
  saving.value = true;
  submitError.value = '';
  try {
    const payload = buildConnectionPayload(form.value);
    if (isEdit && props.connection?.id != null) {
      const id = props.connection.id;
      const updated = await updateEntity<StudioDatabase>(dataStudioApi.databases, id, payload);
      ElMessage.success(`已更新数据连接「${form.value.displayName.trim()}」`);
      visible.value = false;
      emit('saved', 'edit', updated?.id ?? id);
    } else {
      const created = await createEntity<StudioDatabase>(dataStudioApi.databases, payload);
      ElMessage.success(`数据连接「${form.value.displayName.trim()}」已创建，建议先测试连接`);
      visible.value = false;
      emit('saved', 'create', created?.id);
    }
  } catch (err) {
    submitError.value = errorMessage(err);
    ElMessage.error(submitError.value);
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <el-dialog
    v-model="visible"
    :title="dialogTitle"
    width="640px"
    :close-on-click-modal="false"
    destroy-on-close
    append-to-body
  >
    <div class="ds-conn-form">
      <p class="ds-muted ds-form-tip">
        {{
          editing
            ? '修改连接信息；自动同步连接的连接名与连接串由配置中心管理。'
            : '选择连接方式后填写信息。自动同步连接只保存连接名，手工连接会加密保存连接串。'
        }}
      </p>
      <el-form label-position="top" @submit.prevent>
        <div class="ds-form-grid">
          <el-form-item label="连接方式" class="ds-span-2">
            <el-radio-group v-model="form.isManual">
              <el-radio-button :value="true">手工连接</el-radio-button>
              <el-radio-button :value="false">自动同步连接</el-radio-button>
            </el-radio-group>
            <div class="ds-fctl-hint">{{ modeHint }}</div>
          </el-form-item>
          <el-form-item label="连接名" required :error="errors.name">
            <el-input
              v-model="form.name"
              :disabled="nameReadonly"
              placeholder="例如 crm-mysql"
              autocomplete="off"
              maxlength="50"
              @input="clearError('name')"
            />
            <div class="ds-fctl-hint">
              {{
                nameReadonly
                  ? '自动同步连接的连接名由配置中心维护，不能在这里修改。'
                  : 'DAL 使用的唯一名称，创建后不建议修改。'
              }}
            </div>
          </el-form-item>
          <el-form-item label="显示名" required :error="errors.displayName">
            <el-input
              v-model="form.displayName"
              placeholder="例如 客户中心"
              autocomplete="off"
              maxlength="100"
              @input="clearError('displayName')"
            />
          </el-form-item>
          <el-form-item label="数据库类型" required :error="errors.dbType">
            <el-select
              v-model="form.dbType"
              filterable
              allow-create
              default-first-option
              placeholder="选择或输入数据库类型"
              style="width: 100%"
              @change="clearError('dbType')"
            >
              <el-option v-for="type in dbTypeOptions" :key="type" :label="type" :value="type" />
            </el-select>
          </el-form-item>
          <el-form-item label="排序" :error="errors.sort">
            <el-input-number
              v-model="form.sort"
              :min="0"
              :step="1"
              :precision="0"
              controls-position="right"
              style="width: 100%"
            />
          </el-form-item>
          <el-form-item
            v-if="form.isManual"
            label="连接字符串"
            :required="!hasStoredSecret"
            class="ds-span-2"
            :error="errors.connectionString"
          >
            <el-input
              v-model="form.connectionString"
              type="password"
              autocomplete="new-password"
              :placeholder="
                editing
                  ? '留空表示不修改已保存的连接串'
                  : 'Server=...;Database=...;User Id=...;Password=...;'
              "
              @input="clearError('connectionString')"
            />
            <div class="ds-fctl-hint">
              {{
                hasStoredSecret
                  ? '已保存的连接串不会回显；只有填写新值时才覆盖。'
                  : '将使用服务端密钥加密保存；保存后任何接口都不会回显明文，也不建议在连接串中放置高权限账号。'
              }}
            </div>
          </el-form-item>
          <el-form-item label="启用状态" class="ds-span-2">
            <el-switch v-model="form.enable" active-text="启用" inactive-text="停用" />
          </el-form-item>
          <el-form-item label="说明" class="ds-span-2" :error="errors.description">
            <el-input
              v-model="form.description"
              type="textarea"
              :rows="2"
              maxlength="500"
              placeholder="这个连接用于哪些数据"
              @input="clearError('description')"
            />
          </el-form-item>
        </div>
      </el-form>
      <el-alert v-if="submitError" type="error" :closable="false" show-icon :title="submitError" />
    </div>
    <template #footer>
      <el-button @click="visible = false">取消</el-button>
      <el-button type="primary" :loading="saving" @click="submit">{{
        editing ? '保存修改' : '保存连接'
      }}</el-button>
    </template>
  </el-dialog>
</template>

<style scoped>
.ds-conn-form {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.ds-form-tip {
  margin: 0;
  line-height: 1.6;
}

.ds-conn-form :deep(.el-form-item) {
  margin-bottom: 4px;
}

.ds-fctl-hint {
  margin-top: 4px;
  font-size: 12px;
  line-height: 1.5;
  color: var(--el-text-color-secondary);
}
</style>
