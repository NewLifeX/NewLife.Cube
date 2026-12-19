import { computed, ref, watchEffect } from 'vue';
import { setDensity as setTableDensity } from '../components/CubeTable/useCubeDisplayDensity';

/**
 * 界面密度（用户本机偏好）。
 *
 * - comfortable：舒适，默认；行高约 52–54px；
 * - compact：紧凑；行高约 42–44px，一屏容纳更多数据。
 *
 * 主题与密度互不耦合：切主题不改变行高，切密度不改变色板。
 * 同时同步表格既有契约属性 data-cube-density，复用 cube-density.css 的尺寸读取规则。
 */
export type SkinDensity = 'comfortable' | 'compact';

export const SKIN_DENSITY_KEY = 'cube-density';
export const DEFAULT_SKIN_DENSITY: SkinDensity = 'comfortable';

function readStoredDensity(): SkinDensity {
  if (typeof localStorage === 'undefined') return DEFAULT_SKIN_DENSITY;
  try {
    return localStorage.getItem(SKIN_DENSITY_KEY) === 'compact' ? 'compact' : DEFAULT_SKIN_DENSITY;
  } catch {
    return DEFAULT_SKIN_DENSITY;
  }
}

const skinDensity = ref<SkinDensity>(readStoredDensity());

function applyDensity(value: SkinDensity): void {
  if (typeof document === 'undefined') return;
  const root = document.documentElement;
  root.setAttribute('data-skin-density', value);
  // CubeTable 的三档存量契约：舒适≈中档、紧凑≈紧凑档。
  setTableDensity(value === 'compact' ? 'compact' : 'medium', false);
}

watchEffect(() => {
  applyDensity(skinDensity.value);
  if (typeof localStorage === 'undefined') return;
  try {
    localStorage.setItem(SKIN_DENSITY_KEY, skinDensity.value);
  } catch {
    // 存储不可用时只在本次会话生效。
  }
});

/** 应用启动时调用，确保首帧前密度属性已写入根元素。 */
export function initSkinDensity(): void {
  applyDensity(skinDensity.value);
}

/** 界面密度组合式函数。 */
export function useSkinDensity() {
  const elSize = computed<'small' | 'default'>(() => (skinDensity.value === 'compact' ? 'small' : 'default'));

  function setSkinDensity(value: SkinDensity) {
    skinDensity.value = value === 'compact' ? 'compact' : 'comfortable';
  }

  return { skinDensity, elSize, setSkinDensity };
}
