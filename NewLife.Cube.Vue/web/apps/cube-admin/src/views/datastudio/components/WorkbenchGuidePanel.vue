<script setup lang="ts">
import { CircleCheck, Collection, Lock } from '@element-plus/icons-vue';
import type { WorkbenchFlowStep, WorkbenchSafetyItem } from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchGuidePanel' });

defineProps<{
  steps: readonly WorkbenchFlowStep[];
  safety: readonly WorkbenchSafetyItem[];
  note: string;
}>();
</script>

<template>
  <div class="wb-guide">
    <section class="ds-card">
      <div class="ds-card-head">
        <h2 class="ds-section-title wb-panel-title">
          <el-icon><Collection /></el-icon>
          数据工坊工作流
        </h2>
        <span class="ds-muted">5 步完成一张数据页面</span>
      </div>
      <ol class="wb-flow">
        <li v-for="(step, index) in steps" :key="step.key" class="wb-flow-step">
          <span class="wb-flow-num">{{ index + 1 }}</span>
          <div class="wb-flow-main">
            <div class="wb-flow-title">
              {{ step.title }}
              <span v-if="step.tag" class="ds-pill ds-pill-primary wb-flow-tag">{{ step.tag }}</span>
            </div>
            <div class="wb-flow-desc">{{ step.description }}</div>
          </div>
        </li>
      </ol>
      <div class="wb-flow-note">{{ note }}</div>
    </section>

    <section class="ds-card">
      <div class="ds-card-head">
        <h2 class="ds-section-title wb-panel-title">
          <el-icon><Lock /></el-icon>
          安全边界
        </h2>
        <span class="ds-muted">设计稿中的承诺</span>
      </div>
      <ul class="wb-safety">
        <li v-for="item in safety" :key="item.key" class="wb-safety-item">
          <el-icon class="wb-safety-icon"><CircleCheck /></el-icon>
          <span><strong>{{ item.title }}</strong>，{{ item.description }}</span>
        </li>
      </ul>
    </section>
  </div>
</template>

<style scoped>
.wb-guide {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-width: 0;
}

.wb-panel-title {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.wb-flow {
  display: flex;
  flex-direction: column;
  gap: 12px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.wb-flow-step {
  display: flex;
  align-items: flex-start;
  gap: 10px;
}

.wb-flow-num {
  display: inline-flex;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  width: 22px;
  height: 22px;
  font-size: 12px;
  font-weight: 600;
  color: var(--el-color-primary);
  background: var(--el-color-primary-light-9);
  border-radius: 999px;
}

.wb-flow-main {
  min-width: 0;
}

.wb-flow-title {
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}

.wb-flow-tag {
  font-weight: 400;
}

.wb-flow-desc {
  margin-top: 2px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
}

.wb-flow-note {
  margin-top: 12px;
  padding: 8px 10px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-secondary);
  background: var(--el-fill-color-lighter);
  border-radius: 8px;
}

.wb-safety {
  display: flex;
  flex-direction: column;
  gap: 8px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.wb-safety-item {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  font-size: 12px;
  line-height: 1.6;
  color: var(--el-text-color-regular);
}

.wb-safety-item strong {
  color: var(--el-text-color-primary);
  font-weight: 600;
}

.wb-safety-icon {
  flex-shrink: 0;
  margin-top: 3px;
  font-size: 13px;
  color: var(--el-color-success);
}
</style>
