/**
 * 「设置列」状态与持久化（localStorage，按实体前缀分桶）
 *
 * 合并 / 解析口径在 `core/engine/logic.ts` 的纯函数里（`mergeColumnVisibility`、
 * `parseColumnVisibility`），本文件只负责读存储与响应式联动。
 * 新增列默认显示：老用户的历史配置里没有新字段，若不默认显示就会出现「升级后某列凭空消失」。
 */
import { computed, ref, watch, type Ref } from 'vue';
import {
  columnItemsFromFields,
  defaultColumnsStorageKey,
  mergeColumnOrder,
  parseColumnOrder,
} from './cubeTable.logic';
import { mergeColumnVisibility, parseColumnFixed, parseColumnVisibility, type ColumnPin } from '../../engine/logic';
import type { FieldMeta } from '../../types/field';
import { cleanFixedColumns as cleanFixed, mergeColumnRecommendation, readColumnPreferences, resetColumnPreferences, type ColumnRecommendation, type ColumnPreferences } from './columnPreferences';

/** 存储介质注入点（默认 localStorage；单测传内存实现） */
export interface ColumnStorageLike {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
}

export interface UseCubeTableColumnsOptions {
  /** 实体前缀来源（用于默认存储键） */
  prefix: () => string;
  /** 是否启用设置列 */
  enabled: boolean;
  /** 显式存储键（覆盖默认按前缀分桶） */
  storageKey?: string;
  /** 存储介质 */
  storage?: ColumnStorageLike;
  /** 页面推荐方案（不是用户已保存设置）；由宿主 preset 显式提供。 */
  recommendation?: () => ColumnRecommendation | undefined;
  /** 使用独立的差异存储，推荐改变时保留可兼容的个人设置。 */
  resetToRecommended?: boolean;
}

export function useCubeTableColumns(
  fields: Ref<FieldMeta[]> | (() => FieldMeta[]),
  options: UseCubeTableColumnsOptions,
) {
  const readStorage = (): ColumnStorageLike | null => {
    try {
      return options.storage ?? (globalThis.localStorage as ColumnStorageLike);
    } catch {
      return null;
    }
  };

  const baseItems = computed(() => columnItemsFromFields(typeof fields === 'function' ? fields() : fields.value));
  const storageKey = computed(() => options.storageKey || defaultColumnsStorageKey(options.prefix()));
  const orderStorageKey = computed(() => `${storageKey.value}:order`);
  const fixedStorageKey = computed(() => `${storageKey.value}:fixed`);
  const recommendationKey = computed(() => `${storageKey.value}:recommendation`);
  const tracksRecommendation = computed(() => Boolean(options.recommendation?.() && options.resetToRecommended));
  const visibility = ref<Record<string, boolean>>({});
  const order = ref<string[]>([]);
  const fixed = ref<Record<string, ColumnPin>>({});
  const items = computed(() => columnItemsFromFields(
    typeof fields === 'function' ? fields() : fields.value,
    order.value,
  ));

  function load(): void {
    const storage = readStorage();
    let saved: Record<string, boolean> | null = null;
    const normalized: Record<string, boolean> = {};
    let savedOrder: string[] | null = null;
    let savedFixed: Record<string, ColumnPin> | null = null;
    try {
      saved = storage ? parseColumnVisibility(storage.getItem(storageKey.value)) : null;
      savedOrder = storage ? parseColumnOrder(storage.getItem(orderStorageKey.value)) : null;
      savedFixed = storage ? parseColumnFixed(storage.getItem(fixedStorageKey.value)) : null;
    } catch {
      // 存储被禁用（无痕模式 / 企业策略）时按默认全显示继续，而不是把整页打挂
      saved = null;
      savedOrder = null;
      savedFixed = null;
    }
    const recommended = options.recommendation?.();
    let preferences: ColumnPreferences = {};
    try {
      preferences = readColumnPreferences(storage ? storage.getItem(recommendationKey.value) : null);
    } catch {
      // 存储禁用时仍应用业务推荐，不保留损坏的个人差异。
    }
    const preferred = recommended && options.resetToRecommended
      ? mergeColumnRecommendation(recommended, preferences) : null;
    for (const item of baseItems.value) if (typeof saved?.[item.key] === 'boolean') normalized[item.key] = saved[item.key];
    visibility.value = mergeColumnVisibility(baseItems.value, preferred?.visible ?? (saved ? normalized : null));
    order.value = mergeColumnOrder(baseItems.value.map((item) => item.key), preferred?.order ?? savedOrder);
    fixed.value = preferred ? preferred.fixed ?? {} : savedFixed ?? {};
  }

  function persist(): void {
    const storage = readStorage();
    if (!storage) return;
    try {
      if (tracksRecommendation.value) {
        storage.setItem(recommendationKey.value, JSON.stringify({
          schema: `${options.recommendation?.()?.owner ?? ''}@${options.recommendation?.()?.version ?? ''}`,
          visible: visibility.value, order: order.value, fixed: fixed.value,
        }));
        return;
      }
      storage.setItem(storageKey.value, JSON.stringify(visibility.value));
      storage.setItem(orderStorageKey.value, JSON.stringify(order.value));
      storage.setItem(fixedStorageKey.value, JSON.stringify(fixed.value));
    } catch {
      /* 隐私模式 / 配额不足时仅本次生效，不打断页面 */
    }
  }

  function setVisible(key: string, visible: boolean): void {
    if (typeof visible !== 'boolean') return;
    visibility.value = { ...visibility.value, [key]: visible };
    persist();
  }

  function setOrder(keys: string[]): void {
    order.value = mergeColumnOrder(baseItems.value.map((item) => item.key), keys);
    persist();
  }

  function setFixed(key: string, pin: ColumnPin): void {
    fixed.value = { ...fixed.value, [key]: pin };
    persist();
  }

  function reset(): void {
    const recommended = options.recommendation?.();
    const defaults = recommended && options.resetToRecommended ? mergeColumnRecommendation(recommended, resetColumnPreferences(recommended)) : null;
    visibility.value = mergeColumnVisibility(baseItems.value, defaults?.visible ?? null);
    const keys = baseItems.value.map((item) => item.key);
    order.value = defaults ? mergeColumnOrder(keys, defaults.order) : keys;
    fixed.value = defaults ? { ...defaults.fixed } : {};
    persist();
  }
  function recommended(): boolean {
    const item = options.recommendation?.();
    if (!item || !tracksRecommendation.value) return true;
    const applied = mergeColumnRecommendation(item, {});
    const pinned = mergeColumnOrder(baseItems.value.map((key) => key.key), applied.order);
    const expectedVisible = mergeColumnVisibility(baseItems.value, applied.visible);
    const expectedPinned = cleanFixed(applied.fixed);
    const pinnedKeys = Object.keys(fixed.value).filter(key => fixed.value[key]);
    return baseItems.value.every(item => visibility.value[item.key] === expectedVisible[item.key])
      && JSON.stringify(order.value) === JSON.stringify(pinned)
      && pinnedKeys.length === Object.keys(expectedPinned).length
      && pinnedKeys.every(key => fixed.value[key] === expectedPinned[key]);
  }

  if (options.enabled) {
    load();
    // 字段集在运行期可能因换实体 / 元数据刷新而变，重新合并一次。
    // 必须 sync：默认 flush 要等下一个 tick，调用方紧接着读 visibility 会拿到旧列集。
    // 监听未排序的 baseItems，避免 order 变化反过来触发 load 形成循环。
    watch(baseItems, load, { flush: 'sync' });
  }

  return { items, visibility, order, fixed, setVisible, setOrder, setFixed, reset, recommended, recommendationKey, storageKey, orderStorageKey, fixedStorageKey };

}
