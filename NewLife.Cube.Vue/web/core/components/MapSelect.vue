<script setup lang="ts">
/**
 * 关联表远程选择（对齐 MVC 的 `_SelectUser` / `_SelectDepartment`）
 *
 * 编辑字段带 `mapField` + `mapProvider` 时，提交的是关联键而不是显示名；
 * 关联表很大（用户、租户）时后端不下发 `dataSource`，这里按关键字远程检索，避免预加载全量选项。
 *
 * 数据来源：
 * - `users`：`/Cube/UserSearch?key=`，按用户名/昵称/手机号模糊匹配；
 * - 其它实体：`GET /api/{entity}?q=` 取前 20 条，显示字段取 `mapProvider.display`。
 */
import { onMounted, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import request from '../utils/request';

/** 关联表信息（后端 `/meta` 的 `mapProvider`） */
export interface MapProviderMeta {
  /** 实体名，如 User / Tenant / Department */
  entity?: string;
  /** 关联键字段名 */
  key?: string;
  /** 关联表主显示字段名 */
  display?: string;
  /** 关联表名，用于兜底接口地址 */
  table?: string;
}

const props = withDefaults(
  defineProps<{
    modelValue?: number | string | null;
    provider: MapProviderMeta;
    placeholder?: string;
    disabled?: boolean;
    clearable?: boolean;
  }>(),
  { modelValue: undefined, placeholder: '', disabled: false, clearable: true },
);

const emit = defineEmits<{
  'update:modelValue': [value: number | string | undefined];
}>();

const { t } = useI18n();

interface Option {
  value: number | string;
  label: string;
}

const options = ref<Option[]>([]);
const loading = ref(false);
let timer: ReturnType<typeof setTimeout> | null = null;
let seq = 0;

/** 用户走专用模糊检索接口，其余实体按标准列表接口按关键字查询 */
const isUser = () => (props.provider?.entity ?? '').toLowerCase() === 'user';

/** 关联表列表接口地址：用户实体在 Admin 区域，其余按实体名推导 */
function apiPath(): string {
  const entity = props.provider?.entity || '';
  return `/Admin/${entity}`;
}

/** 把后端列表项映射为下拉选项；显示字段缺失时退回主键 */
function toOption(row: Record<string, unknown>): Option | null {
  const keyName = props.provider?.key || 'Id';
  const raw = row[keyName] ?? row[keyName.toLowerCase()] ?? row.id ?? row.Id;
  if (raw === undefined || raw === null || raw === '') return null;

  const displayName = props.provider?.display || 'Name';
  const label =
    (row[displayName] as string) ||
    (row[displayName.toLowerCase()] as string) ||
    (row.displayName as string) ||
    (row.name as string) ||
    String(raw);

  return { value: raw as number | string, label: String(label) };
}

/** 按关键字检索候选，保留当前选中项避免回显变成编号 */
async function load(keyword: string): Promise<void> {
  const current = ++seq;
  loading.value = true;
  try {
    const res = (await request({
      url: isUser() ? '/Cube/UserSearch' : apiPath(),
      method: 'get',
      params: isUser() ? { key: keyword || undefined } : { q: keyword || undefined, pageSize: 20 },
    })) as { data?: Record<string, unknown>[] } | undefined;

    if (current !== seq) return;
    const rows = Array.isArray(res?.data) ? res.data : [];
    const list = rows.map(toOption).filter((item): item is Option => item != null);

    const selected = options.value.find((item) => String(item.value) === String(props.modelValue));
    if (selected && !list.some((item) => String(item.value) === String(selected.value))) list.unshift(selected);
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
  if (value === undefined || value === null || value === '') {
    emit('update:modelValue', undefined);
    return;
  }
  // 整型关联键以数字提交，避免后端反序列化失败
  const num = Number(value);
  emit('update:modelValue', Number.isFinite(num) && String(value).trim() !== '' ? num : (value as string));
}

onMounted(() => void load(''));

// 外部换了实体（同一组件复用于不同字段）时重新拉取候选
watch(
  () => props.provider?.entity,
  () => {
    options.value = [];
    void load('');
  },
);
</script>

<template>
  <el-select
    :model-value="modelValue ?? undefined"
    filterable
    remote
    :remote-method="onSearch"
    :loading="loading"
    :disabled="disabled"
    :clearable="clearable"
    :placeholder="placeholder || t('common.select')"
    @update:model-value="onChange"
    @visible-change="(visible: boolean) => visible && onSearch('')"
  >
    <el-option v-for="item in options" :key="item.value" :label="item.label" :value="item.value" />
  </el-select>
</template>
