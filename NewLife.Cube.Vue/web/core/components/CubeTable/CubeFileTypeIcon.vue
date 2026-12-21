<script setup lang="ts">
/**
 * 导出格式文件图标（与 React 皮肤保持同一套视觉）
 *
 * 同一文件轮廓 + 格式色与文字标识，避免五种导出格式共用一枚下载箭头。
 */
import { computed } from 'vue';

const props = defineProps<{
  /** 导出格式：xlsx / csv / json / xml / zip */
  format: string;
}>();

const kind = computed<'xlsx' | 'csv' | 'json' | 'xml' | 'zip'>(() => {
  const value = (props.format || '').trim().toLowerCase();
  if (value === 'excel' || value === 'xlsx') return 'xlsx';
  if (value === 'csv' || value === 'xml' || value === 'zip') return value;
  return 'json';
});

const badge = computed(() => ({ xlsx: 'X', csv: 'CSV', json: '{}', xml: '<>', zip: 'ZIP' })[kind.value]);
</script>

<template>
  <span class="ctfi" :class="`ctfi--${kind}`" :data-format-icon="kind" aria-hidden="true">
    <svg viewBox="0 0 20 20" fill="none" focusable="false">
      <path
        d="M4.5 2.25h6.9l4.1 4.1v11.4h-11z"
        fill="currentColor"
        fill-opacity=".08"
        stroke="currentColor"
        stroke-width="1.3"
        stroke-linejoin="round"
      />
      <path
        d="M11.4 2.25v4.1h4.1"
        stroke="currentColor"
        stroke-width="1.3"
        stroke-linejoin="round"
      />
    </svg>
    <span class="ctfi__badge">{{ badge }}</span>
  </span>
</template>

<style scoped>
.ctfi {
  position: relative;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex: none;
  width: 18px;
  height: 18px;
  color: var(--el-text-color-secondary);
}

.ctfi svg {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
}

.ctfi__badge {
  position: relative;
  z-index: 1;
  margin-top: 5px;
  font-size: 5.8px;
  font-weight: 700;
  line-height: 1;
  letter-spacing: -0.3px;
}

.ctfi--xlsx {
  color: var(--el-color-success);
}

.ctfi--csv {
  color: var(--el-color-primary);
}

.ctfi--zip {
  color: var(--el-color-warning);
}

.ctfi--xlsx .ctfi__badge,
.ctfi--json .ctfi__badge,
.ctfi--xml .ctfi__badge {
  font-size: 7px;
}
</style>
