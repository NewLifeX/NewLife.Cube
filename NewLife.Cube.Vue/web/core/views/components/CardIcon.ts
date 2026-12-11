/**
 * 数字卡片的图标解析
 *
 * 后端只下发图标名（`user` / `timer` / `circle-check`…），这里映射到 Element Plus 图标组件。
 * 未注册的名字渲染为空，不抛错——新增图标在 `map` 里补一行即可。
 */
import { defineComponent, h, type Component } from 'vue';
import {
  User,
  UserFilled,
  Connection,
  Histogram,
  Document,
  Timer,
  List,
  VideoPlay,
  CircleCheck,
  CircleClose,
  Warning,
  Money,
  ShoppingCart,
  Box,
  Bell,
  DataLine,
} from '@element-plus/icons-vue';

const map: Record<string, Component> = {
  user: User,
  'user-filled': UserFilled,
  connection: Connection,
  histogram: Histogram,
  document: Document,
  timer: Timer,
  list: List,
  'video-play': VideoPlay,
  'circle-check': CircleCheck,
  'circle-close': CircleClose,
  warning: Warning,
  money: Money,
  'shopping-cart': ShoppingCart,
  box: Box,
  bell: Bell,
  'data-line': DataLine,
};

export default defineComponent({
  name: 'CardIcon',
  props: { name: { type: String, default: '' } },
  setup(props) {
    return () => {
      const comp = map[props.name?.toLowerCase() ?? ''];
      return comp ? h(comp) : null;
    };
  },
});
