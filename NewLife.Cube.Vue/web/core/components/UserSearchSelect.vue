<script setup lang="ts">
/**
 * 远程用户模糊选择
 *
 * 用于日志等大基数关联字段（后端 `itemType=user`）：输入用户名/昵称/手机号，
 * 调 `/Cube/UserSearch?key=` 取前 20 条建议，提交用户编号。
 * 不预加载全量用户，避免用户表过大拖慢页面。
 */
import { onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { getServiceBaseUrl } from '@newlifex/cube';
import request from '../utils/request';
import { getConfig } from '../configure';

/** 用户搜索建议项 */
interface UserOption {
  value: number;
  label: string;
}

const props = withDefaults(
  defineProps<{
    modelValue?: number | string | null;
    placeholder?: string;
    disabled?: boolean;
  }>(),
  { modelValue: undefined, placeholder: '', disabled: false },
);

const emit = defineEmits<{
  'update:modelValue': [value: number | undefined];
}>();

const { t } = useI18n();

const loading = ref(false);
const options = ref<UserOption[]>([]);
let timer: ReturnType<typeof setTimeout> | null = null;
let seq = 0;

/** 当前值归一为数字编号 */
function currentValue(): number | undefined {
  const value = Number(props.modelValue);
  return Number.isFinite(value) && value > 0 ? value : undefined;
}

/** 用户行 → 下拉选项；名称优先昵称，附带代码便于区分同名 */
function toOption(row: Record<string, unknown>): UserOption | null {
  const id = Number(row.id ?? row.Id ?? 0);
  if (!id) return null;
  const name = String(row.displayName ?? row.DisplayName ?? row.name ?? row.Name ?? row.code ?? row.Code ?? '');
  const code = String(row.code ?? row.Code ?? '');
  const label = name && code && name !== code ? `${name}（${code}）` : name || code || `#${id}`;
  return { value: id, label };
}

async function load(keyword: string): Promise<void> {
  const current = ++seq;
  loading.value = true;
  try {
    const baseURL = getServiceBaseUrl(getConfig().request.baseUrl);
    const res = (await request.get('/Cube/UserSearch', {
      params: { key: keyword || undefined },
      baseURL,
    })) as unknown as { data?: Array<Record<string, unknown>> };
    if (current !== seq) return;

    const list = (res?.data ?? []).map(toOption).filter((item): item is UserOption => item != null);
    // 搜索结果可能不含当前选中用户，保留原选项避免回显变成编号
    const selected = options.value.find((item) => item.value === currentValue());
    if (selected && !list.some((item) => item.value === selected.value)) list.unshift(selected);
    options.value = list;
  } catch {
    if (current === seq) options.value = [];
  } finally {
    if (current === seq) loading.value = false;
  }
}

/** 输入防抖，避免每个字符都打后端 */
function onSearch(keyword: string): void {
  if (timer) clearTimeout(timer);
  timer = setTimeout(() => void load((keyword ?? '').trim()), 300);
}

function onChange(value: unknown): void {
  const id = Number(value);
  emit('update:modelValue', Number.isFinite(id) && id > 0 ? id : undefined);
}

watch(
  () => props.modelValue,
  (value, oldValue) => {
    // 外部回填（如 URL userId）但当前选项没有该用户时，补一个编号占位选项
    const id = Number(value);
    if (!Number.isFinite(id) || id <= 0) return;
    if (options.value.some((item) => item.value === id)) return;
    options.value = [{ value: id, label: `#${id}` }, ...options.value];
    if (oldValue === undefined || oldValue === null) void load('');
  },
);

onMounted(() => void load(''));

onBeforeUnmount(() => {
  if (timer) clearTimeout(timer);
});
</script>

<template>
  <el-select
    class="user-search-select"
    :model-value="currentValue()"
    :placeholder="placeholder || t('search.userHint')"
    :loading="loading"
    :disabled="disabled"
    filterable
    remote
    clearable
    remote-show-suffix
    :remote-method="onSearch"
    @update:model-value="onChange"
    @visible-change="(visible: boolean) => visible && options.length === 0 && load('')"
  >
    <el-option v-for="item in options" :key="item.value" :value="item.value" :label="item.label" />
  </el-select>
</template>

<style scoped>
.user-search-select {
  width: 100%;
}
</style>
