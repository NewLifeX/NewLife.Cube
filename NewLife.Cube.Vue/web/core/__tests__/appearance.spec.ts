import { beforeEach, describe, expect, it } from 'vitest';
import { nextTick } from 'vue';
import {
  APPEARANCE_FAMILY_KEY,
  APPEARANCE_MODE_KEY,
  DEFAULT_THEME_FAMILY,
  DEFAULT_THEME_MODE,
  useTheme,
} from '../composables/useTheme';
import { SKIN_DENSITY_KEY, useSkinDensity } from '../composables/useSkinDensity';

describe('外观偏好（六套气质、明暗与密度）', () => {
  const { currentFamily, currentMode, switchTheme, setMode, resetAppearance } = useTheme();
  const { skinDensity, elSize, setSkinDensity } = useSkinDensity();

  beforeEach(async () => {
    resetAppearance();
    setSkinDensity('comfortable');
    await nextTick();
    localStorage.removeItem(APPEARANCE_FAMILY_KEY);
    localStorage.removeItem(APPEARANCE_MODE_KEY);
    localStorage.removeItem(SKIN_DENSITY_KEY);
  });

  it('默认使用清岚浅色与舒适密度', () => {
    expect(DEFAULT_THEME_FAMILY).toBe('qinglan');
    expect(DEFAULT_THEME_MODE).toBe('light');
    expect(currentFamily.value).toBe('qinglan');
    expect(currentMode.value).toBe('light');
    expect(skinDensity.value).toBe('comfortable');
    expect(elSize.value).toBe('default');
    expect(document.documentElement.getAttribute('data-theme')).toBe('qinglan');
    expect(document.documentElement.classList.contains('dark')).toBe(false);
  });

  it('主题与明暗写入根元素和本地偏好，不覆盖站点数据', async () => {
    await switchTheme('mushan');
    setMode('dark');
    await nextTick();
    expect(document.documentElement.getAttribute('data-theme')).toBe('mushan');
    expect(document.documentElement.classList.contains('dark')).toBe(true);
    expect(localStorage.getItem(APPEARANCE_FAMILY_KEY)).toBe('mushan');
    expect(localStorage.getItem(APPEARANCE_MODE_KEY)).toBe('dark');
  });

  it('紧凑密度同步到表格契约与 Element Plus 尺寸', async () => {
    setSkinDensity('compact');
    await nextTick();
    expect(elSize.value).toBe('small');
    expect(document.documentElement.getAttribute('data-skin-density')).toBe('compact');
    expect(document.documentElement.getAttribute('data-cube-density')).toBe('compact');
    expect(localStorage.getItem(SKIN_DENSITY_KEY)).toBe('compact');
  });

  it('恢复默认同时还原清岚浅色与舒适密度', async () => {
    await switchTheme('chapo');
    setMode('dark');
    setSkinDensity('compact');
    resetAppearance();
    setSkinDensity('comfortable');
    await nextTick();
    expect(currentFamily.value).toBe('qinglan');
    expect(currentMode.value).toBe('light');
    expect(skinDensity.value).toBe('comfortable');
    expect(document.documentElement.getAttribute('data-theme')).toBe('qinglan');
    expect(document.documentElement.classList.contains('dark')).toBe(false);
  });
});
