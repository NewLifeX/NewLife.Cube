<!--
 * 魔方 AI 助手（Vue 版）悬浮窗
 * 右下角对话面板：SSE 流式对话 + 工具调用可视化 + 表单智能填充
 * 协议与 MVC 版 ai-assistant.js 一致：POST /Ai/AiChat（body 携带 area/controller 目标页面）→ SSE {type:content_delta|tool_call_start|tool_call_done|tool_call_error|run_js|error}
 -->
<template>
  <div v-if="enabled" class="ai-assistant" :class="{ 'panel-open': visible }" :style="aiStyle">
    <!-- 悬浮球 -->
    <div class="ai-fab" :title="t('ai.title')" @click="visible = !visible">
      <svg viewBox="0 0 24 24" width="26" height="26" aria-hidden="true">
        <g fill="#2ecc71">
          <circle cx="12" cy="7" r="4.6" />
          <circle cx="17" cy="12" r="4.6" />
          <circle cx="12" cy="17" r="4.6" />
          <circle cx="7" cy="12" r="4.6" />
        </g>
        <circle cx="12" cy="12" r="2.6" fill="#ffffff" />
      </svg>
    </div>

    <!-- 对话面板 -->
    <Transition name="ai-fade">
      <div v-if="visible" class="ai-panel" :class="{ maximized }">
        <div class="ai-panel-header">
          <span class="ai-title">
            <svg viewBox="0 0 24 24" width="16" height="16" aria-hidden="true">
              <g fill="#2ecc71">
                <circle cx="12" cy="7" r="4.6" />
                <circle cx="17" cy="12" r="4.6" />
                <circle cx="12" cy="17" r="4.6" />
                <circle cx="7" cy="12" r="4.6" />
              </g>
              <circle cx="12" cy="12" r="2.6" fill="#ffffff" />
            </svg>
            {{ t('ai.title') }}
          </span>
          <div class="ai-actions">
            <el-button text size="small" :title="maximized ? t('ai.restore') : t('ai.maximize')" @click="toggleMaximize"><el-icon><FullScreen v-if="!maximized" /><CopyDocument v-else /></el-icon></el-button>
            <el-button text size="small" :title="t('ai.clear')" @click="clear"><el-icon><Delete /></el-icon></el-button>
            <el-button text size="small" :title="t('ai.collapse')" @click="visible = false"><el-icon><Close /></el-icon></el-button>
          </div>
        </div>

        <div class="ai-messages" ref="msgBox">
          <!-- 欢迎语 + 快捷指令 -->
          <div v-if="messages.length === 0" class="ai-welcome">
            <p>{{ t('ai.greeting') }}</p>
            <div class="ai-quick">
              <el-button
                v-if="page !== 'form'"
                size="small"
                round
                @click="quick(t('ai.promptAnalyzeList'))"
              >
                📊 {{ t('ai.actionAnalyze') }}
              </el-button>
              <el-button
                v-if="page !== 'detail'"
                size="small"
                round
                @click="quick(t('ai.promptFillForm'))"
              >
                📝 {{ t('ai.actionFillForm') }}
              </el-button>
              <el-button size="small" round @click="quick(t('ai.promptDiagnose'))">
                🩺 {{ t('ai.actionDiagnose') }}
              </el-button>
            </div>
          </div>

          <!-- 消息 -->
          <template v-for="m in messages" :key="m.id">
            <div v-if="m.type === 'user'" class="ai-msg ai-user"><div class="ai-bubble">{{ m.text }}</div></div>
            <!-- 消息元素不要复用根容器类名 ai-assistant：根容器的 fixed 定位会命中消息，把整条回复铺满全屏 -->
            <div v-else-if="m.type === 'assistant'" class="ai-msg ai-assistant-msg"><div class="ai-bubble" v-html="m.html"></div></div>
          </template>

          <!-- 工具卡片 -->
          <div v-for="card in toolCards" :key="card.id" class="ai-tool" :class="{ 'ai-tool-done': card.status === 'done', 'ai-tool-error': card.status === 'error' }">
            <template v-if="card.status === 'start'"><span>🔧 {{ t('ai.toolRunning') }} <b>{{ card.name }}</b>...</span></template>
            <template v-else-if="card.status === 'done'"><span>✅ <b>{{ card.name }}</b> {{ t('ai.toolDone') }}</span></template>
            <template v-else><span>❌ <b>{{ card.name }}</b> {{ t('ai.toolFailed') }}</span></template>
          </div>
        </div>

        <div class="ai-panel-footer">
          <label class="ai-think" :title="t('ai.thinkTip')">
            <el-checkbox v-model="think">{{ t('ai.think') }}</el-checkbox>
          </label>
          <el-input
            v-model="input"
            type="textarea"
            :rows="1"
            resize="none"
            :placeholder="t('ai.inputPlaceholder')"
            @keydown.enter.exact.prevent="send"
          />
          <el-button type="primary" circle :icon="Promotion" :title="t('ai.send')" :loading="streaming" @click="send" />
        </div>
      </div>
    </Transition>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue';
import { useRoute } from 'vue-router';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { Delete, Close, Promotion, FullScreen, CopyDocument } from '@element-plus/icons-vue';
import { marked, type MarkedOptions } from 'marked';
import { getConfig } from '../../configure';
import { getCurrentLanguage } from '../../i18n';
import { getAccessToken } from '../../utils/token';
import { getValueByKey, resolveAssetUrl } from '../../utils/url';
import { applyAiFillValues } from './aiFormBridge';
import { renderMermaidBlocks } from './mermaidRenderer';

interface Props {
  /** 页面类型：list / form / detail */
  page: string;
  /** 表单模式：add / edit */
  mode?: string;
  /** 记录编号 */
  id?: number;
  /** 列表页查询条件（_query Base64），表单页可空 */
  query?: string;
  /** 目标页面控制器路径，如 'Admin/User' 或 'User'。请求统一走全局端点 /Ai/AiChat，经 area/controller 解析目标控制器能力 */
  url: string;
}
const props = withDefaults(defineProps<Props>(), {
  mode: 'add',
  id: 0,
  query: '',
});

const emit = defineEmits<{
  /** fill_form 工具完成，携带生成的字段值，由宿主合并到表单 */
  (e: 'fill-form', values: Record<string, any>): void;
}>();

const { t } = useI18n();

/** AI 端点请求头：令牌 + 当前语言 + 站点附加头（多租户 X-Tenant 等），与统一请求库同口径 */
function buildAiHeaders(json = false): Record<string, string> {
  const cfg = getConfig().request.additionalRequestHeaders;
  const extra = !cfg ? {} : typeof cfg === 'function' ? cfg() : cfg;
  const headers: Record<string, string> = { 'Accept-Language': getCurrentLanguage(), ...extra };
  const token = getAccessToken();
  if (token) headers.Authorization = `bearer ${token}`;
  if (json) headers['Content-Type'] = 'application/json';
  return headers;
}

interface Msg {
  id: number;
  type: 'user' | 'assistant';
  text?: string;
  html: string;
}
interface ToolCard {
  id: string;
  name: string;
  status: 'start' | 'done' | 'error';
}

const visible = ref(false);
const think = ref(false);
/** 全屏放大状态，localStorage 持久化，重开面板自动恢复 */
const maximized = ref(localStorage.getItem('cube-ai-maximized') === '1');

/** AI 助手开关与配色（来自 /Cube/GetAiConfig，CubeSetting 配置） */
const enabled = ref(false);
const primaryColor = ref('#2ecc71');
const secondaryColor = ref('#1e8e3e');
/** Mermaid 图表库 CDN 地址（来自 GetAiConfig，首次遇到图表才懒加载） */
const mermaidUrl = ref('');

/** 根元素 CSS 变量，驱动全部浮窗配色 */
const aiStyle = computed(() => ({
  '--ai-primary': primaryColor.value,
  '--ai-secondary': secondaryColor.value,
}));
const input = ref('');
const streaming = ref(false);
const messages = ref<Msg[]>([]);
const toolCards = ref<ToolCard[]>([]);
const msgBox = ref<HTMLElement>();

let seq = 0;

/** 页面标识：会话按页面隔离。不同页面互不串话，同页多轮共享，刷新/返回恢复 */
const pageKey = ref(location.pathname || '/');
const sessionKey = () => 'cube-ai-session:' + pageKey.value;

/** 读取或创建当前页面的会话号（sessionStorage 按标签页×页面隔离） */
function loadSessionId(): string {
  let sid = sessionStorage.getItem(sessionKey());
  if (!sid) {
    sid = 's' + Date.now() + Math.random().toString(16).substring(2, 8);
    sessionStorage.setItem(sessionKey(), sid);
  }
  return sid;
}
let sessionId = loadSessionId();

// SPA 路由切换（组件常驻不重挂载）时切换会话：按新页面路径读取/创建会话号
let route: { path: string } | undefined;
try {
  route = useRoute();
} catch {
  /* 非路由上下文（独立挂载）时忽略 */
}
if (route) {
  watch(
    () => route!.path,
    (path) => {
      if (path && path !== pageKey.value) {
        pageKey.value = path;
        sessionId = loadSessionId();
      }
    },
  );
}

/** HTML 转义，防止 AI 输出的 raw HTML 注入（XSS） */
function escapeHtml(s: string): string {
  return String(s)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

type MarkdownRenderer = NonNullable<MarkedOptions['renderer']>;

/** marked v18 渲染器：必须基于完整 Renderer 实例覆盖方法，局部对象缺少 heading/paragraph 等会抛错 */
let markdownRenderer: MarkdownRenderer | null = null;
function getMarkdownRenderer() {
  if (markdownRenderer) return markdownRenderer;

  // marked 的 Renderer 构造签名没保留泛型（返回 _Renderer<unknown, unknown>），这里收敛为 MarkedOptions 期望的字符串输出类型
  const renderer = new marked.Renderer() as unknown as MarkdownRenderer;
  // 安全：AI 输出中的 raw HTML 一律转义显示，防止 XSS
  renderer.html = (token) => escapeHtml(token.text);
  // 代码块：语言徽标 + 内容转义 + 深色样式
  renderer.code = (token) => {
    const lang = (token.lang || '').match(/^\S+/)?.[0] || '';
    const label = lang ? `<span class="ai-code-lang">${escapeHtml(lang)}</span>` : '';
    const body = String(token.text).replace(/\n+$/, '');
    return `<pre>${label}<code class="language-${escapeHtml(lang)}">${escapeHtml(body)}</code></pre>`;
  };
  return (markdownRenderer = renderer);
}

/** Markdown 渲染：marked 库（GFM + 单换行断行 + XSS 防护）；渲染异常降级纯文本，不能打断对话 */
function renderMarkdown(text: string): string {
  if (!text) return '';
  try {
    return marked.parse(text, {
      gfm: true,
      breaks: true, // 单换行 → <br>，AI 流式输出友好
      renderer: getMarkdownRenderer(),
    }) as string;
  } catch {
    // 渲染器异常（如上游 API 变更）不应触发外层请求错误提示，降级显示原始文本
    return escapeHtml(text).replace(/\r?\n/g, '<br>');
  }
}

function scrollBottom() {
  nextTick(() => {
    if (msgBox.value) msgBox.value.scrollTop = msgBox.value.scrollHeight;
  });
}

/** 切换全屏放大：占满视口留 20px 边距，状态持久化，重开面板自动恢复 */
function toggleMaximize() {
  maximized.value = !maximized.value;
  localStorage.setItem('cube-ai-maximized', maximized.value ? '1' : '0');
  scrollBottom();
}

function appendUser(text: string) {
  messages.value.push({ id: ++seq, type: 'user', text, html: '' });
  scrollBottom();
}
function appendAssistant(): Msg {
  messages.value.push({ id: ++seq, type: 'assistant', html: '' });
  scrollBottom();
  // 必须返回数组里的响应式代理：直接返回 push 进去的原始对象，后续 m.html 赋值不会触发视图更新，
  // 表现为整个回复要等流结束才一次性出现（无流式输出）
  return messages.value[messages.value.length - 1];
}

/** 处理工具事件（规范协议：tool_call_start / tool_call_done / tool_call_error，工具编号字段 toolCallId） */
function handleTool(status: 'start' | 'done' | 'error', json: any) {
  const id = json.toolCallId || '';
  const name = json.name || '';
  let card = toolCards.value.find((t) => t.id === id);
  if (!card) {
    card = { id, name, status: 'start' };
    toolCards.value.push(card);
  }
  if (status === 'start') {
    card.name = name || card.name;
    card.status = 'start';
  } else if (status === 'done') {
    card.status = 'done';
    // fill_form 完成 → 表单值交给宿主合并（结果字段 result）
    if (name === 'fill_form' && json.result) {
      try {
        const data = JSON.parse(json.result);
        if (data && data.kind === 'fill_form' && data.values) {
          emit('fill-form', data.values as Record<string, any>);
          // 当前打开的表单弹窗经桥接接收；没有表单接收时不误报“已预填”
          if (applyAiFillValues(data.values)) {
            const names = Object.keys(data.values).join(', ');
            ElMessage.success(t('ai.prefilled', { count: Object.keys(data.values).length, names }));
          }
        }
      } catch {
        /* 解析失败忽略 */
      }
    }
  } else {
    card.status = 'error';
  }
  scrollBottom();
}

/** 序列化脚本执行结果，处理循环引用/函数等无法 JSON 化的值 */
function serializeResult(v: any): string {
  if (v === undefined) return 'undefined';
  if (v === null) return 'null';
  if (typeof v === 'function') return '[Function]';
  if (typeof v === 'symbol' || typeof v === 'bigint') return String(v);
  if (typeof v === 'object') {
    try {
      const s = JSON.stringify(v);
      return s === undefined ? String(v) : s;
    } catch {
      return String(v);
    }
  }
  return JSON.stringify(v);
}

/** 获取浏览器操作回传端点：全局 AI 控制器 OperationResult（统一无区域前缀），所有实体页面共用 */
function getAiOperationUrl(): string {
  return resolveAssetUrl('/Ai/OperationResult');
}

/** 回传浏览器操作结果到全局 AI 控制器，完成等待中的工具调用 */
async function postOperationResult(checkpointId: string, result: string) {
  try {
    await fetch(getAiOperationUrl(), {
      method: 'POST',
      headers: buildAiHeaders(true),
      body: JSON.stringify({ checkpointId, result }),
    });
  } catch {
    // 回传失败忽略，后端会超时自动失败
  }
}

/** 处理后端下发的 run_js 事件：执行脚本并回传结果 */
function handleRunJs(json: any) {
  const checkpointId = json.checkpointId as string;
  const script = (json.script as string) || '';
  let result: string;
  try {
    const fn = new Function(script);
    const v = fn();
    result = JSON.stringify({ ok: true, value: serializeResult(v) });
  } catch (e: any) {
    result = JSON.stringify({ ok: false, error: e?.message || String(e) });
  }
  // 结果过大时截断，避免请求体膨胀
  if (result.length > 8192) result = result.substring(0, 8192);
  postOperationResult(checkpointId, result);
}

/** 发送消息 */
async function send() {
  if (streaming.value) return;
  const text = input.value.trim();
  if (!text) return;
  input.value = '';
  streaming.value = true;

  appendUser(text);
  const am = appendAssistant();
  let full = '';

  // 解析目标页面标识：url 如 'Admin/User' → area='Admin', controller='User'；'User' → area=''
  const urlParts = (props.url || '').split('/');
  const targetController = urlParts[urlParts.length - 1] || '';
  const targetArea = urlParts.length > 1 ? urlParts.slice(0, -1).join('/') : '';

  try {
    // 统一走全局 AI 端点，服务端按 area/controller 解析目标控制器能力（实体数据工具/页面上下文/通用工具）
    const resp = await fetch(resolveAssetUrl('/Ai/AiChat'), {
      method: 'POST',
      headers: buildAiHeaders(true),
      body: JSON.stringify({
        sessionId,
        message: text,
        page: props.page,
        mode: props.mode,
        id: props.id || 0,
        query: props.query || '',
        area: targetArea,
        controller: targetController,
        url: location.pathname,
        think: think.value,
      }),
    });
    if (!resp.ok) {
      let msg = 'HTTP ' + resp.status;
      try {
        const data = await resp.json();
        if (data?.message) msg = data.message;
      } catch {
        /* ignore */
      }
      throw new Error(msg);
    }

    const reader = resp.body!.getReader();
    const decoder = new TextDecoder();
    let buffer = '';
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;
      buffer += decoder.decode(value, { stream: true });
      const lines = buffer.split('\n');
      buffer = lines.pop() || '';
      for (const line of lines) {
        const raw = line.trim();
        if (!raw.startsWith('data: ')) continue;
        let json: any;
        try {
          json = JSON.parse(raw.substring(6));
        } catch {
          continue;
        }
        if (!json) continue;
        if (json.type === 'content_delta') {
          full += json.content || '';
          am.html = renderMarkdown(full);
          scrollBottom();
        } else if (json.type === 'tool_call_start') {
          handleTool('start', json);
        } else if (json.type === 'tool_call_done') {
          handleTool('done', json);
        } else if (json.type === 'tool_call_error') {
          handleTool('error', json);
        } else if (json.type === 'run_js') {
          handleRunJs(json);
        } else if (json.type === 'error') {
          am.html = `<span style="color:#c62828">⚠️ ${json.message || t('ai.callFailed')}</span>`;
          scrollBottom();
        }
        // message_start / message_done / thinking_delta / heartbeat 规范事件无需处理，忽略
      }
    }
  } catch (err: any) {
    am.html = `<span style="color:#c62828">⚠️ ${err?.message || t('ai.requestFailed')}</span><br><small>${t('ai.enableHint')}</small>`;
  } finally {
    // 标记遗留"正在调用"的工具卡片为中断
    for (const c of toolCards.value) {
      if (c.status === 'start') {
        c.status = 'error';
        c.name = c.name + t('ai.interrupted');
      }
    }
    streaming.value = false;
    // AI 回复结束后渲染 Mermaid 图表（流式期间保持源码展示，避免逐字重渲染）
    nextTick(() => renderMermaidBlocks(msgBox.value, mermaidUrl.value));
  }
}

/** 快捷指令 */
function quick(prompt: string) {
  input.value = prompt;
  send();
}

/** 清空会话（仅当前页面，不影响其他页面） */
function clear() {
  messages.value = [];
  toolCards.value = [];
  sessionStorage.removeItem(sessionKey());
  sessionId = loadSessionId();
}

/** 加载 AI 助手配置：开关控制渲染，配色注入 CSS 变量 */
async function loadConfig() {
  try {
    const resp = await fetch(resolveAssetUrl('/Cube/GetAiConfig'), {
      headers: buildAiHeaders(),
    });
    if (!resp.ok) return;
    const json = await resp.json();
    const data = json?.data as Record<string, unknown> | undefined;
    if (!data) return;
    // 后端 JSON 默认 camelCase（aiSwitch/aiPrimaryColor），按统一容错取值，兼容 PascalCase 输出
    enabled.value = !!getValueByKey(data, 'AISwitch');
    const primary = getValueByKey(data, 'AIPrimaryColor');
    const secondary = getValueByKey(data, 'AISecondaryColor');
    const mermaid = getValueByKey(data, 'MermaidUrl');
    if (primary) primaryColor.value = String(primary);
    if (secondary) secondaryColor.value = String(secondary);
    if (mermaid) mermaidUrl.value = String(mermaid);
  } catch {
    // 配置获取失败时保持默认配色，且不显示浮窗（AISwitch 默认关闭）
  }
}
function openFromShell() {
  if (!enabled.value) return;
  visible.value = true;
}

onMounted(() => {
  void loadConfig();
  window.addEventListener('cube-ai-open', openFromShell);
});
onUnmounted(() => window.removeEventListener('cube-ai-open', openFromShell));
</script>

<style scoped>
.ai-assistant {
  position: fixed;
  right: 24px;
  bottom: 24px;
  z-index: 3000;
}
.ai-assistant.panel-open .ai-fab {
  /* 面板打开时隐藏悬浮球，关闭后恢复显示 */
  display: none;
}
.ai-fab {
  width: 52px;
  height: 52px;
  border-radius: 50%;
  background: linear-gradient(135deg, var(--ai-primary) 0%, var(--ai-secondary) 100%);
  box-shadow: 0 4px 14px color-mix(in srgb, var(--ai-primary) 50%, transparent);
  display: flex;
  align-items: center;
  justify-content: center;
  cursor: pointer;
  transition: transform 0.2s;
}
.ai-fab:hover {
  transform: scale(1.08);
}
.ai-panel {
  position: absolute;
  right: 0;
  bottom: 64px;
  width: 460px;
  height: 70vh;
  min-height: 400px;
  background: var(--el-bg-color);
  border-radius: 12px;
  box-shadow: 0 8px 30px color-mix(in srgb, var(--el-color-black) 18%, transparent);
  display: flex;
  flex-direction: column;
  overflow: hidden;
}
.ai-assistant.panel-open .ai-panel {
  /* 面板打开时下沉到悬浮球位置，多占约 64px 高度 */
  bottom: 0;
}
.ai-panel.maximized {
  /* 全屏放大态：占满视口留 20px 边距 */
  position: fixed;
  left: 20px;
  top: 20px;
  right: 20px;
  bottom: 20px;
  width: auto;
  height: auto;
  border-radius: 12px;
}
.ai-panel-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 10px 14px;
  background: linear-gradient(135deg, var(--ai-primary) 0%, var(--ai-secondary) 100%);
  color: var(--el-color-white);
  font-weight: 600;
}
.ai-panel-header .el-button {
  color: var(--el-color-white);
}
.ai-messages {
  flex: 1;
  overflow-y: auto;
  padding: 14px;
}
.ai-welcome {
  color: var(--el-text-color-regular);
  font-size: 13px;
}
.ai-welcome p {
  margin: 0 0 10px;
}
.ai-quick {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}
.ai-msg {
  margin-bottom: 10px;
  display: flex;
}
/* 用户/AI 消息气泡满宽，仅靠颜色区分，避免左右留白浪费 */
.ai-msg .ai-bubble {
  width: 100%;
  padding: 8px 12px;
  border-radius: 10px;
  font-size: 13px;
  line-height: 1.6;
  word-break: break-word;
}
.ai-user .ai-bubble {
  background: var(--ai-primary);
  color: var(--el-color-white);
  border-top-right-radius: 2px;
}
.ai-assistant .ai-bubble {
  background: var(--el-fill-color);
  color: var(--el-text-color-primary);
  border-top-left-radius: 2px;
}
.ai-assistant .ai-bubble :deep(h1), .ai-assistant .ai-bubble :deep(h2), .ai-assistant .ai-bubble :deep(h3), .ai-assistant .ai-bubble :deep(h4) {
  margin: 8px 0 4px;
}
.ai-assistant .ai-bubble :deep(p) {
  margin: 4px 0;
}
.ai-assistant .ai-bubble :deep(code) {
  background: var(--el-fill-color-darker);
  padding: 1px 4px;
  border-radius: 3px;
  font-family: Consolas, Monaco, 'Courier New', monospace;
  font-size: 90%;
}
.ai-assistant .ai-bubble :deep(pre) {
  background: color-mix(in srgb, var(--el-color-black) 88%, transparent);
  color: color-mix(in srgb, var(--el-color-white) 83%, transparent);
  padding: 10px 12px;
  border-radius: 6px;
  overflow-x: auto;
  margin: 6px 0;
  position: relative;
}
.ai-assistant .ai-bubble :deep(pre code) {
  background: none;
  padding: 0;
  color: inherit;
  font-size: 90%;
}
.ai-assistant .ai-bubble :deep(.ai-mermaid) {
  overflow-x: auto;
  margin: 6px 0;
}
.ai-assistant .ai-bubble :deep(.ai-mermaid svg) {
  max-width: 100%;
  height: auto;
  display: block;
}
.ai-assistant .ai-bubble :deep(.ai-mermaid details) {
  margin-top: 6px;
}
.ai-assistant .ai-bubble :deep(.ai-mermaid summary) {
  cursor: pointer;
  color: var(--el-text-color-secondary);
  font-size: 12px;
  user-select: none;
}
.ai-assistant .ai-bubble :deep(.ai-code-lang) {
  position: absolute;
  top: 4px;
  right: 8px;
  font-size: 10px;
  color: var(--el-text-color-secondary);
  text-transform: uppercase;
  user-select: none;
}
.ai-assistant .ai-bubble :deep(table) {
  border-collapse: collapse;
  width: 100%;
  margin: 6px 0;
}
.ai-assistant .ai-bubble :deep(th),
.ai-assistant .ai-bubble :deep(td) {
  border: 1px solid var(--el-border-color);
  padding: 4px 6px;
  font-size: 12px;
}
.ai-assistant .ai-bubble :deep(th) {
  background: var(--el-fill-color-light);
}
.ai-assistant .ai-bubble :deep(a) {
  color: var(--ai-primary);
  text-decoration: underline;
}
.ai-assistant .ai-bubble :deep(hr) {
  border: none;
  border-top: 1px solid var(--el-border-color-lighter);
  margin: 8px 0;
}
.ai-assistant .ai-bubble :deep(ul),
.ai-assistant .ai-bubble :deep(ol) {
  padding-left: 18px;
  margin: 4px 0;
}
.ai-assistant .ai-bubble :deep(li) {
  margin: 2px 0;
}
.ai-assistant .ai-bubble :deep(input[type='checkbox']) {
  margin-right: 4px;
}
.ai-assistant .ai-bubble :deep(blockquote) {
  border-left: 3px solid var(--ai-primary);
  margin: 6px 0;
  padding: 4px 10px;
  background: color-mix(in srgb, var(--ai-primary) 6%, var(--el-color-white));
  color: var(--el-text-color-regular);
}
.ai-tool {
  font-size: 12px;
  color: var(--el-text-color-regular);
  background: var(--el-fill-color-lighter);
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
  padding: 6px 10px;
  margin-bottom: 6px;
}
.ai-tool-done {
  color: var(--el-color-success-dark-2);
  border-color: var(--el-color-success-light-7);
  background: var(--el-color-success-light-9);
}
.ai-tool-error {
  color: var(--el-color-danger-dark-2);
  border-color: var(--el-color-danger-light-7);
  background: var(--el-color-danger-light-9);
}
.ai-panel-footer {
  display: flex;
  align-items: flex-end;
  gap: 8px;
  padding: 10px 12px;
  border-top: 1px solid var(--el-border-color-lighter);
}
.ai-think {
  flex-shrink: 0;
  padding-bottom: 6px;
  font-size: 12px;
  color: var(--el-text-color-regular);
}
.ai-panel-footer .el-textarea {
  flex: 1;
}
.ai-fade-enter-active,
.ai-fade-leave-active {
  transition: opacity 0.2s, transform 0.2s;
}
.ai-fade-enter-from,
.ai-fade-leave-to {
  opacity: 0;
  transform: translateY(10px);
}
</style>
