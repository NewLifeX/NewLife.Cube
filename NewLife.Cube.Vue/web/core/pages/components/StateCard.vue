<script setup lang="ts">
/**
 * 状态页共享卡片：错误码水印、解释文案、可复制错误编号与操作出口。
 *
 * 供 PageUnauthorized（401 / ?status=403）与 PageNotFound（404）复用；
 * 错误编号只展示调用方传入的真实 traceId，不生成占位编号。
 */
import { ref, type Component } from 'vue';
import { useI18n } from 'vue-i18n';
import { ElMessage } from 'element-plus';
import { copyTextToClipboard } from '../statePage.logic';
import { installStatusMessages } from '../statusPage.messages';

defineOptions({ name: 'StateCard' });

installStatusMessages();

interface Props {
  /** 状态码（401 / 403 / 404） */
  code: string;
  /** 主标题上方的小标签 */
  kicker: string;
  title: string;
  description: string;
  /** 主图标（@element-plus/icons-vue 组件） */
  icon: Component;
  /** 语义色调，仅影响图标 / 水印 / 光斑 */
  tone?: 'primary' | 'warning' | 'danger';
  /** 可复制的错误编号（真实 traceId；空则不展示） */
  errorCode?: string;
  /** 是否铺满整屏（无布局壳的页面） */
  fullscreen?: boolean;
}

const props = withDefaults(defineProps<Props>(), {
  tone: 'primary',
  errorCode: '',
  fullscreen: false,
});

const { t } = useI18n();
const copyState = ref<'idle' | 'copied' | 'failed'>('idle');

async function copyErrorCode(): Promise<void> {
  if (!props.errorCode) return;
  const ok = await copyTextToClipboard(props.errorCode);
  copyState.value = ok ? 'copied' : 'failed';
  if (ok) ElMessage.success(t('statusPage.copied'));
  else ElMessage.warning(t('statusPage.copyFailed'));
}
</script>

<template>
  <div class="state-page" :class="{ 'is-fullscreen': fullscreen, 'page-not-found': code === '404' }">
    <article class="state-card" :class="`tone-${tone}`">
      <header class="state-card-head">
        <span class="state-icon status-badge" aria-hidden="true">
          <el-icon><component :is="icon" /></el-icon>
        </span>
        <span class="state-code status-code" aria-hidden="true">{{ code }}</span>
      </header>

      <div class="state-copy">
        <p class="state-kicker">{{ kicker }}</p>
        <h1 class="state-title title">{{ title }}</h1>
        <p class="state-desc desc">{{ description }}</p>
      </div>

      <slot />

      <div v-if="errorCode" class="state-error">
        <span class="state-error-label">{{ t('statusPage.errorCode') }}</span>
        <code>{{ errorCode }}</code>
        <button
          type="button"
          class="state-copy-btn"
          data-testid="state-copy-code"
          :aria-label="`${t('common.copy')} ${t('statusPage.errorCode')} ${errorCode}`"
          @click="copyErrorCode"
        >
          {{ t('common.copy') }}
        </button>
        <span class="state-copy-state" aria-live="polite">
          {{ copyState === 'copied' ? t('statusPage.copied') : copyState === 'failed' ? t('statusPage.copyFailed') : '' }}
        </span>
      </div>

      <div v-if="$slots.actions" class="state-actions">
        <slot name="actions" />
      </div>
    </article>
  </div>
</template>

<style lang="scss" scoped>
.state-page {
  display: flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  min-height: 60vh;
  padding: 32px 20px;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
}

.state-page.is-fullscreen {
  min-height: 100vh;
}

.state-card {
  position: relative;
  width: min(100%, 620px);
  box-sizing: border-box;
  overflow: hidden;
  padding: 30px 32px 28px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-shadow-card);
}

.state-card::after {
  content: '';
  position: absolute;
  top: -130px;
  right: -100px;
  width: 270px;
  height: 270px;
  border-radius: 50%;
  background: radial-gradient(
    circle,
    color-mix(in srgb, var(--el-color-primary) 14%, transparent) 0%,
    transparent 69%
  );
  pointer-events: none;
}

.state-card.tone-warning::after {
  background: radial-gradient(
    circle,
    color-mix(in srgb, var(--el-color-warning) 16%, transparent) 0%,
    transparent 69%
  );
}

.state-card.tone-danger::after {
  background: radial-gradient(
    circle,
    color-mix(in srgb, var(--el-color-danger) 14%, transparent) 0%,
    transparent 69%
  );
}

.state-card-head {
  position: relative;
  z-index: 1;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 14px;
}

.state-icon {
  display: grid;
  place-items: center;
  width: 46px;
  height: 46px;
  border-radius: 13px;
  background: var(--el-color-primary-light-9);
  color: var(--el-color-primary);
  font-size: 23px;
}

.tone-warning .state-icon {
  background: color-mix(in srgb, var(--el-color-warning) 14%, transparent);
  color: var(--el-color-warning);
}

.tone-danger .state-icon {
  background: color-mix(in srgb, var(--el-color-danger) 12%, transparent);
  color: var(--el-color-danger);
}

.state-code {
  color: var(--el-color-primary);
  font-size: 54px;
  font-weight: 700;
  line-height: 1;
  letter-spacing: -0.05em;
  opacity: 0.1;
  font-variant-numeric: tabular-nums;
}

.tone-warning .state-code {
  color: var(--el-color-warning);
}

.tone-danger .state-code {
  color: var(--el-color-danger);
}

.state-copy {
  position: relative;
  z-index: 1;
}

.state-kicker {
  margin: 0 0 4px;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 600;
  letter-spacing: 0.08em;
}

.state-title {
  margin: 0 0 8px;
  color: var(--el-text-color-primary);
  font-size: 23px;
  font-weight: 650;
  line-height: 1.35;
  letter-spacing: -0.01em;
}

.state-desc {
  margin: 0 0 16px;
  color: var(--el-text-color-secondary);
  font-size: 13.5px;
  line-height: 1.75;
}

.state-error {
  position: relative;
  z-index: 1;
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 8px;
  margin-top: 4px;
  padding: 9px 11px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 9px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-secondary);
  font-size: 12px;
}

.state-error code {
  padding: 2px 6px;
  border: 1px solid var(--el-border-color);
  border-radius: 5px;
  background: var(--el-bg-color-overlay);
  color: var(--el-text-color-regular);
  font-family: ui-monospace, SFMono-Regular, Menlo, Consolas, monospace;
  font-size: 12px;
  word-break: break-all;
}

.state-copy-btn {
  padding: 0 2px;
  border: 0;
  background: transparent;
  color: var(--el-color-primary);
  font: inherit;
  font-weight: 550;
  cursor: pointer;
}

.state-copy-btn:hover {
  text-decoration: underline;
}

.state-copy-state {
  color: var(--el-text-color-placeholder);
}

.state-actions {
  position: relative;
  z-index: 1;
  display: flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 10px;
  margin-top: 22px;
}

@media (max-width: 760px) {
  .state-card {
    padding: 24px 20px 22px;
  }

  .state-code {
    font-size: 44px;
  }

  .state-title {
    font-size: 20px;
  }
}
</style>
