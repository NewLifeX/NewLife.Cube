/**
 * 主题令牌注册模块
 *
 * 六套气质（清岚/晴川/松墨/暮山/玄素/茶珀）的浅深令牌全部随主样式加载，
 * 避免旧版按需加载导致首屏主题未生效、刷新闪烁或深浅错配。
 * 主题只改变视觉令牌，不改变布局和组件位置。
 */
import type { ThemeFamily } from '../composables/useTheme';
import './qinglan.css';
import './qingchuan.css';
import './songmo.css';
import './mushan.css';
import './xuansu.css';
import './chapo.css';
import './previews.css';

/** 兼容旧接口：所有主题令牌已随应用同步打包。 */
export const THEME_CSS_FILES: Record<ThemeFamily, () => Promise<unknown>> = {
  qinglan: () => Promise.resolve(),
  qingchuan: () => Promise.resolve(),
  songmo: () => Promise.resolve(),
  mushan: () => Promise.resolve(),
  xuansu: () => Promise.resolve(),
  chapo: () => Promise.resolve(),
};

/** 兼容旧调用：令牌已加载，无需异步等待。 */
export async function loadThemeCss(_family: ThemeFamily): Promise<void> {
  // 六套令牌在模块顶部静态引入，首屏立即可用。
}

/** 兼容旧调用。 */
export async function preloadAllThemes(): Promise<void> {
  await Promise.allSettled(Object.keys(THEME_CSS_FILES).map((family) => loadThemeCss(family as ThemeFamily)));
}
