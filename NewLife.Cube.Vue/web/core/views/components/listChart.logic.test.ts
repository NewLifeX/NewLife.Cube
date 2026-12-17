import { describe, expect, it } from 'vitest';
import {
  buildChartEntries,
  chartButtonLabel,
  dialogCharts,
  groupDialogCharts,
  localizeChartData,
  localizeChartOption,
  translateChartDeclaration,
} from './listChart.logic';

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

  it('应该保留声明内容和未登记的标题 当翻译图表时', () => {
    const item = { key: 'news', title: 'New users trend', group: 'Growth & activity' };
    const dictionary: Record<string, string> = { 'New users trend': '新增用户趋势', 'Growth & activity': '增长与活跃' };

    expect(translateChartDeclaration(item, (key) => dictionary[key] ?? key)).toEqual({
      key: 'news', title: '新增用户趋势', group: '增长与活跃',
    });
    expect(item.title).toBe('New users trend');
    expect(translateChartDeclaration({ key: 'custom', title: '自定义标题' }, (key) => dictionary[key] ?? key).title).toBe('自定义标题');
  });

  it('应该翻译 ECharts 图例及轴上显示文字 同时保留数据和视觉配置', () => {
    const original = {
      tooltip: { trigger: 'axis' },
      legend: { top: 0, data: ['New users', 'Active'] },
      yAxis: [{ name: 'Users', type: 'value' }, { name: 'Total', type: 'value' }],
      series: [{ name: 'New users', type: 'line', data: [1, 2], markLine: { name: 'Active' }, lineStyle: { color: 'red' } }],
    };
    const dictionary: Record<string, string> = { 'New users': '新用户', 'Active': '活跃', 'Users': '用户数', 'Total': '总数' };
    const localized = localizeChartOption(original, (key) => dictionary[key] ?? key);

    expect(localized).toMatchObject({
      legend: { top: 0, data: ['新用户', '活跃'] },
      yAxis: [{ name: '用户数' }, { name: '总数' }],
      series: [{ name: '新用户', data: [1, 2], markLine: { name: 'Active' }, lineStyle: { color: 'red' } }],
    });
    expect(original.series[0].name).toBe('New users');
  });

  it('应该保留月度增长图所用的 AntV 数据与渲染配置', () => {
    const option = {
      type: 'Column',
      title: { text: 'User growth by month' },
      options: {
        data: [{ month: '2026-01', label: '2026-01', count: 2 }],
        label: { position: 'top', style: { fontSize: 11 } },
        xAxis: { title: { text: 'Month' }, label: { autoRotate: false } },
        yAxis: { title: { text: 'Users' } },
        legend: false,
      },
    };
    const dictionary: Record<string, string> = { Month: '月份', Users: '用户数' };
    const localized = localizeChartData(option, (key) => dictionary[key] ?? key);
    expect(() => JSON.stringify(localized)).not.toThrow();
    expect(localized).toEqual({
      ...option,
      title: { text: 'User growth by month' },
      options: {
        ...option.options,
        xAxis: { title: { text: '月份' }, label: { autoRotate: false } },
        yAxis: { title: { text: '用户数' } },
      },
    });
    expect(option.options.yAxis.title.text).toBe('Users');
  });
});
