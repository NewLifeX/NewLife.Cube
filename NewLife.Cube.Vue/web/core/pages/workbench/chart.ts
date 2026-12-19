/**
 * 工作台图表辅助函数
 *
 * 性能监控用轻量 SVG 折线渲染，不引入 ECharts 运行时：
 * 工作台只需要两条 0-100 的百分比曲线，SVG 足够且不增加首屏体积。
 */

/** 把数值限制在 [min, max] 区间 */
export function clamp(value: number, min: number, max: number): number {
  if (!Number.isFinite(value)) return min;
  return Math.min(max, Math.max(min, value));
}

/**
 * 生成 SVG polyline 的 points 属性
 * @param values 百分比序列（0-100）
 * @param width 画布宽度
 * @param height 画布高度
 * @param max 数值上限。默认 100
 * @returns 形如 "0.0,40.0 150.0,20.0" 的点串；无数据返回空串
 */
export function buildSparkPoints(values: number[], width: number, height: number, max = 100): string {
  if (!values.length || width <= 0 || height <= 0) return '';

  const safeMax = max > 0 ? max : 100;
  const pointAt = (value: number, index: number) => {
    const ratio = values.length === 1 ? 0 : index / (values.length - 1);
    const x = ratio * width;
    const y = height - (clamp(value, 0, safeMax) / safeMax) * height;
    return `${x.toFixed(1)},${y.toFixed(1)}`;
  };

  // 单点无法成线，复制为一条水平线，保证首帧可见
  if (values.length === 1) {
    const y = pointAt(values[0], 0).split(',')[1];
    return `0.0,${y} ${width.toFixed(1)},${y}`;
  }

  return values.map(pointAt).join(' ');
}

/**
 * 生成平滑的 SVG 折线路径（Catmull-Rom 转三次贝塞尔）
 *
 * 与 buildSparkPoints 共用 0-100 的坐标口径；单点同样展示为水平线。
 * @param values 百分比序列（0-100）
 * @param width 画布宽度
 * @param height 画布高度
 * @param max 数值上限。默认 100
 * @returns SVG path 的 d 属性；无数据返回空串
 */
export function buildSparkPath(values: number[], width: number, height: number, max = 100): string {
  if (!values.length || width <= 0 || height <= 0) return '';

  const safeMax = max > 0 ? max : 100;
  const points = values.map((value, index) => {
    const ratio = values.length === 1 ? 0 : index / (values.length - 1);
    return {
      x: ratio * width,
      y: height - (clamp(value, 0, safeMax) / safeMax) * height,
    };
  });

  const fmt = (value: number) => value.toFixed(1);
  if (points.length === 1) {
    const y = fmt(points[0].y);
    return `M0.0,${y} L${fmt(width)},${y}`;
  }

  let path = `M${fmt(points[0].x)},${fmt(points[0].y)}`;
  for (let index = 0; index < points.length - 1; index++) {
    const previous = points[index - 1] ?? points[index];
    const current = points[index];
    const next = points[index + 1];
    const afterNext = points[index + 2] ?? next;

    const control1x = clamp(current.x + (next.x - previous.x) / 6, 0, width);
    const control1y = clamp(current.y + (next.y - previous.y) / 6, 0, height);
    const control2x = clamp(next.x - (afterNext.x - current.x) / 6, 0, width);
    const control2y = clamp(next.y - (afterNext.y - current.y) / 6, 0, height);

    path += ` C${fmt(control1x)},${fmt(control1y)} ${fmt(control2x)},${fmt(control2y)} ${fmt(next.x)},${fmt(next.y)}`;
  }

  return path;
}

/**
 * 生成面积填充路径：折线两端落到画布底部并闭合
 * @param values 百分比序列（0-100）
 * @param width 画布宽度
 * @param height 画布高度
 * @param max 数值上限。默认 100
 */
export function buildSparkArea(values: number[], width: number, height: number, max = 100): string {
  if (!values.length || width <= 0 || height <= 0) return '';

  const line = buildSparkPath(values, width, height, max);
  if (!line) return '';

  return `${line} L${width.toFixed(1)},${height.toFixed(1)} L0.0,${height.toFixed(1)} Z`;
}

/** 时间轴刻度 */
export interface TimeTick {
  /** 对应的监控点下标 */
  index: number;
  /** 在时间轴上的百分比位置 */
  percent: number;
  /** 时间文本 */
  label: string;
}

/**
 * 从时间标签中均匀取最多 maxTicks 个刻度，首尾必含
 * @param labels 时间标签（按时间升序）
 * @param maxTicks 最多刻度数
 */
export function buildTimeTicks(labels: string[], maxTicks = 5): TimeTick[] {
  const count = labels.length;
  if (!count) return [];

  const limit = Math.max(1, Math.min(maxTicks, count));
  if (count === 1) return [{ index: 0, percent: 50, label: labels[0] }];

  const ticks: TimeTick[] = [];
  for (let index = 0; index < limit; index++) {
    const pointIndex = limit === 1 ? count - 1 : Math.round((index * (count - 1)) / (limit - 1));
    ticks.push({
      index: pointIndex,
      percent: (pointIndex / (count - 1)) * 100,
      label: labels[pointIndex],
    });
  }

  return ticks;
}

/**
 * 按指针在绘图区的水平偏移找最近的监控点下标
 * @param offsetX 指针相对绘图区左边的偏移（px）
 * @param width 绘图区宽度（px）
 * @param count 监控点数量
 * @returns 点下标；无数据或宽度非法时返回 -1
 */
export function nearestPointIndex(offsetX: number, width: number, count: number): number {
  if (!Number.isFinite(count) || count <= 0 || !Number.isFinite(width) || width <= 0) return -1;
  if (count === 1) return 0;

  const ratio = clamp(offsetX / width, 0, 1);
  return Math.round(ratio * (count - 1));
}

/**
 * 百分比文本。保留一位小数并去掉无意义的 .0
 * @param value 百分比数值
 */
export function formatPercent(value: number): string {
  if (!Number.isFinite(value)) return '-';
  const fixed = clamp(value, 0, 100).toFixed(1);
  return `${fixed.endsWith('.0') ? fixed.slice(0, -2) : fixed}%`;
}

/**
 * 内存文本。由 MB 换算为 GB，保留一位小数
 * @param used 已用 MB
 * @param total 总 MB
 */
export function formatMemory(used?: number, total?: number): string {
  if (!Number.isFinite(used) || !Number.isFinite(total) || !total) return '-';

  const gb = (value: number) => (value / 1024).toFixed(1);
  return `${gb(used as number)} / ${gb(total as number)} GB`;
}
