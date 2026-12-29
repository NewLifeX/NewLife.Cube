import { flushPromises, mount } from '@vue/test-utils';
import { createMemoryHistory, createRouter } from 'vue-router';
import { defineComponent, h, nextTick, ref } from 'vue';
import { describe, expect, it } from 'vitest';
import { ListPageHeaderKey, PageSectionRegistryKey } from '../../composables/useSections';
import ListPage from '../index.vue';

const HeaderProbe = defineComponent({
  name: 'HeaderProbe',
  setup: () => () => h('header'),
});

const CubeTableProbe = defineComponent({
  name: 'CubeTable',
  setup: (_, { slots }) => {
    const ctx = {
      cards: ref([{ key: 'total', title: 'Total', url: 'stats/overview' }]),
      charts: ref([{ key: 'actions', title: 'Top actions', mode: 'dialog' }]),
      query: ref({}),
    };

    return () =>
      h('div', [
        slots['inline-cards']?.({ ctx }),
        slots['toolbar-extra']?.({ ctx }),
      ]);
  },
});

const CardRowProbe = defineComponent({
  name: 'CardRow',
  props: ['api'],
  setup: (props) => () => h('div', { 'data-card-api': props.api }),
});

const ListChartButtonProbe = defineComponent({
  name: 'ListChartButton',
  props: ['api'],
  setup: (props) => () => h('div', { 'data-chart-api': props.api }),
});

describe('默认列表页路由联动', () => {
  it('应该在 SPA 切换实体后让卡片和图表改用当前接口前缀', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/:pathMatch(.*)*', component: { template: '<div />' } }],
    });
    await router.push('/Admin/OAuthLog');
    await router.isReady();

    const wrapper = mount(ListPage, {
      global: {
        plugins: [router],
        provide: {
          [PageSectionRegistryKey]: {},
          [ListPageHeaderKey]: HeaderProbe,
        },
        stubs: {
          CubeTable: CubeTableProbe,
          CardRow: CardRowProbe,
          ListChartButton: ListChartButtonProbe,
          ChartBoard: true,
        },
      },
    });
    await nextTick();

    expect(wrapper.get('[data-card-api]').attributes('data-card-api')).toBe('/api/Admin/OAuthLog');
    expect(wrapper.get('[data-chart-api]').attributes('data-chart-api')).toBe('/api/Admin/OAuthLog');

    await router.push('/Admin/Log');
    await flushPromises();
    await nextTick();

    expect(wrapper.get('[data-card-api]').attributes('data-card-api')).toBe('/api/Admin/Log');
    expect(wrapper.get('[data-chart-api]').attributes('data-chart-api')).toBe('/api/Admin/Log');
    wrapper.unmount();
  });
});
