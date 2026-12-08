<script setup lang="ts">
/**
 * Cron 表达式编辑器（六字段：秒 分 时 日 月 周）。
 *
 * 后端把 Cron 字段标记为 `itemType=cron`，前端字段渲染器直接复用本组件。
 * 三种用法叠加：常用模板一键套用、逐段自由输入、把当前表达式翻译成人话；
 * 星期允许英文缩写（MON 等），提交前统一替换为数字，避免解析器不认。
 */
import { computed, ref, watch } from 'vue';
import { useI18n } from 'vue-i18n';

const props = withDefaults(
  defineProps<{
    modelValue?: string | null;
    disabled?: boolean;
    placeholder?: string;
  }>(),
  { modelValue: '', disabled: false, placeholder: '' },
);

const emit = defineEmits<{ 'update:modelValue': [value: string] }>();

const { t } = useI18n();

/** 六段名称，顺序与表达式一致 */
const SEGMENTS = ['second', 'minute', 'hour', 'day', 'month', 'week'] as const;
type Segment = (typeof SEGMENTS)[number];

/** 每段的取值范围提示 */
const RANGES: Record<Segment, string> = {
  second: '0-59',
  minute: '0-59',
  hour: '0-23',
  day: '1-31',
  month: '1-12',
  week: '0-6',
};

/** 常用模板：名称为词条键，值为六段表达式 */
const PRESETS: Array<{ key: string; value: string }> = [
  { key: 'cron.presetEveryMinute', value: '* * * * * *' },
  { key: 'cron.presetEvery5Minutes', value: '0 */5 * * * *' },
  { key: 'cron.presetEveryHour', value: '0 0 * * * *' },
  { key: 'cron.presetEveryDay9', value: '0 0 9 * * *' },
  { key: 'cron.presetWorkday9', value: '0 0 9 ? * 1-5' },
  { key: 'cron.presetMonday9', value: '0 0 9 ? * 1' },
  { key: 'cron.presetMonthly1', value: '0 0 0 1 * *' },
];

const WEEK_MAP: Record<string, string> = {
  SUN: '0', MON: '1', TUE: '2', WED: '3', THU: '4', FRI: '5', SAT: '6',
};

const WEEK_LABELS: Record<string, string> = {
  '0': 'cron.weekSun',
  '1': 'cron.weekMon',
  '2': 'cron.weekTue',
  '3': 'cron.weekWed',
  '4': 'cron.weekThu',
  '5': 'cron.weekFri',
  '6': 'cron.weekSat',
};

/** 把英文星期缩写替换成数字，其它 token 原样保留 */
function normalizeCron(input: string): string {
  return input
    .split(/\s+/)
    .filter(Boolean)
    .map((part, index) =>
      index === 5 ? part.replace(/[A-Za-z]+/g, (word) => WEEK_MAP[word.toUpperCase()] ?? word) : part,
    )
    .join(' ');
}

const text = ref('');

watch(
  () => props.modelValue,
  (value) => {
    if ((value ?? '') !== text.value) text.value = value ?? '';
  },
  { immediate: true },
);

/** 表达式按段拆分，缺失补 * */
const segments = computed(() => {
  const parts = text.value.trim().split(/\s+/).filter(Boolean);
  return SEGMENTS.map((_, index) => parts[index] ?? '*');
});

const complete = computed(() => text.value.trim().split(/\s+/).filter(Boolean).length === 6);

function commit(value: string) {
  const next = normalizeCron(value.trim());
  text.value = next;
  emit('update:modelValue', next);
}

function onSegmentInput(index: number, value: string) {
  const parts = [...segments.value];
  parts[index] = value.trim() || '*';
  commit(parts.join(' '));
}

function applyPreset(value: string) {
  if (!props.disabled) commit(value);
}

function weekName(value: string): string {
  const key = WEEK_LABELS[value];
  return key ? t(key) : value;
}

/** 把一段翻译成人话：覆盖通配、步进、区间、枚举这几种常见写法 */
function describeSegment(segment: Segment, value: string): string {
  if (segment === 'week' && value === '?') return t('cron.anyWeek');

  const unit = t(`cron.unit.${segment}`);
  if (value === '*') return t('cron.everyUnit', { unit });
  if (value === '?') return t('cron.anyUnit', { unit });

  const step = /^\*\/(\d+)$/.exec(value);
  if (step) return t('cron.everyStep', { step: step[1], unit });

  const range = /^(\S+)-(\S+)$/.exec(value);
  if (range) {
    const from = segment === 'week' ? weekName(range[1]) : range[1];
    const to = segment === 'week' ? weekName(range[2]) : range[2];
    return t('cron.rangeUnit', { from, to, unit });
  }

  const list = value.split(',');
  if (list.length > 1) {
    const names = list.map((item) => (segment === 'week' ? weekName(item) : item));
    return t('cron.listUnit', { list: names.join(' / '), unit });
  }

  // 星期用「周一」这样的整词，不再套「第 … 星期」的模板
  if (segment === 'week') return weekName(value);

  return t('cron.atUnit', { value, unit });
}

const summary = computed(() => {
  if (!complete.value) return '';
  return SEGMENTS.map((name, index) => describeSegment(name, segments.value[index])).join(t('cron.joiner'));
});
</script>

<template>
  <div class="cron-editor" :class="{ 'is-disabled': disabled }">
    <div class="cron-presets">
      <el-tag
        v-for="preset in PRESETS"
        :key="preset.value"
        class="cron-preset"
        :type="text.trim() === preset.value ? 'primary' : 'info'"
        :effect="text.trim() === preset.value ? 'dark' : 'plain'"
        :disable-transitions="true"
        @click="applyPreset(preset.value)"
      >
        {{ t(preset.key) }}
      </el-tag>
    </div>

    <div class="cron-segments">
      <div v-for="(name, index) in SEGMENTS" :key="name" class="cron-segment">
        <label>{{ t(`cron.seg.${name}`) }}</label>
        <el-input
          :model-value="segments[index]"
          :disabled="disabled"
          :placeholder="RANGES[name]"
          size="small"
          @change="(value: string) => onSegmentInput(index, value)"
        />
      </div>
    </div>

    <el-input
      :model-value="text"
      :disabled="disabled"
      :placeholder="placeholder || t('cron.placeholder')"
      class="cron-raw"
      @change="(value: string) => commit(value)"
    >
      <template #prepend>{{ t('cron.expression') }}</template>
    </el-input>

    <p v-if="summary" class="cron-summary">{{ summary }}</p>
    <p v-else-if="text && !complete" class="cron-warning">{{ t('cron.incomplete') }}</p>
  </div>
</template>

<style lang="scss" scoped>
.cron-editor {
  display: flex;
  flex-direction: column;
  gap: 8px;
  width: 100%;
}

.cron-presets {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.cron-preset {
  cursor: pointer;
}

.cron-segments {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 6px;
}

.cron-segment {
  display: flex;
  flex-direction: column;
  gap: 2px;

  label {
    color: var(--el-text-color-secondary);
    font-size: 12px;
  }
}

.cron-raw {
  max-width: 100%;
}

.cron-summary {
  margin: 0;
  color: var(--el-text-color-regular);
  font-size: 12px;
}

.cron-warning {
  margin: 0;
  color: var(--el-color-warning);
  font-size: 12px;
}

.is-disabled .cron-preset {
  cursor: not-allowed;
  opacity: 0.6;
}

@media (max-width: 720px) {
  .cron-segments {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}
</style>
