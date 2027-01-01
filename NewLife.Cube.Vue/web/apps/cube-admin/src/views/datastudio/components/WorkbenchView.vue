<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { MagicStick, Plus, Refresh } from '@element-plus/icons-vue';
import DataStudioPage from './DataStudioPage.vue';
import WorkbenchGuidePanel from './WorkbenchGuidePanel.vue';
import WorkbenchQuickPanel from './WorkbenchQuickPanel.vue';
import WorkbenchRecentPanel from './WorkbenchRecentPanel.vue';
import WorkbenchStatCards from './WorkbenchStatCards.vue';
import WorkbenchTodoPanel from './WorkbenchTodoPanel.vue';
import { errorMessage, fetchWorkbenchOverview, type DataStudioWorkbenchOverview } from '../api';
import {
  WORKBENCH_FLOW_NOTE,
  WORKBENCH_FLOW_STEPS,
  WORKBENCH_QUICK_ENTRIES,
  WORKBENCH_SAFETY_ITEMS,
  buildWorkbenchRecents,
  buildWorkbenchStats,
  buildWorkbenchTodos,
} from '../workbench/workbench.logic';

defineOptions({ name: 'WorkbenchView' });

const router = useRouter();

const overview = ref<DataStudioWorkbenchOverview | null>(null);
const loading = ref(false);
const loaded = ref(false);
const error = ref('');

const stats = computed(() => buildWorkbenchStats(overview.value ?? {}));
const todos = computed(() => buildWorkbenchTodos(overview.value ?? {}));
const recents = computed(() => buildWorkbenchRecents(overview.value ?? {}));

async function load(): Promise<void> {
  loading.value = true;
  error.value = '';
  try {
    overview.value = await fetchWorkbenchOverview();
    loaded.value = true;
  } catch (err) {
    error.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function go(link: string): void {
  if (!link) return;
  void router.push(link);
}

onMounted(() => void load());
</script>

<template>
  <DataStudioPage
    eyebrow="元数据驱动建页"
    title="工作台"
    description="从数据连接、数据表到页面，一处掌握数据工坊的运行状态。字段配置已收进数据表，只读查询跟随页面授权。"
  >
    <template #actions>
      <el-button :icon="Refresh" :loading="loading" @click="load">刷新</el-button>
      <el-button :icon="MagicStick" @click="go('/DataStudio/Ai?tab=generate')">AI 生成草稿</el-button>
      <el-button type="primary" :icon="Plus" @click="go('/DataStudio/StudioTable?create=1')">新建数据表</el-button>
    </template>

    <div v-if="error" class="ds-card wb-error">
      <el-alert type="error" :closable="false" show-icon :title="error" />
      <el-button type="primary" :loading="loading" @click="load">重新加载</el-button>
    </div>

    <template v-if="loading && !loaded">
      <div class="ds-stat-grid">
        <div v-for="index in 4" :key="index" class="ds-card">
          <el-skeleton animated :rows="2" />
        </div>
      </div>
      <div class="wb-grid">
        <div class="wb-col">
          <div class="ds-card"><el-skeleton animated :rows="5" /></div>
          <div class="ds-card"><el-skeleton animated :rows="4" /></div>
        </div>
        <div class="wb-col">
          <div class="ds-card"><el-skeleton animated :rows="3" /></div>
          <div class="ds-card"><el-skeleton animated :rows="5" /></div>
        </div>
      </div>
    </template>

    <div v-else-if="loaded" v-loading="loading" class="wb-content">
      <WorkbenchStatCards :cards="stats" @open="go" />
      <div class="wb-grid">
        <div class="wb-col">
          <WorkbenchTodoPanel :todos="todos" @open="go" />
          <WorkbenchRecentPanel :items="recents" @open="go" />
        </div>
        <div class="wb-col">
          <WorkbenchQuickPanel :entries="WORKBENCH_QUICK_ENTRIES" @open="go" />
          <WorkbenchGuidePanel :steps="WORKBENCH_FLOW_STEPS" :safety="WORKBENCH_SAFETY_ITEMS" :note="WORKBENCH_FLOW_NOTE" />
        </div>
      </div>
    </div>
  </DataStudioPage>
</template>

<style scoped>
.wb-content {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.wb-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.5fr) minmax(300px, 1fr);
  gap: 16px;
  align-items: start;
}

.wb-col {
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-width: 0;
}

.wb-error {
  display: flex;
  flex-direction: column;
  align-items: flex-start;
  gap: 12px;
}

@media (max-width: 1024px) {
  .wb-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
