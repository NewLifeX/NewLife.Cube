/**
 * 读取站点 AI 开关，供壳层入口与工作台共用。
 * 与 AiAssistant 同一接口 `/Cube/GetAiConfig`；默认关闭，配置失败时保持关闭。
 */
import { onMounted, ref, type Ref } from 'vue';
import { getConfig } from '../configure';
import { getCurrentLanguage } from '../i18n';
import { getAccessToken } from '../utils/token';
import { getValueByKey, resolveAssetUrl } from '../utils/url';

const enabled = ref(false);
let started = false;

function buildAiHeaders(): Record<string, string> {
  const cfg = getConfig().request.additionalRequestHeaders;
  const extra = !cfg ? {} : typeof cfg === 'function' ? cfg() : cfg;
  const headers: Record<string, string> = { 'Accept-Language': getCurrentLanguage(), ...extra };
  const token = getAccessToken();
  if (token) headers.Authorization = `bearer ${token}`;
  return headers;
}

async function loadAiEnabled(): Promise<void> {
  if (started) return;
  started = true;
  try {
    const resp = await fetch(resolveAssetUrl('/Cube/GetAiConfig'), {
      headers: buildAiHeaders(),
    });
    if (!resp.ok) return;
    const json = await resp.json();
    const data = json?.data as Record<string, unknown> | undefined;
    if (!data) return;
    enabled.value = !!getValueByKey(data, 'AISwitch');
  } catch {
    enabled.value = false;
  }
}

/** 测试用：重置模块级开关，避免用例互相污染 */
export function resetAiEnabledForTests(): void {
  started = false;
  enabled.value = false;
}

export function useAiEnabled(): Ref<boolean> {
  onMounted(() => {
    void loadAiEnabled();
  });
  return enabled;
}
