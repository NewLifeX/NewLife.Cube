<script setup lang="ts">
/**
 * 工作台欢迎条
 *
 * 主题渐变 + 山水氛围图形承载问候、日期与工作台操作入口。
 * 布局编辑态就在原地展开保存 / 恢复默认，不改变页面位置。
 */
import { useI18n } from 'vue-i18n';
import { ArrowDown, ArrowUp, Check, Operation, Refresh, RefreshLeft, Sunny } from '@element-plus/icons-vue';
import { FOCUS_OVERVIEW_IDS } from '../../composables/useFocusMode';

defineOptions({ name: 'WorkbenchHero' });

interface Props {
  /** 问候语，如「下午好」 */
  greeting: string;
  /** 当前用户显示名 */
  displayName: string;
  /** 已格式化的长日期 */
  today: string;
  /** 欢迎副标题 */
  subtitle: string;
  /** 是否处于布局编辑态 */
  editing: boolean;
  /** 是否正在保存 / 重置布局 */
  saving: boolean;
  /** 是否有未保存的布局改动 */
  dirty: boolean;
  /** 是否正在刷新聚合数据 */
  loading: boolean;
  /** 是否处于专注态：欢迎文案与装饰收起，只保留操作条 */
  focusActive: boolean;
  /** 专注按钮 aria-controls 指向的概览区容器 id 列表 */
  overviewControls?: string;
}

withDefaults(defineProps<Props>(), { overviewControls: undefined });

const emit = defineEmits<{
  'toggle-edit': [];
  save: [];
  reset: [];
  refresh: [];
  'toggle-focus': [];
}>();

const { t } = useI18n();
</script>

<template>
  <section class="wb-hero" :class="{ 'wb-hero--focus': focusActive }" data-cy="workbench-banner">
    <svg
      v-show="!focusActive"
      class="wb-hero-scene"
      viewBox="0 0 560 140"
      preserveAspectRatio="xMidYMax slice"
      aria-hidden="true"
    >
      <circle class="wb-hero-sun" cx="430" cy="38" r="38" />
      <path
        d="M180 140c58-30 90-40 131-24 39 15 59 25 95 15 43-12 69-48 113-44 28 3 43 26 70 27 21 1 38-9 60-23v49H180Z"
        fill="currentColor"
        opacity=".08"
      />
      <path
        d="M270 140c46-23 81-31 117-16 35 14 59 20 96 6 33-13 56-30 88-24 23 4 37 17 54 17 17 0 34-9 52-22v39H270Z"
        fill="currentColor"
        opacity=".07"
      />
      <g fill="none" stroke="currentColor" stroke-width="1" opacity=".13">
        <path d="M230 114c54-22 93-26 130-12 36 13 61 16 100 2 31-11 57-25 99-26" />
        <path d="M250 132c54-17 91-21 128-8 35 12 66 12 104-1 30-11 58-20 94-24" />
      </g>
    </svg>

    <div v-show="!focusActive" :id="FOCUS_OVERVIEW_IDS.workbenchHero" class="wb-hero-copy">
      <div class="wb-hero-date">
        <el-icon :size="13" aria-hidden="true"><Sunny /></el-icon>
        <span>{{ today }}</span>
      </div>
      <h1>{{ greeting }}，{{ displayName }}</h1>
      <p>{{ subtitle }}</p>
    </div>

    <div class="wb-hero-actions">
      <button
        type="button"
        class="wb-hero-btn wb-hero-focus-btn"
        :class="{ 'is-focus': focusActive }"
        data-cy="workbench-focus-toggle"
        :aria-expanded="!focusActive"
        :aria-controls="overviewControls"
        :title="t('focus.toggleHint')"
        @click="emit('toggle-focus')"
      >
        <el-icon :size="13" aria-hidden="true">
          <ArrowDown v-if="focusActive" />
          <ArrowUp v-else />
        </el-icon>
        <span>{{ focusActive ? t('focus.expandOverview') : t('focus.collapseOverview') }}</span>
      </button>

      <el-button
        class="wb-hero-btn"
        :aria-pressed="editing"
        data-cy="workbench-layout-toggle"
        @click="emit('toggle-edit')"
      >
        <el-icon :size="13" aria-hidden="true"><Operation /></el-icon>
        <span>{{ editing ? t('workbench.finishLayout') : t('workbench.editLayout') }}</span>
      </el-button>

      <template v-if="editing">
        <el-button
          class="wb-hero-btn wb-hero-btn--strong"
          :loading="saving"
          :disabled="!dirty"
          data-cy="workbench-layout-save"
          @click="emit('save')"
        >
          <el-icon v-if="!saving" :size="13" aria-hidden="true"><Check /></el-icon>
          <span>{{ t('workbench.saveLayout') }}</span>
        </el-button>
        <el-button
          class="wb-hero-btn"
          :loading="saving"
          data-cy="workbench-layout-reset"
          @click="emit('reset')"
        >
          <el-icon v-if="!saving" :size="13" aria-hidden="true"><RefreshLeft /></el-icon>
          <span>{{ t('workbench.resetLayout') }}</span>
        </el-button>
      </template>

      <el-button
        class="wb-hero-btn wb-hero-btn--icon"
        :loading="loading"
        :aria-label="t('grid.refresh')"
        :title="t('grid.refresh')"
        data-cy="workbench-refresh"
        @click="emit('refresh')"
      >
        <el-icon v-if="!loading" :size="14" aria-hidden="true"><Refresh /></el-icon>
      </el-button>
    </div>
  </section>
</template>

<style lang="scss" scoped>
.wb-hero {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 22px;
  min-height: 116px;
  padding: 18px 24px;
  overflow: hidden;
  border-radius: 18px;
  background: var(--wb-hero-gradient);
  color: var(--wb-hero-text);
  box-shadow: var(--wb-shadow-card);
  box-sizing: border-box;
}

.wb-hero--focus {
  justify-content: flex-end;
  gap: 8px;
  min-height: 0;
  padding: 8px 12px;
  border-radius: 12px;
}

.wb-hero-scene {
  position: absolute;
  top: 0;
  right: 0;
  width: 47%;
  height: 100%;
  color: var(--wb-hero-text);
  pointer-events: none;
}

.wb-hero-sun {
  fill: var(--wb-hero-sun);
  opacity: 0.22;
}

.wb-hero-copy {
  position: relative;
  z-index: 1;
  min-width: 0;
}

.wb-hero-date {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  margin-bottom: 6px;
  color: var(--wb-hero-muted);
  font-size: 11px;
  letter-spacing: 0.035em;
}

.wb-hero-copy h1 {
  margin: 0 0 5px;
  color: var(--wb-hero-text);
  font-size: 26px;
  font-weight: 600;
  line-height: 1.25;
  letter-spacing: 0.015em;
  overflow-wrap: anywhere;
}

.wb-hero-copy p {
  margin: 0;
  color: var(--wb-hero-muted);
  font-size: 12px;
  line-height: 1.6;
  letter-spacing: 0.015em;
}

.wb-hero-actions {
  position: relative;
  z-index: 1;
  display: flex;
  flex: none;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 7px;
}

.wb-hero-btn {
  height: 34px;
  margin: 0;
  padding: 0 11px;
  border-radius: 9px;
  font-size: 12px;
  font-weight: 500;
  backdrop-filter: blur(8px);

  --el-button-text-color: var(--wb-hero-text);
  --el-button-bg-color: color-mix(in srgb, var(--wb-hero-text) 10%, transparent);
  --el-button-border-color: color-mix(in srgb, var(--wb-hero-text) 20%, transparent);
  --el-button-hover-text-color: var(--wb-hero-text);
  --el-button-hover-bg-color: color-mix(in srgb, var(--wb-hero-text) 20%, transparent);
  --el-button-hover-border-color: color-mix(in srgb, var(--wb-hero-text) 32%, transparent);
  --el-button-active-text-color: var(--wb-hero-text);
  --el-button-active-bg-color: color-mix(in srgb, var(--wb-hero-text) 24%, transparent);
  --el-button-active-border-color: color-mix(in srgb, var(--wb-hero-text) 36%, transparent);
  --el-button-disabled-text-color: color-mix(in srgb, var(--wb-hero-text) 55%, transparent);
  --el-button-disabled-bg-color: color-mix(in srgb, var(--wb-hero-text) 6%, transparent);
  --el-button-disabled-border-color: color-mix(in srgb, var(--wb-hero-text) 12%, transparent);

  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.wb-hero-focus-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 5px;
  box-sizing: border-box;
  border: 1px solid color-mix(in srgb, var(--wb-hero-text) 20%, transparent);
  background: color-mix(in srgb, var(--wb-hero-text) 10%, transparent);
  color: var(--wb-hero-text);
  font-family: inherit;
  line-height: 1.2;
  white-space: nowrap;
  cursor: pointer;
  transition:
    background-color 0.15s,
    border-color 0.15s;
}

.wb-hero-focus-btn:hover,
.wb-hero-focus-btn.is-focus {
  border-color: color-mix(in srgb, var(--wb-hero-text) 32%, transparent);
  background: color-mix(in srgb, var(--wb-hero-text) 20%, transparent);
}

.wb-hero-focus-btn:focus-visible {
  outline: 2px solid var(--wb-hero-text);
  outline-offset: 2px;
}

.wb-hero-btn--strong {
  --el-button-text-color: var(--wb-tooltip-bg);
  --el-button-bg-color: color-mix(in srgb, var(--wb-hero-text) 92%, transparent);
  --el-button-border-color: transparent;
  --el-button-hover-text-color: var(--wb-tooltip-bg);
  --el-button-hover-bg-color: var(--wb-hero-text);
  --el-button-hover-border-color: transparent;
  --el-button-active-text-color: var(--wb-tooltip-bg);
  --el-button-active-bg-color: color-mix(in srgb, var(--wb-hero-text) 86%, transparent);
  --el-button-disabled-text-color: color-mix(in srgb, var(--wb-hero-text) 55%, transparent);
  --el-button-disabled-bg-color: color-mix(in srgb, var(--wb-hero-text) 10%, transparent);
  --el-button-disabled-border-color: transparent;
}

.wb-hero-btn--icon {
  width: 34px;
  padding: 0;
}

@media (max-width: 760px) {
  .wb-hero {
    flex-direction: column;
    align-items: flex-start;
    gap: 13px;
    min-height: 116px;
    padding: 19px 17px;
  }

  .wb-hero-scene {
    width: 85%;
  }

  .wb-hero-copy h1 {
    font-size: 23px;
  }

  .wb-hero-actions {
    width: 100%;
  }

  .wb-hero-btn {
    flex: 1 1 112px;
    justify-content: center;
  }

  .wb-hero-btn--icon {
    flex: 0 0 34px;
  }

  .wb-hero--focus {
    flex-direction: row;
    align-items: center;
    gap: 6px;
    padding: 8px 10px;
  }

  .wb-hero--focus .wb-hero-actions {
    width: 100%;
    justify-content: flex-end;
  }

  .wb-hero--focus .wb-hero-btn {
    flex: 0 1 auto;
  }

  .wb-hero--focus .wb-hero-btn--icon {
    flex: 0 0 34px;
  }
}
</style>
