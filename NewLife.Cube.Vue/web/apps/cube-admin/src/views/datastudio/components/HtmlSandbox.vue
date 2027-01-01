<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, watch } from 'vue';
import { errorMessage, fetchHtmlRuntime, runQuery, type DataStudioHtmlRuntime } from '../api';
import {
  buildContextMessage,
  buildQueryResultMessage,
  buildSandboxDocument,
  isAllowedQuery,
  isBridgeQueryMessage,
  SANDBOX_ALLOW,
  sanitizeBridgeParams,
  stringifyBridgeParams,
} from '../htmlSandbox.logic';

defineOptions({ name: 'HtmlSandbox' });

const props = withDefaults(defineProps<{ pageCode: string; standalone?: boolean }>(), { standalone: false });
const runtime = ref<DataStudioHtmlRuntime | null>(null);
const loading = ref(false);
const error = ref('');
const iframe = ref<HTMLIFrameElement | null>(null);
const srcdoc = computed(() => (runtime.value ? buildSandboxDocument(runtime.value.content) : ''));
const allowList = computed(() => runtime.value?.actionAllowList ?? []);
const sandboxAllow = SANDBOX_ALLOW;
let inflight = 0;

async function load(): Promise<void> {
  loading.value = true;
  error.value = '';
  runtime.value = null;
  try {
    runtime.value = await fetchHtmlRuntime(props.pageCode);
  } catch (err) {
    error.value = errorMessage(err);
  } finally {
    loading.value = false;
  }
}

function post(message: unknown): void {
  iframe.value?.contentWindow?.postMessage(message, '*');
}

function sendContext(): void {
  if (!runtime.value) return;
  post(
    buildContextMessage({
      code: runtime.value.code,
      displayName: runtime.value.displayName,
      version: runtime.value.version,
    }),
  );
}

async function handleQuery(requestId: string, name: string, params: Record<string, string>): Promise<void> {
  if (inflight >= 4) {
    post(buildQueryResultMessage(requestId, false, { error: '并发查询过多，请稍后重试' }));
    return;
  }
  inflight++;
  try {
    const result = await runQuery(props.pageCode, name, { params });
    post(buildQueryResultMessage(requestId, true, { data: result }));
  } catch (err) {
    post(buildQueryResultMessage(requestId, false, { error: errorMessage(err) }));
  } finally {
    inflight--;
  }
}

function onMessage(event: MessageEvent): void {
  if (!iframe.value || event.source !== iframe.value.contentWindow) return;
  if (!isBridgeQueryMessage(event.data)) return;
  const message = event.data;
  if (!isAllowedQuery(message.name, allowList.value)) {
    post(buildQueryResultMessage(message.requestId, false, { error: '查询不在动作白名单内' }));
    return;
  }
  const params = sanitizeBridgeParams(message.params);
  if (!params) {
    post(buildQueryResultMessage(message.requestId, false, { error: '参数格式不合法' }));
    return;
  }
  void handleQuery(message.requestId, message.name, stringifyBridgeParams(params));
}

onMounted(() => {
  window.addEventListener('message', onMessage);
  void load();
});

onBeforeUnmount(() => window.removeEventListener('message', onMessage));

watch(() => props.pageCode, () => void load());
</script>

<template>
  <div class="ds-html-host" :class="{ 'ds-html-host--standalone': props.standalone }">
    <header v-if="!props.standalone" class="ds-html-header">
      <div class="ds-html-title">
        <h2>{{ runtime?.displayName || props.pageCode }}</h2>
        <span class="ds-html-subtitle">自定义页面 · 已发布版本 v{{ runtime?.version ?? '—' }}</span>
      </div>
      <el-button :loading="loading" @click="load">刷新页面</el-button>
    </header>
    <el-alert v-if="error" :title="error" type="error" :closable="false" show-icon />
    <div v-else-if="loading" class="ds-html-loading">正在加载已发布版本…</div>
    <iframe
      v-else-if="runtime"
      ref="iframe"
      class="ds-html-frame"
      :srcdoc="srcdoc"
      :sandbox="sandboxAllow"
      referrerpolicy="no-referrer"
      :title="runtime.displayName || runtime.code"
      @load="sendContext"
    />
    <el-empty v-else description="页面尚未发布或已下线" />
  </div>
</template>

<style scoped>
.ds-html-host {
  display: flex;
  flex-direction: column;
  gap: 12px;
  height: 100%;
  min-height: 60vh;
}
.ds-html-host--standalone {
  height: 100vh;
  min-height: 100vh;
  padding: 0;
  gap: 0;
  background: var(--el-bg-color);
}
.ds-html-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}
.ds-html-title {
  display: flex;
  align-items: baseline;
  gap: 10px;
  flex-wrap: wrap;
}
.ds-html-title h2 {
  margin: 0;
  font-size: 18px;
  font-weight: 600;
  color: var(--el-text-color-primary);
}
.ds-html-subtitle {
  font-size: 12px;
  color: var(--el-text-color-secondary);
}
.ds-html-loading {
  padding: 40px;
  text-align: center;
  color: var(--el-text-color-secondary);
}
.ds-html-frame {
  flex: 1;
  width: 100%;
  min-height: 480px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  background: var(--el-bg-color);
}
.ds-html-host--standalone .ds-html-frame {
  border: 0;
  border-radius: 0;
}
</style>
