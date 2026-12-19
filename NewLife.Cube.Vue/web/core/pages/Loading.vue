<script setup lang="ts">
/** 加载状态页：首次打开用骨架屏占位，避免页面跳动（与状态卡片同一视觉语言） */
import { useI18n } from 'vue-i18n';
import { installStatusMessages } from './statusPage.messages';

defineOptions({ name: 'PageLoading' });

installStatusMessages();

const { t } = useI18n();
</script>

<template>
  <div class="loading-page" role="status" aria-live="polite" aria-busy="true" data-cy="page-loading">
    <article class="loading-card">
      <div class="loading-art" aria-hidden="true">
        <span class="skeleton skeleton--title" />
        <span class="skeleton skeleton--line" />
        <span class="skeleton skeleton--line skeleton--short" />
        <span class="skeleton skeleton--row" />
        <span class="skeleton skeleton--row" />
        <span class="skeleton skeleton--row" />
      </div>
      <div class="loading-copy">
        <p class="loading-kicker">{{ t('statusPage.loading.kicker') }}</p>
        <h1 class="loading-title">{{ t('statusPage.loading.title') }}</h1>
        <p class="loading-desc">{{ t('statusPage.loading.desc') }}</p>
      </div>
      <p class="loading-tip">
        <span class="loading-spinner" aria-hidden="true" />
        {{ t('statusPage.loading.tip') }}
      </p>
    </article>
  </div>
</template>

<style lang="scss" scoped>
.loading-page {
  display: flex;
  align-items: center;
  justify-content: center;
  box-sizing: border-box;
  min-height: 100vh;
  padding: 32px 20px;
  background: var(--el-bg-color-page);
  color: var(--el-text-color-primary);
}

.loading-card {
  width: min(100%, 620px);
  box-sizing: border-box;
  padding: 30px 32px 26px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 16px;
  background: var(--el-bg-color-overlay);
  box-shadow: var(--wb-shadow-card);
}

.loading-art {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-bottom: 18px;
}

.skeleton {
  display: block;
  border-radius: 4px;
  background: linear-gradient(
    90deg,
    var(--el-fill-color-dark) 0%,
    var(--el-fill-color-light) 45%,
    var(--el-fill-color-dark) 100%
  );
  background-size: 200% 100%;
  animation: loading-shift 1.9s linear infinite;
}

.skeleton--title {
  width: 33%;
  height: 10px;
  margin-bottom: 2px;
}

.skeleton--line {
  width: 82%;
  height: 7px;
}

.skeleton--short {
  width: 54%;
  margin-bottom: 4px;
}

.skeleton--row {
  width: 100%;
  height: 26px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 6px;
}

.loading-kicker {
  margin: 0 0 4px;
  color: var(--el-color-primary);
  font-size: 12px;
  font-weight: 600;
  letter-spacing: 0.08em;
}

.loading-title {
  margin: 0 0 8px;
  font-size: 23px;
  font-weight: 650;
  line-height: 1.35;
  letter-spacing: -0.01em;
}

.loading-desc {
  margin: 0 0 18px;
  color: var(--el-text-color-secondary);
  font-size: 13.5px;
  line-height: 1.75;
}

.loading-tip {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  margin: 0;
  color: var(--el-text-color-secondary);
  font-size: 12.5px;
}

.loading-spinner {
  display: inline-block;
  width: 13px;
  height: 13px;
  border: 1.5px solid var(--el-border-color-darker);
  border-top-color: var(--el-color-primary);
  border-radius: 50%;
  animation: loading-spin 1s linear infinite;
}

@keyframes loading-shift {
  0% {
    background-position: 200% 0;
  }
  100% {
    background-position: -200% 0;
  }
}

@keyframes loading-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 760px) {
  .loading-card {
    padding: 24px 20px 22px;
  }

  .loading-title {
    font-size: 20px;
  }
}
</style>
