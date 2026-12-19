import { ref, watchEffect } from 'vue';
import i18n from '../i18n';
import { loadThemeCss } from '../themes';

/** 主题名跟随语言：模块级常量用 getter，读到时才取当前 locale 的文案 */
const t = (key: string): string => i18n.global.t(key);

export type ThemeFamily = 'qinglan' | 'qingchuan' | 'songmo' | 'mushan' | 'xuansu' | 'chapo';
export type ThemeMode = 'light' | 'dark';

/** 新设计确认的六套气质；清岚为默认。 */
export const THEME_FAMILIES: ThemeFamily[] = ['qinglan', 'qingchuan', 'songmo', 'mushan', 'xuansu', 'chapo'];
export const DEFAULT_THEME_FAMILY: ThemeFamily = 'qinglan';
export const DEFAULT_THEME_MODE: ThemeMode = 'light';

/** 外观偏好的本地存储键；与旧皮肤的四主题键隔离，升级后首次打开回到设计默认值。 */
export const APPEARANCE_FAMILY_KEY = 'cube-appearance-family';
export const APPEARANCE_MODE_KEY = 'cube-appearance-mode';

export interface ThemeOption {
  id: string;
  label: string;
  icon: string;
  description: string;
  family: ThemeFamily;
  mode: ThemeMode;
}

export interface ThemeGroup {
  id: ThemeFamily;
  label: string;
  icon: string;
  variants: ThemeOption[];
}

const FAMILY_ICONS: Record<ThemeFamily, string> = {
  qinglan: '◐',
  qingchuan: '◑',
  songmo: '❖',
  mushan: '◈',
  xuansu: '◒',
  chapo: '◍',
};

/** 六套主题分组（每套含浅 / 深两个变体）。 */
export const THEME_GROUPS: ThemeGroup[] = THEME_FAMILIES.map((family) => ({
  id: family,
  get label() {
    return t(`theme.${family}`);
  },
  icon: FAMILY_ICONS[family],
  variants: (['light', 'dark'] as ThemeMode[]).map((mode) => ({
    id: `${family}-${mode}`,
    get label() {
      return `${t(`theme.${family}`)} · ${t(`appearance.${mode}`)}`;
    },
    icon: mode === 'light' ? '☀️' : '🌙',
    get description() {
      return t(`theme.${family}Desc`);
    },
    family,
    mode,
  })),
}));

/** 所有主题扁平列表（供旧组件与外部消费者使用）。 */
export const THEMES: ThemeOption[] = THEME_GROUPS.flatMap((group) => group.variants);

/** 主题族下拉选项（旧 ThemeSwitcher 等仍在使用）。 */
export interface ThemeSelectOption {
  id: ThemeFamily;
  label: string;
  icon: string;
  description: string;
  family: ThemeFamily;
}

export const THEME_OPTIONS: ThemeSelectOption[] = THEME_GROUPS.map((group) => ({
  id: group.id,
  get label() {
    return group.label;
  },
  icon: group.icon,
  get description() {
    return t(`theme.${group.id}Desc`);
  },
  family: group.id,
}));

function readStoredFamily(): ThemeFamily {
  if (typeof localStorage === 'undefined') return DEFAULT_THEME_FAMILY;
  try {
    const stored = localStorage.getItem(APPEARANCE_FAMILY_KEY) as ThemeFamily | null;
    return stored && THEME_FAMILIES.includes(stored) ? stored : DEFAULT_THEME_FAMILY;
  } catch {
    return DEFAULT_THEME_FAMILY;
  }
}

function readStoredMode(): ThemeMode {
  if (typeof localStorage === 'undefined') return DEFAULT_THEME_MODE;
  try {
    return localStorage.getItem(APPEARANCE_MODE_KEY) === 'dark' ? 'dark' : DEFAULT_THEME_MODE;
  } catch {
    return DEFAULT_THEME_MODE;
  }
}

// ── 独立状态：Mode ———————
const currentMode = ref<ThemeMode>(readStoredMode());

// ── 独立状态：Theme ———————
const currentFamily = ref<ThemeFamily>(readStoredFamily());

// 把持久化偏好映射到根元素；主题令牌在 core/themes/*.css，布局由外观无关的壳层决定。
watchEffect(() => {
  if (typeof document === 'undefined') return;
  const root = document.documentElement;
  root.classList.toggle('dark', currentMode.value === 'dark');
  root.setAttribute('data-theme', currentFamily.value);
  root.style.colorScheme = currentMode.value;
  if (typeof localStorage !== 'undefined') {
    try {
      localStorage.setItem(APPEARANCE_FAMILY_KEY, currentFamily.value);
      localStorage.setItem(APPEARANCE_MODE_KEY, currentMode.value);
    } catch {
      // 隐私模式或存储不可用时保留本次会话的外观。
    }
  }
});

// ── 计算属性 ———————
const currentTheme = ref<ThemeOption>(
  THEMES.find((item) => item.family === currentFamily.value && item.mode === currentMode.value) || THEMES[0],
);
const currentGroup = ref<ThemeGroup>(
  THEME_GROUPS.find((group) => group.id === currentFamily.value) || THEME_GROUPS[0],
);

watchEffect(() => {
  const hit = THEMES.find((item) => item.family === currentFamily.value && item.mode === currentMode.value);
  if (hit) currentTheme.value = hit;
  const group = THEME_GROUPS.find((item) => item.id === currentFamily.value);
  if (group) currentGroup.value = group;
});

/** 应用启动时调用，确保主题属性与令牌在首帧前生效。 */
export function initAppearance(): void {
  if (typeof document === 'undefined') return;
  document.documentElement.classList.toggle('dark', currentMode.value === 'dark');
  document.documentElement.setAttribute('data-theme', currentFamily.value);
  document.documentElement.style.colorScheme = currentMode.value;
}

export function useTheme() {
  function toggleMode() {
    currentMode.value = currentMode.value === 'dark' ? 'light' : 'dark';
  }

  function setMode(mode: ThemeMode) {
    currentMode.value = mode === 'dark' ? 'dark' : 'light';
  }

  async function switchTheme(family: ThemeFamily) {
    if (!THEME_FAMILIES.includes(family)) return;
    await loadThemeCss(family);
    currentFamily.value = family;
  }

  async function setTheme(id: string) {
    // 兼容旧调用：id 为「族-明暗」格式。
    const theme = THEMES.find((item) => item.id === id);
    if (!theme) return;
    await loadThemeCss(theme.family);
    currentFamily.value = theme.family;
    currentMode.value = theme.mode;
  }

  function resetAppearance() {
    currentFamily.value = DEFAULT_THEME_FAMILY;
    currentMode.value = DEFAULT_THEME_MODE;
  }

  return {
    currentTheme,
    currentGroup,
    currentMode,
    currentFamily,
    themeGroups: THEME_GROUPS,
    themes: THEMES,
    themeOptions: THEME_OPTIONS,
    toggleMode,
    setMode,
    switchTheme,
    setTheme,
    resetAppearance,
  };
}

/** 便利的组合式函数：只关心明暗。 */
export function useDarkMode() {
  const { currentMode, toggleMode } = useTheme();

  return {
    isDark: currentMode,
    toggleMode,
  };
}
