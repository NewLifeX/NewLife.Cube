<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { ElMessage } from 'element-plus';
import { MagicStick, Refresh } from '@element-plus/icons-vue';
import { errorMessage, fetchAiQuota, type DataStudioAiSuggestion, type DataStudioQuota } from '../api';
import {
  parseFocusId,
  quotaView,
  readAiQuery,
  type AiTab,
} from '../ai/aiWorkbench.logic';
import '../ai/aiWorkbench.css';
import DataStudioPage from './DataStudioPage.vue';
import AiGeneratePanel from './AiGeneratePanel.vue';
import AiSuggestionPanel from './AiSuggestionPanel.vue';
import HtmlVersionPanel from './HtmlVersionPanel.vue';

defineOptions({ name: 'DataStudioAiWorkspace' });

const PAGE_DESCRIPTION =
  'AI 只生成草稿：元数据、SQL、HTML 与 DDL 建议都要人工接受后才写入；HTML 草稿还需审批通过才能发布，DDL 审批后还需单独执行。每一步都会留痕。';

const route = useRoute();
const initial = readAiQuery(route.query as Record<string, unknown>);

const activeTab = ref<AiTab>(initial.tab);
const focusId = ref<number | null>(initial.focusId);
const versionPageCode = ref('');
const quota = ref<DataStudioQuota | null>(null);
const quotaLoading = ref(false);
const quotaError = ref('');
let quotaSeq = 0;

const quotaInfo = computed(() => quotaView(quota.value));
const quotaMeters = computed(() => [quotaInfo.value.day, quotaInfo.value.minute]);

async function loadQuota(notify = false): Promise<void> {
  const seq = ++quotaSeq;
  quotaLoading.value = true;
  quotaError.value = '';
  try {
    const result = await fetchAiQuota();
    if (seq !== quotaSeq) return;
    quota.value = result;
    if (notify) ElMessage.success('配额已刷新');
  } catch (err) {
    if (seq !== quotaSeq) return;
    // 请求层已经 toast 一次，这里只在配额条内保留错误信息
    quotaError.value = errorMessage(err);
  } finally {
    if (seq === quotaSeq) quotaLoading.value = false;
  }
}

function goGenerate(): void {
  activeTab.value = 'generate';
}

function onGoTab(tab: AiTab): void {
  activeTab.value = tab;
}

function openVersions(pageCode: string): void {
  versionPageCode.value = pageCode || '';
  activeTab.value = 'versions';
}

function onSuggestionSelected(id: number): void {
  focusId.value = id;
}

function onSuggestionChanged(): void {
  void loadQuota();
}

function onGenerated(suggestion: DataStudioAiSuggestion): void {
  activeTab.value = 'suggestions';
  focusId.value = parseFocusId(suggestion?.id);
  if ((suggestion?.kind || '').trim().toLowerCase() === 'html' && suggestion.targetName) {
    versionPageCode.value = suggestion.targetName;
  }
  // 生成消耗一次配额，成功后刷新今日/每分钟剩余
  void loadQuota();
}

watch(
  () => [route.query.tab, route.query.focus],
  () => {
    const next = readAiQuery(route.query as Record<string, unknown>);
    activeTab.value = next.tab;
    focusId.value = next.focusId;
  },
);

onMounted(() => void loadQuota());
</script>

<template>
  <DataStudioPage class="ds-workspace" eyebrow="AI 治理" title="AI 工作台" :description="PAGE_DESCRIPTION">
    <template #actions>
      <el-button :icon="Refresh" :loading="quotaLoading" @click="loadQuota(true)">刷新配额</el-button>
      <el-button type="primary" :icon="MagicStick" @click="goGenerate">生成草稿</el-button>
    </template>

    <section class="ds-ai-banner" aria-label="AI 草稿提示与配额">
      <div class="ds-ai-banner-main">
        <span class="ds-ai-orb">
          <el-icon><MagicStick /></el-icon>
        </span>
        <div class="ds-ai-banner-text">
          <b>AI 只生成草稿，人工确认后才生效</b>
          <p>不会自动修改元数据、发布页面或执行 DDL；接受与驳回不消耗配额，生成一次消耗一次。配额按自然日重置，每分钟限流。</p>
        </div>
      </div>
      <div class="ds-ai-quota" aria-label="AI 生成配额">
        <div
          v-for="meter in quotaMeters"
          :key="meter.label"
          class="ds-ai-quota-item"
          :class="{ 'is-low': meter.low }"
        >
          <div class="ds-ai-quota-top">
            <span>{{ meter.label }}</span>
            <b>{{ meter.valueText }}</b>
          </div>
          <div class="ds-ai-quota-bar">
            <i :style="{ width: `${meter.percent}%` }"></i>
          </div>
        </div>
        <div v-if="quotaError" class="ds-ai-quota-error">配额刷新失败：{{ quotaError }}</div>
      </div>
    </section>

    <el-tabs v-model="activeTab" class="ds-tabs ds-ai-tabs" aria-label="AI 工作台视图">
      <el-tab-pane label="AI 建议" name="suggestions">
        <AiSuggestionPanel
          v-if="activeTab === 'suggestions'"
          :focus-id="focusId"
          @changed="onSuggestionChanged"
          @select="onSuggestionSelected"
          @go-tab="onGoTab"
          @go-versions="openVersions"
        />
      </el-tab-pane>
      <el-tab-pane label="生成草稿" name="generate">
        <AiGeneratePanel v-if="activeTab === 'generate'" :quota="quota" @generated="onGenerated" />
      </el-tab-pane>
      <el-tab-pane label="HTML 版本" name="versions">
        <HtmlVersionPanel v-if="activeTab === 'versions'" :initial-code="versionPageCode" />
      </el-tab-pane>
    </el-tabs>
  </DataStudioPage>
</template>
