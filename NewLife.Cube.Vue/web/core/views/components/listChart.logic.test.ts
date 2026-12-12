import { describe, expect, it } from 'vitest';
import { buildChartEntries, chartButtonLabel, dialogCharts, groupDialogCharts } from './listChart.logic';

describe('listChart.logic', () => {
  it('应该只挑出弹窗类图表 当声明混合了卡片与弹窗时', () => {
    const items = [
      { key: 'logins', title: '登录趋势', mode: 'card' },
      { key: 'roles', title: '角色分布', mode: 'dialog' },
      { key: 'growth', title: '月度增长' },
    ];

    expect(dialogCharts(items).map((item) => item.key)).toEqual(['roles', 'growth']);
  });

  it('应该用图名做按钮文案 当只有一个图表时', () => {
    expect(chartButtonLabel([{ key: 'logins', title: '登录趋势' }], '图表')).toBe('登录趋势');
  });

  it('应该用默认文案 当有多个图表时', () => {
    expect(chartButtonLabel([{ key: 'a', title: 'A' }, { key: 'b', title: 'B' }], '图表')).toBe('图表');
    expect(chartButtonLabel([{ key: 'a', title: 'A' }], '图表', '自定义')).toBe('自定义');
    expect(chartButtonLabel([], '图表')).toBe('图表');
  });

  it('应该按声明顺序拼装条目并跳过无数据的图', () => {
    const entries = buildChartEntries(
      [{ key: 'trend', title: '趋势' }, { key: 'roles', title: '角色' }],
      [{ series: [] }, null],
    );

    expect(entries).toEqual([{ key: 'trend', title: '趋势', option: { series: [] } }]);
  });

  it('应该在没有标题时回退到标识', () => {
    const entries = buildChartEntries([{ key: 'candle' }], [{ xAxis: {} }]);

    expect(entries[0].title).toBe('candle');
  });

  it('应该按 group 拆成多个按钮 当页面声明了独立分组时', () => {
    const groups = groupDialogCharts(
      [
        { key: 'logins', title: '登录趋势', group: 'login' },
        { key: 'roles', title: '角色分布', group: '结构' },
        { key: 'growth', title: '月度增长', group: '结构' },
        { key: 'trend', title: '系统趋势' },
        { key: 'candle' },
      ],
      '图表',
    );

    // 组内多图用分组名当按钮文案，单图用图名，未分组多图用默认文案
    expect(groups.map((group) => group.label)).toEqual(['登录趋势', '结构', '图表']);
    expect(groups[1].charts.map((item) => item.key)).toEqual(['roles', 'growth']);
  });

  it('应该忽略卡片模式 当按 group 分组时', () => {
    const groups = groupDialogCharts([{ key: 'box', mode: 'card' }], '图表');

    expect(groups).toEqual([]);
  });
});
