<script setup lang="ts">
/**
 * 外观抽屉：六套主题气质 × 浅色/深色 + 舒适/紧凑密度。
 * 只写用户本机偏好，不改变布局，也不覆盖管理员的站点设置。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import { Check, Close, Moon, Sunny } from '@element-plus/icons-vue';
import { THEME_FAMILIES, useTheme, type ThemeFamily, type ThemeMode } from '../../composables/useTheme';
import { useSkinDensity, type SkinDensity } from '../../composables/useSkinDensity';
import { useVueShell } from './composables/useVueShell';

defineOptions({ name: 'AppearanceDrawer' });

const { t } = useI18n();
const { appearanceOpen, closeAppearance } = useVueShell();
const { currentFamily, currentMode, switchTheme, setMode, resetAppearance } = useTheme();
const { skinDensity, setSkinDensity } = useSkinDensity();

const themeOptions = computed(() => THEME_FAMILIES.map((id) => ({ id, recommended: id === 'qinglan' })));

const modeOptions: { id: ThemeMode; icon: typeof Sunny }[] = [
  { id: 'light', icon: Sunny },
  { id: 'dark', icon: Moon },
];

const densityOptions: { id: SkinDensity; rows: number[]; descKey: string }[] = [
  { id: 'comfortable', rows: [6, 13, 20], descKey: 'appearance.densityComfortableDesc' },
  { id: 'compact', rows: [8, 12, 16], descKey: 'appearance.densityCompactDesc' },
];

const currentLabel = computed(() => {
  const modeLabel = t(`appearance.${currentMode.value}`);
  const densityLabel = t(`appearance.density${skinDensity.value === 'compact' ? 'Compact' : 'Comfortable'}`);
  return `${t(`theme.${currentFamily.value}`)} · ${modeLabel} · ${densityLabel}`;
});

function selectFamily(family: ThemeFamily) {
  void switchTheme(family);
}

function selectMode(mode: ThemeMode) {
  setMode(mode);
}

function selectDensity(density: SkinDensity) {
  setSkinDensity(density);
}

function reset() {
  resetAppearance();
  setSkinDensity('comfortable');
}
</script>

<template>
  <el-drawer
    v-model="appearanceOpen"
    direction="rtl"
    size="388px"
    :with-header="false"
    append-to-body
    class="appearance-drawer"
    :aria-label="t('appearance.trigger')"
  >
    <div class="appearance-panel" data-testid="appearance-drawer">
      <header class="ap-head">
        <div>
          <span class="ap-kicker">{{ t('appearance.trigger') }}</span>
          <h2>{{ t('appearance.title') }}</h2>
          <p>{{ t('appearance.subtitle') }}</p>
        </div>
        <button type="button" class="ap-close" :aria-label="t('appearance.close')" @click="closeAppearance">
          <el-icon><Close /></el-icon>
        </button>
      </header>

      <div class="ap-body">
        <section class="ap-section">
          <div class="ap-section-head">
            <h3>{{ t('appearance.theme') }}</h3>
            <span>{{ t('appearance.themeHint') }}</span>
          </div>
          <div class="ap-theme-grid">
            <button
              v-for="item in themeOptions"
              :key="item.id"
              type="button"
              class="ap-theme-card"
              :class="{ active: currentFamily === item.id }"
              :aria-pressed="currentFamily === item.id"
              :data-testid="`theme-${item.id}`"
              @click="selectFamily(item.id)"
            >
              <span class="ap-preview theme-preview" :data-preview-family="item.id" aria-hidden="true">
                <i class="ap-pv-side"></i>
                <span class="ap-pv-main"><i class="ap-pv-top"></i><i class="ap-pv-line"></i><i class="ap-pv-block"></i></span>
                <b class="ap-check"><el-icon><Check /></el-icon></b>
              </span>
              <span class="ap-theme-name">
                {{ t(`theme.${item.id}`) }}
                <em v-if="item.recommended">{{ t('appearance.recommended') }}</em>
              </span>
              <span class="ap-theme-desc">{{ t(`theme.${item.id}Desc`) }}</span>
            </button>
          </div>
        </section>

        <section class="ap-section">
          <div class="ap-section-head">
            <h3>{{ t('appearance.mode') }}</h3>
            <span>{{ t('appearance.modeHint') }}</span>
          </div>
          <div class="ap-choice-grid">
            <button
              v-for="item in modeOptions"
              :key="item.id"
              type="button"
              class="ap-choice"
              :class="{ active: currentMode === item.id }"
              :aria-pressed="currentMode === item.id"
              :data-testid="`mode-${item.id}`"
              @click="selectMode(item.id)"
            >
              <span class="ap-choice-icon"><el-icon><component :is="item.icon" /></el-icon></span>
              <span class="ap-choice-text">
                <strong>{{ t(`appearance.${item.id}`) }}</strong>
                <small>{{ t(`appearance.${item.id}Desc`) }}</small>
              </span>
              <span class="ap-choice-check"><el-icon><Check /></el-icon></span>
            </button>
          </div>
        </section>

        <section class="ap-section">
          <div class="ap-section-head">
            <h3>{{ t('appearance.density') }}</h3>
            <span>{{ t('appearance.densityHint') }}</span>
          </div>
          <div class="ap-choice-grid">
            <button
              v-for="item in densityOptions"
              :key="item.id"
              type="button"
              class="ap-choice ap-density-choice"
              :class="{ active: skinDensity === item.id }"
              :aria-pressed="skinDensity === item.id"
              :data-testid="`density-${item.id}`"
              @click="selectDensity(item.id)"
            >
              <span class="ap-choice-icon ap-rows-icon" aria-hidden="true">
                <i v-for="line in item.rows" :key="line" :style="{ top: `${line}px` }"></i>
              </span>
              <span class="ap-choice-text">
                <strong>{{ t(`appearance.density${item.id === 'compact' ? 'Compact' : 'Comfortable'}`) }}</strong>
                <small>{{ t(item.descKey) }}</small>
              </span>
            </button>
          </div>
        </section>

        <div class="ap-note">
          <span class="ap-note-mark" aria-hidden="true">i</span>
          <p>{{ t('appearance.note') }}</p>
        </div>
      </div>

      <footer class="ap-foot">
        <span>{{ t('appearance.current') }} {{ currentLabel }}</span>
        <button type="button" class="ap-reset" data-testid="appearance-reset" @click="reset">
          {{ t('appearance.reset') }}
        </button>
      </footer>
    </div>
  </el-drawer>
</template>

<style lang="scss">
/* Drawer 使用 Teleport 挂载，需全局选择器；仅本组件拥有 .appearance-drawer 前缀。 */
.appearance-drawer {
  border-radius: 22px 0 0 22px;
  overflow: hidden;
  background: var(--el-bg-color);

  .el-drawer__body {
    padding: 0;
    overflow: hidden;
  }
}

@media (max-width: 760px) {
  .appearance-drawer {
    width: 100% !important;
    border-radius: 0;
  }
}
</style>

<style scoped lang="scss">
.appearance-panel {
  display: flex;
  flex-direction: column;
  height: 100%;
  min-height: 0;
  color: var(--el-text-color-primary);
}

.ap-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding: 22px 22px 12px;

  .ap-kicker {
    display: block;
    margin-bottom: 7px;
    color: var(--el-text-color-secondary);
    font-size: 12px;
    font-weight: 500;
  }

  h2 {
    margin: 0 0 7px;
    font-size: 21px;
    font-weight: 600;
    line-height: 1.3;
    letter-spacing: -0.015em;
  }

  p {
    margin: 0;
    color: var(--el-text-color-secondary);
    font-size: 12px;
    line-height: 1.65;
  }
}

.ap-close {
  display: grid;
  place-items: center;
  width: 30px;
  height: 30px;
  flex: none;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--el-text-color-secondary);
  cursor: pointer;
  font-size: 17px;

  &:hover {
    background: var(--el-fill-color-light);
    color: var(--el-text-color-primary);
  }
}

.ap-body {
  flex: 1;
  min-height: 0;
  overflow-y: auto;
  padding: 6px 22px 16px;
}

.ap-section {
  margin-top: 18px;

  &:first-child {
    margin-top: 6px;
  }
}

.ap-section-head {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: 10px;
  margin-bottom: 10px;

  h3 {
    margin: 0;
    color: var(--el-text-color-regular);
    font-size: 12px;
    font-weight: 600;
  }

  span {
    color: var(--el-text-color-placeholder);
    font-size: 10.5px;
    white-space: nowrap;
  }
}

.ap-theme-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 9px;
}

.ap-theme-card {
  display: flex;
  flex-direction: column;
  align-items: stretch;
  min-width: 0;
  padding: 7px 7px 8px;
  border: 1px solid transparent;
  border-radius: 13px;
  background: transparent;
  color: inherit;
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    background var(--el-transition-duration-fast),
    border-color var(--el-transition-duration-fast);

  &:hover {
    background: var(--el-fill-color-light);
  }

  &.active {
    border-color: var(--el-color-primary);
    background: var(--el-fill-color-light);
    box-shadow: inset 0 0 0 1px var(--el-color-primary);
  }
}

.ap-preview {
  position: relative;
  display: flex;
  gap: 4px;
  width: 100%;
  height: 50px;
  box-sizing: border-box;
  padding: 6px 7px;
  overflow: hidden;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 8px;
  background: var(--wb-preview-page);
}

.ap-pv-side {
  width: 21%;
  border-radius: 3px;
  background: var(--wb-preview-sidebar);
  box-shadow: inset 0 0 0 1px color-mix(in srgb, var(--wb-preview-text) 9%, transparent);
  position: relative;

  &::before {
    content: '';
    position: absolute;
    top: 5px;
    left: 3px;
    right: 3px;
    height: 4px;
    border-radius: 2px;
    background: var(--wb-preview-text);
    opacity: 0.75;
  }
}

.ap-pv-main {
  display: flex;
  flex: 1;
  flex-direction: column;
  gap: 5px;
  min-width: 0;
  padding: 1px 1px 0;
}

.ap-pv-top {
  display: block;
  width: 100%;
  height: 13px;
  border-radius: 4px;
  background: var(--wb-preview-primary);
}

.ap-pv-line {
  display: block;
  width: 59%;
  height: 5px;
  border-radius: 3px;
  background: var(--wb-preview-soft);
}

.ap-pv-block {
  display: block;
  flex: 1;
  border-radius: 3px;
  background: var(--wb-preview-surface);
  box-shadow: 0 0 0 1px color-mix(in srgb, var(--wb-preview-text) 8%, transparent);
}

.ap-check {
  position: absolute;
  top: 8px;
  right: 8px;
  display: grid;
  place-items: center;
  width: 16px;
  height: 16px;
  border: 1px solid var(--el-border-color);
  border-radius: 50%;
  background: var(--el-bg-color);
  color: transparent;
  font-size: 10px;
  line-height: 1;
}

.ap-theme-card.active .ap-check {
  border-color: var(--el-color-primary);
  background: var(--el-color-primary);
  color: var(--el-color-white);
}

.ap-theme-name {
  display: flex;
  align-items: center;
  gap: 5px;
  margin: 8px 1px 2px;
  font-size: 12px;
  font-weight: 600;
  line-height: 1.4;

  em {
    padding: 1px 4px;
    border-radius: 4px;
    background: var(--el-color-primary-light-9);
    color: var(--el-color-primary-dark-2);
    font-size: 9px;
    font-weight: 500;
    font-style: normal;
    white-space: nowrap;
  }
}

.ap-theme-desc {
  margin: 0 1px;
  color: var(--el-text-color-secondary);
  font-size: 10.5px;
  line-height: 1.4;
  white-space: nowrap;
}

.ap-choice-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 9px;
}

.ap-choice {
  position: relative;
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
  padding: 10px;
  border: 1px solid var(--el-border-color);
  border-radius: 11px;
  background: var(--el-bg-color);
  color: var(--el-text-color-regular);
  font: inherit;
  text-align: left;
  cursor: pointer;
  transition:
    border-color var(--el-transition-duration-fast),
    background var(--el-transition-duration-fast);

  &:hover {
    border-color: var(--el-color-primary-light-5);
  }

  &.active {
    border-color: var(--el-color-primary);
    background: var(--el-color-primary-light-9);
  }
}

.ap-choice-icon {
  display: grid;
  place-items: center;
  width: 26px;
  height: 26px;
  flex: none;
  border-radius: 8px;
  background: var(--el-fill-color-light);
  color: var(--el-text-color-regular);
  font-size: 14px;

  .active & {
    background: var(--el-color-primary-light-8);
    color: var(--el-color-primary-dark-2);
  }
}

.ap-choice-text {
  display: flex;
  flex-direction: column;
  gap: 2px;
  min-width: 0;

  strong {
    color: var(--el-text-color-primary);
    font-size: 11.5px;
    font-weight: 600;
  }

  small {
    overflow: hidden;
    color: var(--el-text-color-secondary);
    font-size: 9.5px;
    line-height: 1.45;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}

.ap-choice-check {
  position: absolute;
  top: 7px;
  right: 7px;
  display: none;
  place-items: center;
  width: 14px;
  height: 14px;
  border-radius: 50%;
  background: var(--el-color-primary);
  color: var(--el-color-white);
  font-size: 9px;

  .active & {
    display: grid;
  }
}

.ap-rows-icon {
  position: relative;
  display: block;

  i {
    position: absolute;
    left: 6px;
    right: 6px;
    height: 2px;
    border-radius: 2px;
    background: currentColor;
    opacity: 0.8;
    transform: translateY(-50%);
  }
}

.ap-choice.ap-density-choice {
  padding-top: 11px;
  padding-bottom: 11px;
}

.ap-note {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  margin-top: 18px;
  padding: 10px 11px;
  border: 1px solid var(--el-border-color-lighter);
  border-radius: 10px;
  background: var(--el-fill-color-light);

  p {
    margin: 0;
    color: var(--el-text-color-secondary);
    font-size: 10.5px;
    line-height: 1.65;
  }
}

.ap-note-mark {
  display: grid;
  place-items: center;
  width: 15px;
  height: 15px;
  flex: none;
  margin-top: 1px;
  border: 1px solid var(--el-text-color-placeholder);
  border-radius: 50%;
  color: var(--el-text-color-secondary);
  font-family: Georgia, serif;
  font-size: 9px;
  font-style: italic;
  line-height: 1;
}

.ap-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  flex: none;
  padding: 13px 22px 15px;
  border-top: 1px solid var(--el-border-color-lighter);
  color: var(--el-text-color-regular);
  font-size: 10.5px;
  white-space: nowrap;

  > span {
    overflow: hidden;
    text-overflow: ellipsis;
  }
}

.ap-reset {
  flex: none;
  padding: 3px 0;
  border: 0;
  background: transparent;
  color: var(--el-text-color-secondary);
  font: inherit;
  font-size: 11px;
  cursor: pointer;

  &:hover {
    color: var(--el-color-primary);
  }
}
</style>
