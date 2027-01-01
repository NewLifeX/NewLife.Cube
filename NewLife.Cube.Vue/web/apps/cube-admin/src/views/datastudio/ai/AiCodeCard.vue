<script setup lang="ts">
import { ElMessage } from 'element-plus';
import { CopyDocument, Tickets } from '@element-plus/icons-vue';

defineOptions({ name: 'AiCodeCard' });

const props = withDefaults(
  defineProps<{
    label: string;
    code: string;
    lang?: string;
    copyable?: boolean;
    tall?: boolean;
  }>(),
  { lang: 'SQL', copyable: true, tall: false },
);

async function copy(): Promise<void> {
  if (!props.code) return;
  try {
    await navigator.clipboard.writeText(props.code);
    ElMessage.success('已复制');
  } catch {
    ElMessage.warning('复制失败，请手动选择文本复制');
  }
}
</script>

<template>
  <div class="ds-ai-code-card" :class="{ 'ds-ai-code-card--tall': props.tall }">
    <div class="ds-ai-code-head">
      <span class="ds-ai-code-title">
        <el-icon><Tickets /></el-icon>
        {{ props.label }}
      </span>
      <span class="ds-ai-code-tools">
        <span v-if="props.lang" class="ds-ai-code-lang">{{ props.lang }}</span>
        <el-button
          v-if="props.copyable && props.code"
          link
          type="primary"
          size="small"
          :icon="CopyDocument"
          @click="copy"
        >
          复制
        </el-button>
      </span>
    </div>
    <pre class="ds-code-block">{{ props.code || '（无内容）' }}</pre>
  </div>
</template>
