/**
 * useDensity — 高密度控制台的三档密度状态
 *
 * 定位：布局级的「密度」唯一状态源，同时驱动两件事
 *   1) Element Plus 官方三档：density → el-config-provider 的 size（small / default / large）
 *   2) 重算数值：density → html[data-density]，供 styles/tokens.css 的档位选择器取用
 *
 * 使用模块级单例而不是 provide/inject：顶栏（切换按钮）与布局根
 * （config-provider）是父子，但布局可能多次挂载/卸载，单例更简单，
 * 也不会因 <KeepAlive> 出现双实例。
 *
 * 作用域挂在 <html> 而非布局子树：el-select / el-dialog / el-drawer 等浮层
 * 都会被 Teleport 到 body，只有 html 级才能一起缩放。
 */
import { computed, ref, watch } from 'vue';

export type Density = 'compact' | 'medium' | 'loose';

/** Element Plus 官方的三档尺寸，只重算数值、不改语义 */
export type ElSize = 'small' | 'default' | 'large';

/** 持久化键（与侧栏折叠键分开，互不覆盖） */
export const DENSITY_STORAGE_KEY = 'console-density';

/** 挂在 <html> 上的属性名，CSS 侧用 html.console-layout-active[data-density] 限定作用域 */
const DENSITY_ATTR = 'data-density';

/** 密度 → EP size：紧凑=small、适中=default、宽松=large，与官方语义一一对应 */
const DENSITY_TO_EL_SIZE: Record<Density, ElSize> = {
  compact: 'small',
  medium: 'default',
  loose: 'large',
};

/** 默认密度：设计基准就是紧凑档 */
export const DEFAULT_DENSITY: Density = 'compact';

/** 顶栏下拉的选项定义（文案走 i18n，icon 为随档位缩放的简易符号，避免额外图标依赖） */
export const DENSITY_OPTIONS: { id: Density; labelKey: string; icon: string }[] = [
  { id: 'compact', labelKey: 'layout.densityCompact', icon: '▤' },
  { id: 'medium', labelKey: 'layout.densityMedium', icon: '▥' },
  { id: 'loose', labelKey: 'layout.densityLoose', icon: '▦' },
];

/** 读取持久化值，非法值回落到默认档 */
function readStored(): Density {
  if (typeof localStorage === 'undefined') return DEFAULT_DENSITY;
  const raw = localStorage.getItem(DENSITY_STORAGE_KEY);
  return raw === 'compact' || raw === 'medium' || raw === 'loose' ? raw : DEFAULT_DENSITY;
}

/** 模块级单例：布局根与顶栏共享同一份状态 */
const density = ref<Density>(readStored());

/** 落盘 + 同步到 <html>：CSS 侧据此重算 token 与写死规则 */
function persistAndApply() {
  if (typeof document === 'undefined') return;
  localStorage.setItem(DENSITY_STORAGE_KEY, density.value);
  document.documentElement.setAttribute(DENSITY_ATTR, density.value);
}

// 兜底：若有别处直接改 density.value（绕过 setDensity），同样会同步
watch(density, persistAndApply);

export function useDensity() {
  /** EP 官方三档尺寸（给 el-config-provider 用） */
  const elSize = computed<ElSize>(() => DENSITY_TO_EL_SIZE[density.value]);

  /**
   * 切换档位。
   *
   * 显式调用 persistAndApply 而不是只靠 watch：watch 默认异步 flush，
   * 切换后立刻读 localStorage / html 属性会拿到旧值（测试与外部同步读取都会踩到）。
   */
  function setDensity(value: Density) {
    density.value = value;
    persistAndApply();
  }

  /** 布局挂载时调用：把持久化档位写到 <html>（早于首帧，避免样式闪一下） */
  function mountDensity() {
    persistAndApply();
  }

  /** 布局卸载时调用：移除属性，切回其它布局不留残留 */
  function unmountDensity() {
    if (typeof document === 'undefined') return;
    document.documentElement.removeAttribute(DENSITY_ATTR);
  }

  return { density, elSize, setDensity, mountDensity, unmountDensity };
}
