import type { InjectionKey, Ref } from 'vue';

/**
 * 列表页的语义标识信息。
 *
 * 标准列表页不再显示可见标题行，但读屏仍需要 h1，工具栏的“页面说明”也需要同一份文案。
 * CubeTable 提供这份响应式信息，ListPageHeader（兼容包装）和工具栏共同消费。
 */
export interface ListPageChrome {
  title: Ref<string>;
  description: Ref<string>;
}

export const ListPageChromeKey: InjectionKey<ListPageChrome> = Symbol('list-page-chrome');
