<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';
import VueJsonEditor from 'vue-json-editor';
import { compactJsonText, formatJsonText, parseJsonText } from '@newlifex/cube';

const { t, locale } = useI18n();

const props = withDefaults(
  defineProps<{
    modelValue?: string;
    disabled?: boolean;
    placeholder?: string;
  }>(),
  { modelValue: '', disabled: false, placeholder: undefined },
);

const emit = defineEmits<{
  (e: 'update:modelValue', value: string): void;
  (e: 'invalid', message: string | null): void;
}>();

/** 任意值转文本。模型值通常是字符串，也兼容对象 */
function toText(value: unknown): string {
  if (value === null || value === undefined) return '';
  if (typeof value === 'string') return value;
  try {
    return JSON.stringify(value) ?? '';
  } catch {
    return String(value);
  }
}

const raw = ref(toText(props.modelValue));
const forceText = ref(!parseJsonText(raw.value).ok || !raw.value.trim());
const editorError = ref<string | null>(null);
let isInternalChange = false;

const parsed = computed(() => parseJsonText(raw.value));
const hasText = computed(() => raw.value.trim() !== '');
/** 有效 JSON 使用作色编辑器；空值/非法值/用户正在文本框编辑时使用 textarea 兜底 */
const useEditor = computed(() => !props.disabled && !forceText.value && hasText.value && parsed.value.ok);
const editorValue = computed(() => (parsed.value.ok ? parsed.value.value : {}));
const prettyText = computed(() => (parsed.value.ok ? formatJsonText(raw.value) : raw.value));
const lang = computed(() => ((locale.value || '').toLowerCase().startsWith('zh') ? 'zh' : 'en'));
const errorText = computed(() => {
  if (editorError.value) return `${t('setPageConfig.invalidJsonShort')}: ${editorError.value}`;
  if (!parsed.value.ok && hasText.value) {
    return `${t('setPageConfig.invalidJsonShort')}: ${parsed.value.message}`;
  }
  return '';
});

watch(
  () => props.modelValue,
  (val) => {
    if (isInternalChange) {
      isInternalChange = false;
      return;
    }

    const next = toText(val);
    if (next === raw.value) return;

    raw.value = next;
    editorError.value = null;
    forceText.value = !parseJsonText(next).ok;
    emitInvalid();
  },
);

onMounted(() => emitInvalid());

function emitInvalid() {
  emit('invalid', errorText.value || (!parsed.value.ok ? parsed.value.message : null));
}

/** 同步文本到模型并保留原始内容，非法文本也原样提交给父组件做阻断 */
function syncModel(value: string) {
  raw.value = value;
  isInternalChange = true;
  emit('update:modelValue', value);
  emitInvalid();
}

function onInput(val: unknown) {
  editorError.value = null;
  let text = '';
  try {
    text = JSON.stringify(val, null, 2) ?? '';
  } catch {
    text = '';
  }
  syncModel(text);
}

function onError(err: unknown) {
  const message = err instanceof Error ? err.message : String(err || '');
  editorError.value = message || t('setPageConfig.invalidJsonShort');
  emit('invalid', editorError.value);
}

function onTextInput(e: Event) {
  syncModel((e.target as HTMLTextAreaElement).value);
}

/** 失焦时若已合法，切回作色编辑器并统一缩进 */
function onTextBlur() {
  if (!parsed.value.ok || !hasText.value) return;

  forceText.value = false;
  const formatted = formatJsonText(raw.value);
  if (formatted !== raw.value) syncModel(formatted);
}

function apply(action: 'format' | 'compact') {
  if (!parsed.value.ok) return;

  const text = action === 'format' ? formatJsonText(raw.value) : compactJsonText(raw.value);
  forceText.value = false;
  editorError.value = null;
  syncModel(text);
}
</script>

<template>
  <div class="json-editor" :class="{ 'is-disabled': disabled }">
    <template v-if="disabled">
      <pre v-if="hasText" class="json-editor__view">{{ prettyText }}</pre>
      <p v-else class="json-editor__placeholder">{{ placeholder || t('editor.jsonPlaceholder') }}</p>
    </template>
    <template v-else>
      <div class="json-editor__actions">
        <button type="button" class="json-editor__btn" @click="apply('format')">{{ t('setPageConfig.formatJson') }}</button>
        <button type="button" class="json-editor__btn" @click="apply('compact')">{{ t('fileManager.compress') }}</button>
        <span v-if="errorText" class="json-editor__error">{{ errorText }}</span>
      </div>
      <VueJsonEditor
        v-if="useEditor"
        :value="editorValue"
        :mode="'code'"
        :show-btns="false"
        :expanded-on-start="false"
        :lang="lang"
        @input="onInput"
        @has-error="onError"
      />
      <textarea
        v-else
        class="json-editor__text"
        :value="raw"
        :placeholder="placeholder || t('editor.jsonPlaceholder')"
        spellcheck="false"
        @input="onTextInput"
        @blur="onTextBlur"
      ></textarea>
    </template>
  </div>
</template>

<style scoped>
.json-editor {
  width: 100%;
  border: 1px solid var(--el-border-color-light);
  border-radius: var(--el-border-radius-base);
  background: var(--el-bg-color);
  overflow: hidden;
}

.json-editor.is-disabled {
  pointer-events: none;
  opacity: 0.6;
}

.json-editor__placeholder {
  margin: 0;
  padding: 8px 10px;
  font-size: 12px;
  color: var(--el-text-color-placeholder);
}

.json-editor__actions {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 4px;
  flex-wrap: wrap;
}

.json-editor__btn {
  padding: 2px 10px;
  border: 1px solid var(--el-border-color);
  border-radius: 4px;
  background: var(--el-bg-color);
  color: var(--el-text-color-primary);
  font-size: 12px;
  cursor: pointer;
}

.json-editor__btn:hover {
  border-color: var(--el-color-primary);
  color: var(--el-color-primary);
}

.json-editor__error {
  color: var(--el-color-danger);
  font-size: 12px;
  word-break: break-all;
}

.json-editor__text {
  width: 100%;
  min-height: 160px;
  padding: 8px 10px;
  border: 1px solid var(--el-border-color-light);
  border-radius: var(--el-border-radius-base);
  background: var(--el-bg-color);
  color: var(--el-text-color-primary);
  font-family: Consolas, Monaco, 'Courier New', monospace;
  font-size: 12px;
  line-height: 1.5;
  white-space: pre;
  overflow: auto;
  resize: vertical;
  box-sizing: border-box;
}

.json-editor__view {
  max-height: 320px;
  margin: 0;
  padding: 8px 10px;
  overflow: auto;
  border: 1px solid var(--el-border-color-light);
  border-radius: var(--el-border-radius-base);
  background: var(--el-fill-color-lighter);
  font-family: Consolas, Monaco, 'Courier New', monospace;
  font-size: 12px;
  line-height: 1.5;
  white-space: pre-wrap;
  word-break: break-all;
}
</style>

<style>
.jsoneditor-vue .jsoneditor-outer {
  min-height: 150px;
}
.jsoneditor-vue div.jsoneditor-tree {
  min-height: 200px;
}
</style>
