<template>
  <!-- 密度切换：单按钮 + 三档下拉（紧凑 / 适中 / 宽松），复用框架的 SwitcherDropdown -->
  <SwitcherDropdown
    :model-value="density"
    :options="options"
    :title="`${t('layout.density')}: ${densityLabel}`"
    @update:model-value="onSelect"
  >
    <template #icon>
      <!-- 图标本身随档位变：三行线条的疏密即当前密度，无需额外文字 -->
      <svg
        width="14"
        height="14"
        viewBox="0 0 14 14"
        fill="none"
        stroke="currentColor"
        stroke-width="1.4"
        stroke-linecap="round"
        aria-hidden="true"
      >
        <path v-for="y in lineYs" :key="y" :d="`M2 ${y} H12`" />
      </svg>
    </template>
  </SwitcherDropdown>
</template>

<script setup lang="ts">
/**
 * DensitySwitcher — 控制台顶栏的密度切换（紧凑 / 适中 / 宽松）
 *
 * 只切换 useDensity 的单一状态，不自持尺寸逻辑：
 *   - EP 组件由 <el-config-provider :size> 跟随；
 *   - 布局外壳与写死规则由 html[data-density] 重算。
 */
import { computed } from 'vue';
import { useI18n } from 'vue-i18n';
import SwitcherDropdown from '@newlifex/cube-vue/core/components/SwitcherDropdown.vue';
import { DENSITY_OPTIONS, useDensity, type Density } from '../composables/useDensity';

defineOptions({ name: 'ConsoleDensitySwitcher' });

const { t } = useI18n();
const { density, setDensity } = useDensity();

/** 三档选项：文案在渲染时按当前语言解析 */
const options = computed(() =>
  DENSITY_OPTIONS.map((item) => ({ id: item.id, label: t(item.labelKey), icon: item.icon })),
);

/** 当前档位的显示名（给按钮 tooltip） */
const densityLabel = computed(() => {
  const current = DENSITY_OPTIONS.find((item) => item.id === density.value);
  return current ? t(current.labelKey) : '';
});

/** 三行线条的纵坐标：越紧凑越靠中间收拢 */
const LINE_Y: Record<Density, number[]> = {
  compact: [4.6, 7, 9.4],
  medium: [3.6, 7, 10.4],
  loose: [2.6, 7, 11.4],
};

const lineYs = computed(() => LINE_Y[density.value]);

/** 选择档位并落盘 */
function onSelect(value: string) {
  setDensity(value as Density);
}
</script>
