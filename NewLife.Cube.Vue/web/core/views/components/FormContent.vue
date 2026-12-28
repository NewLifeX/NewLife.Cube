<script setup lang="ts">
/**
 * 表单内容渲染组件（字段 → 控件 唯一分发点）
 *
 * 入参 `fields` 为后端下发的 `FieldMeta[]`，内部统一调用
 * `web/core/utils/fieldControl.ts` 的 `resolveControl` 解析控件类型，
 * 不再维护本地 TYPE_TO_*_TYPE 映射。
 *
 * v-model 绑定整个表单对象；任一控件变更时聚合 emit 整个对象（沿用既有行为）。
 */
import { computed, defineAsyncComponent, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import { QuestionFilled } from '@element-plus/icons-vue';
import type { FieldMeta, ControlType } from '../../types/field';
import {
  areaLevel,
  enumOptionValue,
  formFieldValue,
  isFormFieldVisible,
  isFullWidthControl,
  isMoneyItemType,
  isNumericMapKey,
  isPercentItemType,
  isRequiredField,
  mapValueKey,
  resolveControl,
  resolveMapSelectValue,
  resolveNumberPrecision,
  resolveNumberStep,
} from '../../utils/fieldControl';
import { resolveFieldRenderer } from '../../engine/fieldRenderers';
import { resolveAssetUrl, resolveKey } from '../../utils/url';
import { sanitizeHtml } from '../../utils/sanitize';
import { formatReadonlyField, type ReadonlyFieldView } from '../../utils/formReadonly';
import { getSelectedLabel, resolveColumnLabels } from '../../components/LovSelect/lovStore';
import { parseJsonText } from '@newlifex/cube';
import LovSelect from '../../components/LovSelect/index.vue';
import AreaSelect from '../../components/AreaSelect/index.vue';
import TimeSpanInput from '../../components/TimeSpanInput/index.vue';
import Uploader from '../../components/Uploader.vue';
// 重型编辑器改为异步组件，仅在表单确有 json / 富文本字段时才按需加载，
// 避免把 @wangeditor / md-editor-v3 / vanilla-jsoneditor 全部打进主表单 chunk。
const JsonEditor = defineAsyncComponent(() => import('../../components/JsonEditor.vue'));
const RichEditor = defineAsyncComponent(() => import('../../components/RichEditor.vue'));
import ColorPicker from '../../components/ColorPicker.vue';
import IconSelector from '../../components/IconSelector.vue';
import CronEditor from '../../components/CronEditor.vue';
import UserSearchSelect from '../../components/UserSearchSelect.vue';

interface Props {
  title?: string;
  fields?: FieldMeta[];
  modelValue?: Record<string, unknown>;
  /** 接口前缀（动态类型，由路由计算得，如 /Device/DeviceProfile），透传给 Uploader 推导上传地址 */
  apiPrefix?: string;
  /** 栅格列数，默认 2。在弹窗/抽屉中可根据字段数量动态调整 */
  columns?: number;
  /** 是否禁用所有表单控件（查看详情模式只读） */
  disabled?: boolean;
  /** 只读资料模式：用语义化描述网格展示值，不创建任何输入、选择或上传控件 */
  readonly?: boolean;
  /** 分组方式：auto=有多个分类时按分类分区，category=强制按分类，none=平铺，函数=自定义分组 */
  groupBy?: 'auto' | 'category' | 'none' | ((field: FieldMeta) => string);
  /** 分组呈现：tabs=分类 Tab（默认），sections=标题分区 */
  groupDisplay?: 'tabs' | 'sections';
  /** 字段说明呈现：tooltip=Label 旁问号提示（默认），help=控件下方浅色说明，placeholder=沿用输入框占位，none=不展示 */
  descriptionMode?: 'tooltip' | 'help' | 'placeholder' | 'none';
  /** 嵌在抽屉/弹窗的白色表面内时去掉外层卡片边框、阴影和内边距 */
  embedded?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  title: undefined,
  fields: () => [],
  modelValue: () => ({}),
  apiPrefix: '',
  columns: 2,
  groupBy: 'auto',
  groupDisplay: 'tabs',
  descriptionMode: 'tooltip',
  embedded: false,
  disabled: false,
  readonly: false,
});

const { t } = useI18n();

/** 未指定标题时的默认表单标题 */
const titleText = computed(() => props.title || t('form.basicInfo'));

/** 无分类字段的兜底分组名（sections 模式） */
const defaultGroup = computed(() => t('form.otherGroup'));

/** 无分类字段的 Tab 文案（tabs 模式，对齐 MVC 的「默认选项」） */
const defaultTabGroup = computed(() => t('form.defaultGroup'));

/** 空分类在 el-tabs 内部的占位 name，避免空字符串被当作未设置 */
const DEFAULT_GROUP_KEY = '__default_group__';

const useTabs = computed(() => props.groupDisplay === 'tabs');

const activeGroupKey = ref('');

/** preset 行级显隐：hidden 与 visibleWhen 共同决定字段是否出现在当前模型下 */
const visibleFields = computed(() =>
  props.fields.filter((field) => isFormFieldVisible(field, props.modelValue ?? {})),
);

/** 头像类图片字段提到表单顶部卡片，字段名仍取 /meta */
function isAvatarField(field: FieldMeta): boolean {
  const name = field.name.toLowerCase();
  return (name === 'avatar' || name === 'avatarimage') && resolveControl(field) === 'image';
}

const avatarField = computed(() => visibleFields.value.find(isAvatarField) ?? null);

/** 按 Category 分组；没有分类时保持一个默认分组，模板结构不变 */
const groups = computed(() => {
  const fields = visibleFields.value.filter((field) => !isAvatarField(field));
  const hasCategory = fields.some((f) => !!f.category?.trim());
  if (props.groupBy === 'none' || (props.groupBy === 'auto' && !hasCategory)) {
    return fields.length ? [{ key: '', title: '', fields }] : [];
  }

  const map = new Map<string, typeof fields>();
  for (const field of fields) {
    const key =
      (typeof props.groupBy === 'function' ? props.groupBy(field) : field.category)?.trim() || '';
    const list = map.get(key) ?? [];
    list.push(field);
    map.set(key, list);
  }
  // 未分类字段归入默认组并置首，其余分组保持首次出现顺序
  const entries = [...map.entries()].sort(([a], [b]) => (a ? 1 : 0) - (b ? 1 : 0));
  return entries
    .map(([key, groupFields]) => ({
      key,
      // 分区模式沿用「其他」，Tab 模式在 groupTabTitle 里换成「默认选项」
      title: key || defaultGroup.value,
      fields: groupFields,
    }))
    .filter((group) => group.fields.length);
});

/** 空分类分组的 Tab name（不能为空字符串） */
const tabNameOf = (group: { key: string }) => group.key || DEFAULT_GROUP_KEY;

/** Tab 文案：对齐 MVC 规则，空分类用「默认选项」，短分类名补「选项」 */
function groupTabTitle(group: { key: string }): string {
  const name = group.key.trim();
  if (!name) return defaultTabGroup.value;
  return name.length < 4 ? t('form.groupTabShort', { name }) : name;
}

/** 当前激活分组；找不到时回退第一组 */
const activeGroup = computed(
  () => groups.value.find((group) => tabNameOf(group) === activeGroupKey.value) ?? groups.value[0],
);

/** 实际渲染的分组：Tab 模式只渲染当前分类，分区模式渲染全部分组 */
const displayGroups = computed(() =>
  useTabs.value ? (activeGroup.value ? [activeGroup.value] : []) : groups.value,
);

// 字段异步加载或显隐变化后，保证激活 Tab 始终有效
watch(
  () => groups.value.map(tabNameOf),
  (keys) => {
    if (!keys.includes(activeGroupKey.value)) activeGroupKey.value = keys[0] ?? '';
  },
  { immediate: true },
);

/** 字段说明：tooltip 模式展示在 Label 旁，placeholder/none 模式不展示 */
function descriptionOf(field: FieldMeta): string {
  return props.descriptionMode === 'tooltip' ? (field.description ?? '').trim() : '';
}

/** 字段说明：help 模式展示在控件下方（设计稿表单的说明位置） */
function helpTextOf(field: FieldMeta): string {
  return props.descriptionMode === 'help' ? (field.description ?? '').trim() : '';
}

/** 输入框占位：placeholder 模式沿用旧行为（描述优先），其余模式使用通用提示 */
function hintOf(field: FieldMeta, key: string): string {
  return props.descriptionMode === 'placeholder' ? field.description || t(key) : t(key);
}

const emit = defineEmits<{
  'update:modelValue': [val: Record<string, unknown>];
}>();

/** 每个字段解析出的控件类型 */
function controlOf(field: FieldMeta): ControlType {
  return resolveControl(field);
}

/** 后端下发 view 名时优先交给已注册的字段渲染器，未注册则回退内置控件 */
const fieldRendererOf = (field: FieldMeta) => resolveFieldRenderer(field);

/** 纯日期字段（ItemType=date）只选日期，不带时分秒 */
function isDateOnly(field: FieldMeta): boolean {
  return (field.itemType ?? '').trim().toLowerCase() === 'date';
}

/** 数值控件的单位提示 */
function numberPrefix(field: FieldMeta): string {
  return isMoneyItemType(field.itemType) ? '¥' : '';
}

function numberSuffix(field: FieldMeta): string {
  return isPercentItemType(field.itemType) ? '%' : '';
}

/**
 * 计算当前模型下的必填状态，供星号和校验共用。
 * preset 的 requiredWhen 优先于静态必填判定，开关和映射字段的默认例外也由公共方法处理。
 * @param field 字段元数据
 * @returns 是否必填
 */
function isRequired(field: FieldMeta): boolean {
  return isRequiredField(field, props.modelValue ?? {});
}

/** 当前分组是否存在必填字段：有才展示「* 为必填字段」提示 */
function groupHasRequired(group: { fields: FieldMeta[] }): boolean {
  return !props.disabled && !props.readonly && group.fields.some((field) => isRequired(field));
}

/**
 * 取值时按字段名在模型中解析实际键（共用 utils/url 的 resolveKey）。
 * 后端字段元数据 name 为 PascalCase（如 Name/AISwitch），而行数据为 camelCase
 * （如 name/aiSwitch），直接按字段名精确取值会取不到 → 编辑弹窗回填为空。
 */
function getValue(key: string): unknown {
  const model = props.modelValue;
  return model ? model[resolveKey(model, key)] : undefined;
}

/** 字段级校验错误：字段名 → 提示文案 */
const errors = ref<Record<string, string>>({});

/** JSON 控件实时上报的语法错误：字段名 → 错误消息 */
const jsonErrors = ref<Record<string, string>>({});

/** JSON 编辑器校验状态变化 */
function onJsonInvalid(name: string, message: string | null) {
  const next = { ...jsonErrors.value };
  if (message) next[name] = message;
  else delete next[name];
  jsonErrors.value = next;
}

/** 判断值是否为空（null/undefined/空白字符串/空数组） */
function isEmptyValue(value: unknown): boolean {
  if (value === null || value === undefined) return true;
  if (typeof value === 'string') return value.trim() === '';
  if (Array.isArray(value)) return value.length === 0;
  return false;
}

/**
 * 校验必填字段
 *
 * 表单提交前由父组件通过 `defineExpose` 调用；返回 false 时父组件应中止提交。
 * 仅校验当前可见字段，禁用（详情）模式直接通过。
 * 映射控件按关联键及唯一回显值校验，保持与实际提交值一致。
 * Tab 分组下只渲染当前分组，其他页签的错误不可见；命中错误时自动切到
 * 首个错误字段所在页签，保证提示可见并引导用户回到出错处。
 *
 * @returns 是否全部通过
 */
function validate(): boolean {
  const next: Record<string, string> = {};
  if (!props.disabled && !props.readonly) {
    for (const field of visibleFields.value) {
      // JSON 字段：非空时必须可解析，非法内容阻止提交
      if (controlOf(field) === 'json') {
        const value = formFieldValue(field, getValue);
        if (!isEmptyValue(value)) {
          const result = parseJsonText(value);
          if (!result.ok) next[field.name] = `${t('setPageConfig.invalidJsonShort')}: ${result.message}`;
        }
      }
      if (!next[field.name] && jsonErrors.value[field.name]) {
        next[field.name] = `${t('setPageConfig.invalidJsonShort')}: ${jsonErrors.value[field.name]}`;
      }

      if (!isRequired(field)) continue;
      if (isEmptyValue(formFieldValue(field, getValue))) {
        next[field.name] = t('form.fieldRequired', { field: field.displayName || field.name });
      }
    }
  }
  errors.value = next;
  if (useTabs.value && Object.keys(next).length > 0) {
    const firstError = visibleFields.value.find((field) => next[field.name]);
    if (firstError) {
      const hit = groups.value.find((group) => group.fields.some((f) => f.name === firstError.name));
      if (hit) activeGroupKey.value = tabNameOf(hit);
    }
  }
  return Object.keys(next).length === 0;
}

/** 清除单个字段的错误提示（用户修改后立即消失） */
function clearError(name: string): void {
  if (!errors.value[name]) return;
  const next = { ...errors.value };
  delete next[name];
  errors.value = next;
}

defineExpose({ validate });

/** 模板内类型收窄：不在模板里写 `as A | B`（竖线会被 vue/no-deprecated-filter 误判为过滤器） */
function asScalar(val: unknown): string | number | undefined {
  return val as string | number | undefined;
}

/** 地区级联的取值类型收窄 */
function asAreaValue(val: unknown): number | string | null {
  return val as number | string | null;
}

function toNumber(val: unknown): number | undefined {
  if (val === null || val === undefined || val === '') return undefined;
  const n = Number(val);
  return Number.isNaN(n) ? undefined : n;
}

/** 回写使用模型实际存在的键（保持行数据 camelCase），避免同字段大小写双键共存 */
function updateField(key: string, value: unknown) {
  clearError(key);
  const model = props.modelValue ?? {};
  emit('update:modelValue', { ...model, [resolveKey(model, key)]: value });
}

/** 数值控件统一回写 number */
function updateNumber(key: string, value: number | undefined) {
  updateField(key, value === undefined ? '' : value);
}

/**
 * 多选值归一为 string[]，兼容以下来源：
 * - 数组（表单编辑中 LovSelect 直接回写的 string[]）
 * - 逗号分隔字符串（后端 String 列存储格式，如 "1,2"）
 * - JSON 字符串（如 '["1","2"]'）
 */
function toMultiArray(val: unknown): string[] {
  if (val == null) return [];
  if (Array.isArray(val)) return val.filter((x) => x != null).map(String);
  const s = String(val).trim();
  if (!s) return [];
  try {
    const parsed = JSON.parse(s);
    if (Array.isArray(parsed)) return parsed.filter((x: unknown) => x != null).map(String);
  } catch {
    /* 非 JSON，按逗号拆分 */
  }
  return s
    .split(',')
    .map((x) => x.trim())
    .filter((x) => x.length > 0);
}

/** 映射字段实际读写的模型键（RoleName → RoleId） */
function mapKeyOf(field: FieldMeta): string {
  return mapValueKey(field);
}

/** 头像卡的说明与字段名相同时只保留一条，避免出现“头像 / 头像”。 */
function avatarDescription(field: FieldMeta): string {
  const description = (field.description ?? '').trim();
  const label = (field.displayName || field.name).trim();
  return description && description !== label ? description : '';
}

/** 只读展示取值的字段键：映射 / 用户 / 值集可能把真实值放在关联键上。 */
function readonlyRawOf(field: FieldMeta): unknown {
  const control = controlOf(field);
  if (control === 'mapSelect') {
    const mapped = resolveMapSelectValue(field, getValue);
    if (mapped !== undefined && mapped !== null && mapped !== '') return mapped;
  }
  if (control === 'mapInput' || control === 'user' || control === 'lov' || control === 'lovMulti') {
    return getValue(mapKeyOf(field));
  }
  return getValue(field.name);
}

/** 值集远程标签缓存更新后递增，驱动只读网格重新读取标签；不参与提交。 */
const lovRevision = ref(0);

watch(
  [() => props.readonly, visibleFields, () => props.modelValue],
  ([isReadonly, fields]) => {
    if (!isReadonly) return;
    for (const field of fields) {
      const control = controlOf(field);
      if (!field.lovCode || (control !== 'lov' && control !== 'lovMulti')) continue;
      const raw = readonlyRawOf(field);
      if (isEmptyValue(raw)) continue;
      void resolveColumnLabels(field.lovCode, raw).then(() => {
        lovRevision.value += 1;
      });
    }
  },
  { immediate: true },
);

/** 分组保留字段顺序与全宽规则，值在渲染前已完成纯函数格式化。 */
const readonlyGroups = computed(() => {
  if (!props.readonly) return [];
  void lovRevision.value;
  return displayGroups.value.map((group) => ({
    ...group,
    items: group.fields.map((field) => ({
      field,
      full: isFullWidthControl(controlOf(field)),
      view: formatReadonlyField(field, readonlyRawOf(field), {
        lovLabel: (code, value) =>
          getSelectedLabel(code, typeof value === 'number' ? value : String(value ?? '')),
      }) as ReadonlyFieldView,
    })),
  }));
});

/**
 * 字典多选值归一：逗号串 / 数组 → 与选项同型的数组。
 * 后端 dataSource 的键是字符串，选项值经 enumOptionValue 转成数字；
 * 若模型值仍是字符串，el-select 会匹配不上，表现为「已保存的角色组显示为空」。
 */
function toMultiSelectValue(field: FieldMeta, val: unknown): Array<string | number> {
  const values = toMultiArray(val);
  const ds = field.dataSource ?? {};
  return values.map((v) => (v in ds ? enumOptionValue(v) : v));
}
</script>

<template>
  <div class="form-content" :class="{ 'form-content--plain': props.embedded }">
    <!-- 分类 Tab：替换「基本信息」卡片标题，单分类时整个头部隐藏 -->
    <div v-if="useTabs && groups.length > 1" class="fmc-header fmc-header--tabs">
      <el-tabs v-model="activeGroupKey" class="fmc-group-tabs">
        <el-tab-pane
          v-for="group in groups"
          :key="group.key"
          :name="tabNameOf(group)"
          :label="groupTabTitle(group)"
        />
      </el-tabs>
    </div>
    <!-- 分区模式保留原来的卡片标题 -->
    <div v-else-if="!useTabs" class="fmc-header">
      <h2 class="fmc-title">{{ titleText }}</h2>
    </div>
    <div class="fmc-body">
      <!-- 查看态：只渲染文字、状态、图片与附件链接，不挂载编辑控件。 -->
      <template v-if="props.readonly">
        <section v-if="avatarField" class="fmc-avatar-card fmc-avatar-card--readonly">
          <div class="fmc-avatar-preview" aria-hidden="true">
            <img
              v-if="String(getValue(avatarField.name) ?? '')"
              :src="resolveAssetUrl(String(getValue(avatarField.name) ?? ''))"
              alt=""
            />
            <span v-else>{{ Array.from(String(getValue('DisplayName') ?? getValue('Name') ?? '?'))[0] || '?' }}</span>
          </div>
          <div class="fmc-avatar-copy">
            <strong>{{ avatarField.displayName || avatarField.name }}</strong>
            <p v-if="avatarDescription(avatarField)">{{ avatarDescription(avatarField) }}</p>
          </div>
        </section>
        <section v-for="group in readonlyGroups" :key="group.key" class="fmc-group">
          <div v-if="group.title && (!useTabs || group.key)" class="fmc-group-head">
            <h3 class="fmc-group-title">{{ group.title }}</h3>
          </div>
          <dl
            class="fmc-readonly-grid"
            :style="{ gridTemplateColumns: `repeat(${props.columns}, minmax(0, 1fr))` }"
          >
            <div
              v-for="item in group.items"
              :key="item.field.name"
              class="fmc-readonly-field"
              :class="{ 'fmc-readonly-field--full': item.full }"
            >
              <dt class="fmc-readonly-label">{{ item.field.displayName || item.field.name }}</dt>
              <dd class="fmc-readonly-value" :class="{ 'fmc-readonly-value--empty': item.view.kind === 'empty' }">
                <template v-if="item.view.kind === 'empty'">—</template>
                <span
                  v-else-if="item.view.kind === 'boolean'"
                  class="fmc-readonly-flag"
                  :class="{ 'is-positive': item.view.bool }"
                >
                  {{ item.view.bool ? t('common.yes') : t('common.no') }}
                </span>
                <span v-else-if="item.view.kind === 'tags'" class="fmc-readonly-tags">
                  <span
                    v-for="(tag, index) in item.view.items || []"
                    :key="`${tag}-${index}`"
                    class="fmc-readonly-tag"
                  >
                    {{ tag }}
                  </span>
                </span>
                <el-image
                  v-else-if="item.view.kind === 'image'"
                  class="fmc-readonly-image"
                  :src="resolveAssetUrl(item.view.url)"
                  :preview-src-list="[resolveAssetUrl(item.view.url)]"
                  fit="cover"
                  preview-teleported
                  :alt="item.field.displayName || item.field.name"
                />
                <a
                  v-else-if="item.view.kind === 'file'"
                  class="fmc-readonly-file"
                  :href="resolveAssetUrl(item.view.url)"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  {{ item.view.text }}
                </a>
                <div
                  v-else-if="item.view.kind === 'html'"
                  class="fmc-readonly-rich"
                  v-html="sanitizeHtml(item.view.text || '')"
                ></div>
                <span v-else-if="item.view.kind === 'color'">
                  <i
                    class="fmc-readonly-swatch"
                    :style="{ backgroundColor: item.view.color }"
                    aria-hidden="true"
                  ></i>{{ item.view.text }}
                </span>
                <span v-else>{{ item.view.text }}</span>
              </dd>
            </div>
          </dl>
        </section>
      </template>

      <!-- 新增 / 编辑态：保留完整输入、校验与帮助说明。 -->
      <section v-if="!props.readonly && avatarField" class="fmc-avatar-card">
        <div class="fmc-avatar-preview" aria-hidden="true">
          <img
            v-if="String(getValue(avatarField.name) ?? '')"
            :src="resolveAssetUrl(String(getValue(avatarField.name) ?? ''))"
            :alt="avatarField.displayName || avatarField.name"
          />
          <span v-else>{{ Array.from(String(getValue('DisplayName') ?? getValue('Name') ?? '?'))[0] || '?' }}</span>
        </div>
        <div class="fmc-avatar-copy">
          <strong>{{ avatarField.displayName || avatarField.name }}</strong>
          <p v-if="avatarDescription(avatarField)">{{ avatarDescription(avatarField) }}</p>
          <Uploader
            kind="image"
            compact
            :api-prefix="apiPrefix"
            :disabled="props.disabled"
            :model-value="String(getValue(avatarField.name) ?? '')"
            @update:model-value="(v: string) => updateField(avatarField!.name, v)"
          />
        </div>
      </section>
      <template v-if="!props.readonly">
      <section v-for="group in displayGroups" :key="group.key" class="fmc-group">
        <div v-if="group.title && (!useTabs || group.key)" class="fmc-group-head">
          <h3 class="fmc-group-title">{{ group.title }}</h3>
          <span v-if="groupHasRequired(group)" class="fmc-group-note">
            * {{ t('form.requiredMark') }}
          </span>
        </div>
        <div class="fmc-grid" :style="{ gridTemplateColumns: `repeat(${props.columns}, 1fr)` }">
          <div
            v-for="field in group.fields"
            :key="field.name"
            class="fmc-field"
            :class="{ 'fmc-field--full': isFullWidthControl(controlOf(field)) }"
          >
          <label :for="`fmc-${field.name}`" class="fmc-label">
            {{ field.displayName || field.name }}
            <!-- 查看（禁用）模式下不展示必填星号：详情只读无填写语义 -->
            <span v-if="!props.disabled && isRequired(field)" class="fmc-required" aria-hidden="true">*</span>
            <!-- 字段说明：完整描述放 Tooltip，避免长文本挤占两列表单 -->
            <el-tooltip
              v-if="descriptionOf(field)"
              :content="descriptionOf(field)"
              placement="top"
              :show-after="200"
            >
              <el-icon class="fmc-help" :aria-label="descriptionOf(field)" tabindex="0">
                <QuestionFilled />
              </el-icon>
            </el-tooltip>
          </label>

          <!-- 字段级渲染器：后端声明 view，前端按名注册；未注册时回退内置控件 -->
          <component
            v-if="fieldRendererOf(field)"
            :is="fieldRendererOf(field)?.component"
            v-bind="fieldRendererOf(field)?.props"
            :field="field"
            :value="getValue(field.name)"
            :model="modelValue"
            :disabled="props.disabled"
            @update:value="(v: unknown) => updateField(field.name, v)"
          />

          <!-- 大文本 -->
          <el-input
            v-else-if="controlOf(field) === 'textarea'"
            :id="`fmc-${field.name}`"
            type="textarea"
            :rows="3"
            class="fmc-textarea"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderInput')"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 数值 -->
          <div v-else-if="controlOf(field) === 'inputNumber'" class="fmc-number">
            <span v-if="numberPrefix(field)" class="fmc-unit">{{ numberPrefix(field) }}</span>
            <el-input-number
              :id="`fmc-${field.name}`"
              class="fmc-input-number"
              :controls="true"
              :disabled="props.disabled"
              :precision="resolveNumberPrecision(field)"
              :step="resolveNumberStep(field)"
              :placeholder="hintOf(field, 'form.placeholderNumber')"
              :model-value="toNumber(getValue(field.name))"
              @update:model-value="(v: number | undefined) => updateNumber(field.name, v)"
            />
            <span v-if="numberSuffix(field)" class="fmc-unit">{{ numberSuffix(field) }}</span>
          </div>

          <!-- 时长（ItemType=TimeSpan）：时:分:秒 分栏输入，对外仍是原始存储值 -->
          <TimeSpanInput
            v-else-if="controlOf(field) === 'timeSpan'"
            :id="`fmc-${field.name}`"
            :disabled="props.disabled"
            :description="field.description"
            :model-value="toNumber(getValue(field.name))"
            @update:model-value="(v: number) => updateField(field.name, v)"
          />

          <!-- 枚举 / 字典下拉（后端下发 dataSource） -->
          <el-select
            v-else-if="controlOf(field) === 'select'"
            class="fmc-select"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderSelect')"
            :model-value="asScalar(getValue(field.name))"
            @update:model-value="(v: string | number) => updateField(field.name, v)"
          >
            <el-option
              v-for="(label, key) in field.dataSource || {}"
              :key="key"
              :label="label"
              :value="enumOptionValue(key)"
            />
          </el-select>

          <!-- 字典多选（后端下发 dataSource + multiple，如角色组） -->
          <el-select
            v-else-if="controlOf(field) === 'multiSelect'"
            class="fmc-select"
            multiple
            collapse-tags
            collapse-tags-tooltip
            :placeholder="hintOf(field, 'form.placeholderMultiSelect')"
            :disabled="props.disabled"
            :model-value="toMultiSelectValue(field, getValue(field.name))"
            @update:model-value="(v: Array<string | number>) => updateField(field.name, v)"
          >
            <el-option
              v-for="(label, key) in field.dataSource || {}"
              :key="key"
              :label="label"
              :value="enumOptionValue(key)"
            />
          </el-select>

          <!-- 映射下拉（RoleName→RoleId 等）：显示关联表名称，提交关联键 -->
          <el-select
            v-else-if="controlOf(field) === 'mapSelect'"
            class="fmc-select"
            :placeholder="hintOf(field, 'form.placeholderSelect')"
            :disabled="props.disabled"
            :model-value="resolveMapSelectValue(field, getValue)"
            @update:model-value="(v: string | number) => updateField(mapKeyOf(field), v)"
          >
            <el-option
              v-for="(label, key) in field.dataSource || {}"
              :key="key"
              :label="label"
              :value="enumOptionValue(key)"
            />
          </el-select>

          <!-- 映射键值输入（关联表过大、没有下发数据源时退回，MVC 同口径） -->
          <el-input-number
            v-else-if="controlOf(field) === 'mapInput' && isNumericMapKey(field)"
            :id="`fmc-${field.name}`"
            class="fmc-input-number"
            :controls="false"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderNumber')"
            :model-value="toNumber(getValue(mapKeyOf(field)))"
            @update:model-value="(v: number | undefined) => updateNumber(mapKeyOf(field), v)"
          />
          <UserSearchSelect
            v-else-if="controlOf(field) === 'user'"
            :model-value="toNumber(getValue(mapKeyOf(field)))"
            :disabled="props.disabled"
            @update:model-value="(v: number | undefined) => updateField(mapKeyOf(field), v)"
          />
          <el-input
            v-else-if="controlOf(field) === 'mapInput'"
            :id="`fmc-${field.name}`"
            class="fmc-input"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderInput')"
            :model-value="String(getValue(mapKeyOf(field)) ?? '')"
            @update:model-value="(v: string) => updateField(mapKeyOf(field), v)"
          />

          <!-- 布尔开关 -->
          <div v-else-if="controlOf(field) === 'switch'" class="fmc-switch-wrapper">
            <el-switch
              :id="`fmc-${field.name}`"
              :disabled="props.disabled"
              :model-value="Boolean(getValue(field.name))"
              @change="(v: string | number | boolean) => updateField(field.name, v)"
            />
          </div>

          <!-- 日期时间。ItemType=date 时只选日期 -->
          <el-date-picker
            v-else-if="controlOf(field) === 'datePicker'"
            class="fmc-date-picker"
            :type="isDateOnly(field) ? 'date' : 'datetime'"
            :disabled="props.disabled"
            :placeholder="isDateOnly(field) ? t('form.placeholderDate') : t('form.placeholderDateTime')"
            :format="isDateOnly(field) ? 'YYYY-MM-DD' : 'YYYY-MM-DD HH:mm:ss'"
            :value-format="isDateOnly(field) ? 'YYYY-MM-DD' : 'YYYY-MM-DDTHH:mm:ss'"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 时间 -->
          <el-time-picker
            v-else-if="controlOf(field) === 'timePicker'"
            class="fmc-date-picker"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderTime')"
            format="HH:mm:ss"
            value-format="HH:mm:ss"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 地区级联（ItemType=area1~4） -->
          <AreaSelect
            v-else-if="controlOf(field) === 'area'"
            :model-value="asAreaValue(getValue(field.name))"
            :level="areaLevel(field)"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderArea')"
            @update:model-value="(v: number | undefined) => updateField(field.name, v)"
          />

          <!-- 值集单选（映射字段也提交关联键） -->
          <LovSelect
            v-else-if="controlOf(field) === 'lov'"
            :code="field.lovCode || ''"
            :disabled="props.disabled"
            :parent="field.parentField ? (getValue(field.parentField) as string | number | undefined) : undefined"
            :model-value="(getValue(mapKeyOf(field)) as string | number | undefined)"
            :placeholder="hintOf(field, 'form.placeholderSelect')"
            @update:model-value="(v: string | number | Array<string | number> | undefined) => updateField(mapKeyOf(field), v)"
          />

          <!-- 值集多选（映射字段也提交关联键） -->
          <LovSelect
            v-else-if="controlOf(field) === 'lovMulti'"
            :code="field.lovCode || ''"
            :multiple="true"
            :disabled="props.disabled"
            :parent="field.parentField ? (getValue(field.parentField) as string | number | undefined) : undefined"
            :model-value="toMultiArray(getValue(mapKeyOf(field)))"
            :placeholder="hintOf(field, 'form.placeholderMultiSelect')"
            @update:model-value="(v: string | number | Array<string | number> | undefined) => updateField(mapKeyOf(field), v)"
          />

          <!-- 文件上传 -->
          <Uploader
            v-else-if="controlOf(field) === 'upload'"
            kind="file"
            :api-prefix="apiPrefix"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 图片上传 -->
          <Uploader
            v-else-if="controlOf(field) === 'image'"
            kind="image"
            :api-prefix="apiPrefix"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- Json 编辑器 -->
          <JsonEditor
            v-else-if="controlOf(field) === 'json'"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
            @invalid="(message: string | null) => onJsonInvalid(field.name, message)"
          />

          <!-- 富文本 HTML -->
          <RichEditor
            v-else-if="controlOf(field) === 'richHtml'"
            mode="html"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 富文本 Markdown -->
          <RichEditor
            v-else-if="controlOf(field) === 'richMarkdown'"
            mode="markdown"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- Cron 表达式（ItemType=cron）：六段编辑 + 常用模板 + 人话预览 -->
          <CronEditor
            v-else-if="controlOf(field) === 'cron'"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 颜色选择器 -->
          <ColorPicker
            v-else-if="controlOf(field) === 'color'"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 图标选择器 -->
          <IconSelector
            v-else-if="controlOf(field) === 'icon'"
            :disabled="props.disabled"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 邮箱 / 手机 / 网址（带格式校验） -->
          <el-input
            v-else-if="controlOf(field) === 'email' || controlOf(field) === 'tel' || controlOf(field) === 'url'"
            :id="`fmc-${field.name}`"
            class="fmc-input"
            :disabled="props.disabled"
            :type="controlOf(field) === 'email' ? 'email' : controlOf(field) === 'tel' ? 'tel' : 'url'"
            :placeholder="hintOf(field, 'form.placeholderInput')"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 密码（ItemType=password，对齐 MVC _Form_String 的遮蔽输入） -->
          <el-input
            v-else-if="controlOf(field) === 'password'"
            :id="`fmc-${field.name}`"
            class="fmc-input"
            :disabled="props.disabled"
            type="password"
            show-password
            autocomplete="new-password"
            :placeholder="hintOf(field, 'form.placeholderInput')"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <!-- 只读（Guid 等） -->
          <el-input
            v-else-if="controlOf(field) === 'readonly'"
            :id="`fmc-${field.name}`"
            class="fmc-input"
            disabled
            :model-value="String(getValue(field.name) ?? '')"
          />

          <!-- 默认：普通文本输入 -->
          <el-input
            v-else
            :id="`fmc-${field.name}`"
            class="fmc-input"
            :disabled="props.disabled"
            :placeholder="hintOf(field, 'form.placeholderInput')"
            :model-value="String(getValue(field.name) ?? '')"
            @update:model-value="(v: string) => updateField(field.name, v)"
          />

          <p v-if="helpTextOf(field)" class="fmc-field-help">{{ helpTextOf(field) }}</p>
          <div v-if="errors[field.name]" class="fmc-error" role="alert">{{ errors[field.name] }}</div>
          </div>
        </div>
      </section>
      </template>
    </div>
  </div>
</template>

<style lang="scss" scoped>
.form-content {
  background: var(--el-bg-color-overlay);
  border: 1px solid var(--el-border-color-light);
  border-radius: 12px;
  box-shadow: var(--el-box-shadow-light);
  overflow: hidden;
}

/* 嵌在抽屉/弹窗的白色表面内：只保留字段本体，不再叠一层卡片。 */
.form-content--plain {
  background: transparent;
  border: 0;
  border-radius: 0;
  box-shadow: none;
  overflow: visible;
}

.fmc-header {
  padding: 14px 20px;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

/* 分类 Tab 模式：Tab 条就是卡片头部，隐藏多余的下边框线 */
.fmc-header--tabs {
  padding: 0 0 14px;
  border-bottom: 0;
}

.form-content:not(.form-content--plain) .fmc-header--tabs {
  padding: 14px 20px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);
}

/* 弹层里滚动表单时，分段标签吸顶，随填随切分组 */
.form-content--plain .fmc-header--tabs {
  position: sticky;
  top: 0;
  z-index: 3;
  padding: 2px 0 14px;
  background: var(--el-bg-color-overlay);
}

/* 分段标签：浅底胶囊 + 白色选中块，对应设计稿的分组切换 */
.fmc-group-tabs :deep(.el-tabs__header) {
  margin: 0;
}

.fmc-group-tabs :deep(.el-tabs__nav-wrap) {
  overflow: visible;
}

.fmc-group-tabs :deep(.el-tabs__nav-wrap::after) {
  display: none;
}

.fmc-group-tabs :deep(.el-tabs__nav-scroll) {
  overflow: visible;
}

.fmc-group-tabs :deep(.el-tabs__nav) {
  display: inline-flex;
  align-items: center;
  gap: 2px;
  padding: 3px;
  border: 1px solid var(--el-border-color-light);
  border-radius: 10px;
  background: var(--el-fill-color-light);
}

.fmc-group-tabs :deep(.el-tabs__item) {
  height: 29px;
  padding: 0 14px;
  border-radius: 7px;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  font-weight: 500;
  line-height: 29px;
  transition:
    background-color 0.15s ease,
    color 0.15s ease,
    box-shadow 0.15s ease;
}

.fmc-group-tabs :deep(.el-tabs__item:hover) {
  color: var(--el-text-color-primary);
}

.fmc-group-tabs :deep(.el-tabs__item.is-active) {
  background: var(--el-bg-color-overlay);
  color: var(--el-color-primary);
  font-weight: 600;
  box-shadow: var(--el-box-shadow-lighter);
}

.fmc-group-tabs :deep(.el-tabs__active-bar) {
  display: none;
}

.fmc-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 14px;
  font-weight: 700;
}

.fmc-body {
  padding: 20px;
}

.form-content--plain .fmc-body {
  padding: 2px 0 12px;
}

.fmc-group + .fmc-group {
  margin-top: 22px;
  padding-top: 18px;
  border-top: 1px solid var(--el-border-color-lighter);
}

.fmc-group-head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 14px;
  margin: 0 0 11px;
}

.fmc-group-title {
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 600;
  line-height: 1.5;
}

.fmc-group-note {
  flex: none;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.5;
}

.fmc-avatar-card {
  display: flex;
  align-items: center;
  gap: 14px;
  margin-bottom: 16px;
  padding: 12px 14px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 14px;
  background: var(--el-fill-color-light);
}

.fmc-avatar-preview {
  display: grid;
  place-items: center;
  width: 56px;
  height: 56px;
  flex: none;
  overflow: hidden;
  border-radius: 16px;
  background: var(--el-color-primary-light-8);
  color: var(--el-color-primary);
  font-size: 20px;
  font-weight: 700;
}

.fmc-avatar-preview img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.fmc-avatar-copy {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 6px;
  min-width: 0;
}

.fmc-avatar-copy strong {
  color: var(--el-text-color-primary);
  font-size: 13px;
}

.fmc-avatar-copy p {
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  line-height: 1.5;
}

.fmc-avatar-card--readonly {
  background: var(--el-fill-color-lighter);
}

.fmc-avatar-card--readonly .fmc-avatar-preview {
  border: 1px solid var(--el-border-color-lighter);
}

.fmc-avatar-card--readonly .fmc-avatar-copy {
  gap: 2px;
  justify-content: center;
}

/* 查看态：值是可读取的文字，不和可输入控件共用灰底输入框。 */
.fmc-readonly-grid {
  display: grid;
  gap: 0;
  margin: 0;
  overflow: hidden;
  background: var(--el-bg-color-overlay);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 12px;
}

.fmc-readonly-field {
  display: flex;
  min-width: 0;
  flex-direction: column;
  gap: 4px;
  padding: 11px 13px 12px;
  background: var(--el-bg-color-overlay);
  /* 只画上 / 左分隔线；最后一行未填满时，空位保持表面底色，不出现假单元格。 */
  box-shadow:
    -1px 0 0 var(--el-border-color-lighter),
    0 -1px 0 var(--el-border-color-lighter);

  &--full {
    grid-column: 1 / -1;
  }
}

.fmc-readonly-label {
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.55;
}

.fmc-readonly-value {
  min-width: 0;
  margin: 0;
  color: var(--el-text-color-primary);
  font-size: 13px;
  font-weight: 500;
  line-height: 1.65;
  overflow-wrap: anywhere;
  white-space: pre-wrap;

  &--empty {
    color: var(--el-text-color-placeholder);
    font-weight: 400;
  }
}

.fmc-readonly-flag {
  display: inline-flex;
  align-items: center;
  gap: 6px;

  &::before {
    width: 6px;
    height: 6px;
    flex: none;
    border-radius: 50%;
    background: var(--el-text-color-placeholder);
    content: '';
  }

  &.is-positive::before {
    background: var(--el-color-success);
  }
}

.fmc-readonly-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 5px;
}

.fmc-readonly-tag {
  padding: 1px 8px;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 500;
  line-height: 1.65;
  background: var(--el-color-primary-light-9);
  border-radius: 6px;
}

.fmc-readonly-image {
  display: block;
  max-width: 120px;
  max-height: 120px;
  overflow: hidden;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
}

.fmc-readonly-file {
  color: var(--el-color-primary);
  text-decoration: none;

  &:hover,
  &:focus-visible {
    text-decoration: underline;
  }
}

.fmc-readonly-swatch {
  display: inline-block;
  width: 14px;
  height: 14px;
  margin-right: 6px;
  vertical-align: -2px;
  border: 1px solid var(--el-border-color);
  border-radius: 4px;
}

.fmc-readonly-rich {
  white-space: normal;

  :deep(p) {
    margin: 0 0 6px;
  }

  :deep(img) {
    max-width: 100%;
    height: auto;
  }
}

.fmc-grid {
  display: grid;
  gap: 14px 20px;
}

.fmc-field {
  display: flex;
  min-width: 0;
  flex-direction: column;

  &--full {
    grid-column: 1 / -1;
  }
}

.fmc-label {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 2px;
  margin-bottom: 5px;
  color: var(--el-text-color-regular);
  font-size: 12px;
  font-weight: 500;
  line-height: 1.4;
}

.fmc-required {
  color: var(--el-color-danger);
}

.fmc-field-help {
  margin: 5px 0 0;
  color: var(--el-text-color-secondary);
  font-size: 11px;
  line-height: 1.55;
}

.fmc-error {
  margin-top: 4px;
  color: var(--el-color-danger);
  font-size: 12px;
  line-height: 1.4;
}

/* 字段说明问号：完整描述走 Tooltip，不占用两列表单的横向空间 */
.fmc-help {
  margin-left: 2px;
  color: var(--el-text-color-placeholder);
  font-size: 14px;
  vertical-align: -3px;
  cursor: help;
  outline: none;

  &:hover,
  &:focus-visible {
    color: var(--el-color-primary);
  }
}

/**
 * 表单输入控件统一样式。
 *
 * 注意：只覆盖「视觉」属性（字体、颜色、宽度），不碰布局（height/padding/border），
 * 避免与 Element Plus 内置样式冲突造成多余空间或溢出。
 */
.fmc-input,
.fmc-textarea {
  color: var(--el-text-color-primary);
  font-size: 13px;
}

.fmc-textarea {
  max-height: 120px;
  resize: vertical;
}

.fmc-select {
  width: 100%;
}

.fmc-number {
  display: flex;
  align-items: center;
  gap: 6px;
}

.fmc-number .fmc-input-number {
  flex: 1;
  width: 100%;
}

.fmc-unit {
  flex-shrink: 0;
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.fmc-switch-wrapper {
  display: flex;
  align-items: center;
  padding-top: 2px;
}

.fmc-date-picker {
  width: 100%;
}

@media (max-width: 760px) {
  /* 手机端字段收成单列：inline 的 gridTemplateColumns 需要 !important 才能覆盖 */
  .fmc-grid {
    grid-template-columns: 1fr !important;
  }

  .fmc-readonly-grid {
    grid-template-columns: 1fr !important;
  }

  .fmc-header {
    padding: 12px 16px;
  }

  .form-content:not(.form-content--plain) .fmc-header--tabs {
    padding: 12px 16px 0;
  }

  .form-content--plain .fmc-header--tabs {
    padding: 2px 0 12px;
  }

  .fmc-group-tabs :deep(.el-tabs__item) {
    padding: 0 10px;
  }

  .fmc-body {
    padding: 16px;
  }

  .form-content--plain .fmc-body {
    padding: 2px 0 10px;
  }
}
</style>
