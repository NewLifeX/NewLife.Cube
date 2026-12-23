<template>
  <el-dialog
    :model-value="dialogVisible"
    @update:model-value="$emit('update:dialogVisible', $event)"
    :title="t('lov.selectTitle', { name: lovMeta?.name || lovCode })"
    :width="width || '680px'"
    top="5vh"
    append-to-body
    :close-on-click-modal="false"
  >
    <!-- 搜索栏 -->
    <div v-if="searchFields.length > 0" class="lst-search-bar">
      <template v-for="field in searchFields" :key="field.field">
        <el-input
          v-if="field.componentType === 'input'"
          v-model="searchParams[field.field]"
          :placeholder="field.title"
          :size="size"
          clearable
          style="width: 160px"
        />
        <LovSelect
          v-else-if="
            (field.componentType === 'select' || field.componentType === 'lov') && field.refLovCode
          "
          :code="field.refLovCode"
          v-model="searchParams[field.field]"
          :placeholder="field.title"
          :size="size"
          clearable
        />
        <el-select
          v-else-if="field.componentType === 'select'"
          v-model="searchParams[field.field]"
          :placeholder="field.title"
          :size="size"
          clearable
          style="width: 160px"
        >
          <el-option label="-" value="" />
        </el-select>
        <el-date-picker
          v-else-if="field.componentType === 'datepicker'"
          v-model="searchParams[field.field]"
          :placeholder="field.title"
          :size="size"
          style="width: 160px"
        />
      </template>
      <el-button type="primary" :size="size" @click="searchData">{{ t('button.search') }}</el-button>
      <el-button :size="size" @click="resetSearch">{{ t('button.reset') }}</el-button>
    </div>

    <!-- 数据表格 -->
    <el-table
      ref="tableRef"
      :data="tableData"
      v-loading="tableLoading"
      stripe
      :row-key="getRowKey"
      :highlight-current-row="!multiple"
      :row-class-name="rowClassName"
      :height="height"
      :size="size"
      style="width: 100%"
      @row-click="selectRow"
      @select="updatePageSelection"
      @select-all="updatePageSelection"
    >
      <!-- 左侧勾选列：多选=复选框，单选=单选框，一眼区分交互模式 -->
      <el-table-column v-if="multiple" type="selection" width="48" />
      <el-table-column v-else key="radio" width="48" align="center" label="">
        <template #default="{ row }">
          <el-radio v-model="currentValue" :value="getRowValue(row)" @change="onRadioSelect(row)">
            <span />
          </el-radio>
        </template>
      </el-table-column>

      <el-table-column
        v-for="col in tableColumns"
        :key="col.field"
        :prop="col.field"
        :label="col.title"
        :min-width="col.width || 120"
        :align="col.align || 'left'"
      >
        <template #default="{ row }">
          {{ getTranslatedText(row, col) }}
        </template>
      </el-table-column>
    </el-table>

    <!-- 分页 -->
    <div v-if="listConfig?.pageable" class="lst-pagination">
      <el-pagination
        v-model:current-page="currentPage"
        v-model:page-size="pageSize"
        :total="total"
        :page-sizes="[10, 20, 50, 100]"
        :size="size"
        layout="total, sizes, prev, pager, next, jumper"
        @current-change="fetchListData"
        @size-change="
          (s: number) => {
            pageSize = s;
            fetchListData();
          }
        "
      />
    </div>

    <template #footer>
      <div class="lst-footer">
        <span class="lst-selected-count">{{ t('lov.selectedCount', { count: selectedCountText }) }}</span>
        <span class="lst-footer-buttons">
          <el-button :size="size" @click="$emit('update:dialogVisible', false)">{{ t('button.cancel') }}</el-button>
          <el-button v-if="multiple" type="primary" :size="size" @click="confirmMulti">{{ t('button.confirm') }}</el-button>
        </span>
      </div>
    </template>
  </el-dialog>
</template>

<script setup lang="ts">
// 显式声明组件名，确保 Vue DevTools 显示为 LovSelectTable（不依赖目录/文件名推断）
defineOptions({ name: 'LovSelectTable' });
import { ref, watch, computed, nextTick, defineAsyncComponent } from 'vue';
import { useI18n } from 'vue-i18n';
import { mergePageSelection } from './lovSelectTable.logic';
// 用异步组件打破与 LovSelect 的循环依赖：LovSelect 静态 import 本组件用于 LIST 弹窗，
// 本组件又需要 LovSelect 作为嵌套 lov 搜索控件。若双方都静态 import，会形成循环依赖，
// 导致 Vite eager glob 在收集 story 时漏掉「先加载一方」的 stories 导出，使 LovSelect 的 CT story 无法注册。
const LovSelect = defineAsyncComponent(() => import('../LovSelect/index.vue'));
import {
  fetchLovListData,
  fetchLovListDataDirect,
  shouldDirectRequest,
} from '@newlifex/cube-vue/core/utils/lov-api';
import {
  resolveColumnLabels,
  getColumnLabel,
  registerRows,
} from '@newlifex/cube-vue/core/components/LovSelect/lovStore';
import { getValueByKey } from '@newlifex/cube-vue/core/utils/url';
import type {
  LovEnumOption,
  LovListConfig,
  LovListDataRequest,
  LovListDataResponse,
  LovListMeta,
  LovSearchField,
  LovTableColumn,
} from '@newlifex/cube-vue/core/types/lov';

const props = withDefaults(defineProps<{
  dialogVisible: boolean;
  lovCode: string;
  lovMeta: LovListMeta | null;
  inlineEnums: Record<string, LovEnumOption[]>;
  translateCache: Map<string, string>;
  /** 是否多选（multipleSelect 场景），确定后 emit string[] */
  multiple?: boolean;
  /** 当前已选值（单选为单个值，多选为逗号分隔字符串或 string[]/number[]），弹窗打开时用于回显已选 */
  modelValue?: string | number | Array<string | number> | undefined;
  /** 每页条数，默认 10 */
  pageSize?: number;
  /** 弹窗宽度，默认 680px */
  width?: string | number;
  /** 表格高度（固定表头 + 内容滚动），不设置则随内容自适应 */
  height?: string | number;
  /** 弹窗内控件尺寸（搜索栏/表格/分页/按钮），默认 default */
  size?: 'large' | 'default' | 'small';
  /** 测试/演示注入的数据源，未传时走正常 request。 */
  fetchListData?: (
    config: LovListConfig,
    request: LovListDataRequest,
  ) => Promise<LovListDataResponse>;
}>(), {
  size: 'default',
});

const emit = defineEmits<{
  (e: 'update:dialogVisible', value: boolean): void;
  (e: 'select', row: Record<string, unknown>): void;
  (e: 'confirm', values: string[]): void;
}>();

const { t } = useI18n();

/** el-table 实例引用（用于回显多选勾选状态） */
const tableRef = ref<unknown>(null);

/** 多选模式下的跨页已选值，供勾选回显、统计和确认提交使用。 */
const selectedValues = ref<string[]>([]);

/** 单选模式下已选值（用于弹窗打开时高亮已选行） */
const currentValue = ref<string | number | undefined>('');

/** 将已存储值归一为 string[]（多选逗号分隔字符串 / 数组 / 单选单值） */
function toValueArray(val?: string | number | Array<string | number> | null): string[] {
  if (val == null) return [];
  if (Array.isArray(val)) return val.map(String);
  if (typeof val === 'number') return [String(val)];
  return String(val)
    .split(',')
    .map((s) => s.trim())
    .filter((s) => s !== '');
}

// ── 从 meta 中读取配置 ──
const listConfig = props.lovMeta?.listConfig || null;
const searchFields = ref<LovSearchField[]>(props.lovMeta?.searchFields || []);
const tableColumns = ref<LovTableColumn[]>(props.lovMeta?.tableColumns || []);

// ── 状态 ──
const tableLoading = ref(false);
const searchParams = ref<Record<string, string | number | undefined>>({});
const tableData = ref<Record<string, unknown>[]>([]);
const currentPage = ref(1);
// 每页条数：由父组件 pageSize 参数控制，未设置时默认 10
const pageSize = ref(props.pageSize ?? 10);
const total = ref(0);

/** 弹窗底部「已选统计」文本（右下角展示） */
const selectedCountText = computed(() => {
  const count = props.multiple
    ? selectedValues.value.length
    : currentValue.value != null && String(currentValue.value) !== ''
      ? 1
      : 0;
  return t('lov.itemCount', { count });
});

/** 行唯一键（统一数字和字符串的值用于跨页匹配） */
function getRowKey(row: Record<string, unknown>): string {
  return String(getValueByKey(row, props.lovMeta?.valueField || 'id') ?? '');
}

/** 取行的值字段（单选 radio 的 value） */
function getRowValue(row: Record<string, unknown>): string | number {
  return getValueByKey(row, props.lovMeta?.valueField || 'id') as string | number;
}

// ── 当 meta 变化时刷新配置 ──
watch(
  () => props.lovMeta,
  (meta) => {
    if (!meta) return;
    searchFields.value = meta.searchFields || [];
    tableColumns.value = meta.tableColumns || [];
  },
);

// ── 弹窗打开时首次加载数据，并回显已选值 ──
watch(
  () => props.dialogVisible,
  (visible) => {
    if (visible) {
      searchParams.value = {};
      if (props.multiple) {
        // 多选：从已存储值恢复选中集合（支持逗号分隔字符串或 string[]）
        selectedValues.value = toValueArray(props.modelValue);
        currentValue.value = undefined;
      } else {
        // 单选：记录已选值用于高亮当前行
        selectedValues.value = [];
        currentValue.value = props.modelValue as string | number | undefined;
      }
      currentPage.value = 1;
      fetchListData();
    }
  },
);

function searchData() {
  currentPage.value = 1;
  fetchListData();
}

function resetSearch() {
  searchParams.value = {};
  currentPage.value = 1;
  fetchListData();
}

async function fetchListData() {
  tableLoading.value = true;
  try {
    const listConfig = props.lovMeta?.listConfig || null;

    // 请求方式决策：requestUrl 以 / 开头（同源同应用）→ 强制前端直连；否则按 proxyRequest 决定
    const direct = shouldDirectRequest(listConfig);

    let result: { data: Record<string, unknown>[]; total: number; selectedRows?: Record<string, unknown>[] };
    if (props.fetchListData) {
      result = await props.fetchListData(listConfig!, {
        lovCode: props.lovCode,
        params: searchParams.value,
        pageNum: currentPage.value,
        pageSize: pageSize.value,
        selectedValues: selectedValues.value,
      });
    } else if (direct) {
      // 前端直连数据源（不经后端代理）
      result = await fetchLovListDataDirect(listConfig!, {
        lovCode: props.lovCode,
        params: searchParams.value,
        pageNum: currentPage.value,
        pageSize: pageSize.value,
        selectedValues: selectedValues.value,
      });
    } else {
      // 后端 /Admin/Lov/ListData 代理转发
      result = await fetchLovListData({
        lovCode: props.lovCode,
        params: searchParams.value,
        pageNum: currentPage.value,
        pageSize: pageSize.value,
        selectedValues: selectedValues.value,
      });
    }
    tableData.value = result.data || [];
    total.value = result.total || 0;

    // 把当前 lovCode 自身的行登记进 labelCache（回显已选 textField 的天然翻译表，见 lovStore 设计文档第 2 条）。
    // 单选已在 onTableSelect→registerSelectedRow 登记当前行；此处补全「整页行」映射，
    // 使多选确认 / 跨页回显也能命中文本而非回退数字 id。
    registerRows(props.lovCode, tableData.value);
    registerRows(props.lovCode, result.selectedRows || []);

    // 翻页或搜索后，根据跨页已选值勾选当前结果。
    if (props.multiple) {
      await nextTick();
      restoreSelection();
    }

    // 批量翻译列表列中被引用的值集列（统一由 lovStore 本地映射，不再走 BatchLabel 端点）
    if (tableColumns.value.length > 0) {
      // 先把当前页行数据登记到 lovStore（后续列翻译 / 回显直接读缓存）
      for (const col of tableColumns.value) {
        if (!col.refLovCode) continue;
        registerRows(col.refLovCode, tableData.value);
      }
      // 异步兜底：对缺失翻译的列触发 lovStore 拉取 listData
      const tasks: Promise<void>[] = [];
      for (const col of tableColumns.value) {
        const lovCode = col.refLovCode;
        if (!lovCode) continue;
        const uncached = tableData.value
          .map((r) => getValueByKey(r, col.field))
          .filter((v) => v != null && v !== '' && getColumnLabel(lovCode, String(v)) === String(v))
          .map(String);
        if (uncached.length === 0) continue;
        tasks.push(
          (async () => {
            for (const v of uncached) {
              const label = await resolveColumnLabels(lovCode, v);
              props.translateCache.set(`${lovCode}:${v}`, label);
            }
          })(),
        );
      }
      await Promise.all(tasks);
    }
  } catch (err) {
    console.error('LovSelectTable: failed to load list data', err);
  } finally {
    tableLoading.value = false;
  }
}

function getTranslatedText(row: Record<string, unknown>, col: LovTableColumn): string {
  const value = getValueByKey(row, col.field);
  if (!col.refLovCode) return String(value ?? '-');

  if (value == null) return '-';

  const cacheKey = `${col.refLovCode}:${value}`;

  // 优先查本地 translateCache（含 lovStore 已同步的翻译）
  const cached = props.translateCache.get(cacheKey);
  if (cached) return cached;

  // 查 lovStore 缓存（ENUM options / LIST listData 本地映射）
  const storeLabel = getColumnLabel(col.refLovCode, String(value));
  if (storeLabel !== String(value)) {
    props.translateCache.set(cacheKey, storeLabel);
    return storeLabel;
  }

  // 兜底：inlineEnums
  if (props.inlineEnums[col.refLovCode]) {
    const map = new Map(props.inlineEnums[col.refLovCode].map((e) => [String(e.value), e.label]));
    return map.get(String(value)) ?? String(value);
  }

  return String(value);
}

function selectRow(row: Record<string, unknown>) {
  if (props.multiple) return; // 多选走左侧勾选框，行点击不再直接切换
  emit('select', row);
}

/** 单选：点击左侧单选框即选中并关闭弹窗 */
function onRadioSelect(row: Record<string, unknown>) {
  if (props.multiple) return;
  emit('select', row);
}

/** 用户勾选单行或操作表头全选时，只更新当前页的选择。 */
function updatePageSelection(rows: Record<string, unknown>[]) {
  selectedValues.value = mergePageSelection(
    selectedValues.value,
    tableData.value.map(getRowKey),
    rows.map(getRowKey),
  );
}

/** 多选回显：toggleRowSelection 触发 selection-change，而这里仅监听用户的 select/select-all。 */
function restoreSelection() {
  if (!props.multiple || !tableRef.value) return;
  const selected = new Set(selectedValues.value);
  const elTable = tableRef.value as {
    toggleRowSelection?: (row: unknown, selected?: boolean) => void;
  };
  const toggle = elTable.toggleRowSelection;
  if (typeof toggle !== 'function') return;
  for (const row of tableData.value) {
    toggle(row, selected.has(getRowKey(row)));
  }
}

/** 确认多选结果 */
function confirmMulti() {
  emit('confirm', [...selectedValues.value]);
}

/** 行高亮：多选高亮已勾选行；单选高亮已选行（回显） */
function rowClassName(row: { row: Record<string, unknown> }): string {
  const val = getRowKey(row.row);
  if (props.multiple) {
    return selectedValues.value.includes(val) ? 'lst-row--selected' : '';
  }
  return currentValue.value != null &&
    String(currentValue.value) !== '' &&
    val === String(currentValue.value)
    ? 'lst-row--selected'
    : '';
}
</script>

<style scoped>
.lst-search-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 16px;
  align-items: center;
}
/* 间距只走 flex gap：清掉 EP 相邻按钮默认 margin-left，避免输入框→搜索→重置间隙一宽一窄 */
.lst-search-bar :deep(.el-button) {
  margin-left: 0;
}
.lst-pagination {
  display: flex;
  justify-content: flex-end;
  margin-top: 16px;
}
.lst-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  width: 100%;
}
.lst-selected-count {
  color: var(--el-text-color-secondary);
  font-size: 12px;
}
.lst-footer-buttons {
  display: flex;
  gap: 8px;
}
.lst-footer-buttons :deep(.el-button) {
  margin-left: 0;
}

:deep(.lst-row--selected) {
  background: var(--el-color-primary-light-9) !important;
}
</style>
