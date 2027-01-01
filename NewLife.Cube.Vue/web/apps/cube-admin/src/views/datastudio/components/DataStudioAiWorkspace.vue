<script setup lang="ts">
import { ref } from 'vue';
import AiGeneratePanel from './AiGeneratePanel.vue';
import AiSuggestionPanel from './AiSuggestionPanel.vue';
import HtmlVersionPanel from './HtmlVersionPanel.vue';

defineOptions({ name: 'DataStudioAiWorkspace' });

const activeTab = ref<'suggestions' | 'generate' | 'versions'>('suggestions');

function onGenerated(): void {
  activeTab.value = 'suggestions';
}
</script>

<template>
  <div class="ds-workspace">
    <header class="ds-workspace-header">
      <h2>数据工坊工作台</h2>
      <p class="ds-workspace-sub">标准数据页引擎、只读查询看板、AI 建议与自定义 HTML 版本发布</p>
    </header>
    <el-tabs v-model="activeTab" class="ds-tabs">
      <el-tab-pane label="AI 建议" name="suggestions">
        <AiSuggestionPanel v-if="activeTab === 'suggestions'" />
      </el-tab-pane>
      <el-tab-pane label="AI 生成" name="generate">
        <AiGeneratePanel v-if="activeTab === 'generate'" @generated="onGenerated" />
      </el-tab-pane>
      <el-tab-pane label="页面版本" name="versions">
        <HtmlVersionPanel v-if="activeTab === 'versions'" />
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<style scoped>
.ds-workspace {
  display: flex;
  flex-direction: column;
  gap: 4px;
}
.ds-workspace-header h2 {
  margin: 0 0 4px;
  font-size: 18px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.ds-workspace-sub {
  margin: 0;
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.ds-tabs {
  margin-top: 4px;
}
</style>
