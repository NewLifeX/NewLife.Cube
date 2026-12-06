/**
 * sanitizeHtml 单元测试（DOMPurify 安全边界）
 *
 * 覆盖控制字符绕过的脚本协议、SVG/MathML 主动内容、按用途限制的 data/URL，
 * 以及必须保留的普通文字与富文本排版。
 */
import { describe, expect, it } from 'vitest';
import { sanitizeHtml } from '../sanitize';

describe('sanitizeHtml 保留正常富文本', () => {
  it('应该保留文字、排版、表格与安全链接图片', () => {
    const html = [
      '<h2>标题</h2>',
      '<p>正文 <strong>加粗</strong> <em>斜体</em> <u>下划线</u></p>',
      '<ul><li>一</li><li>二</li></ul>',
      '<table><tbody><tr><th>列</th><td colspan="2">值</td></tr></tbody></table>',
      '<a href="https://example.com/a?b=1">HTTPS</a>',
      '<a href="/relative/path">相对</a>',
      '<a href="mailto:a@example.com">邮件</a>',
      '<img src="/cube/image/a.png" alt="图">',
      '<img src="https://cdn.example.com/a.png" width="24" height="24">',
      '<img src="data:image/png;base64,iVBORw0KGgo=">',
      '<span style="color: red; font-weight: bold">格式</span>',
    ].join('');
    const clean = sanitizeHtml(html);
    expect(clean).toContain('<h2>标题</h2>');
    expect(clean).toContain('<strong>加粗</strong>');
    expect(clean).toContain('<em>斜体</em>');
    expect(clean).toContain('<li>一</li>');
    expect(clean).toContain('colspan="2"');
    expect(clean).toContain('href="https://example.com/a?b=1"');
    expect(clean).toContain('href="/relative/path"');
    expect(clean).toContain('href="mailto:a@example.com"');
    expect(clean).toContain('src="/cube/image/a.png"');
    expect(clean).toContain('src="https://cdn.example.com/a.png"');
    expect(clean).toContain('src="data:image/png;base64,iVBORw0KGgo="');
    expect(clean).toContain('style="color: red; font-weight: bold"');
  });
});

describe('sanitizeHtml URL 协议', () => {
  it.each([
    ['制表符插入协议', 'java&#x09;script:alert(1)'],
    ['换行插入协议', 'java&#x0A;script:alert(1)'],
    ['回车插入协议', 'java&#x0D;script:alert(1)'],
    ['协议冒号前制表符', 'javascript&#x09;:alert(1)'],
    ['前置控制字符', '&#x01;javascript:alert(1)'],
    ['前置空格', ' javascript:alert(1)'],
    ['大写混写', 'JaVaScRiPt:alert(1)'],
    ['vbscript 协议', 'vbscript:msgbox(1)'],
  ])('应该移除脚本协议链接 当 href 含%s时', (_name, href) => {
    const html = sanitizeHtml(`<a href="${href}">链接</a>`);
    expect(html).not.toMatch(/href=/i);
    expect(html).toContain('链接');
  });

  it.each([
    ['制表符伪装 ftp', 'ft&#x09;p://example.com/a'],
    ['换行伪装 ftp', 'f&#x0A;tp://example.com/a'],
    ['前置控制字符伪装 ftp', '&#x01;ftp://example.com/a'],
  ])('应该移除控制字符伪装的非白名单协议 当 href 含%s时', (_name, href) => {
    const html = sanitizeHtml(`<a href="${href}">链接</a>`);
    expect(html).not.toMatch(/href=/i);
    expect(html).toContain('链接');
  });

  it('应该保留控制字符归一后仍是 http 的链接', () => {
    const clean = sanitizeHtml('<a href="ht&#x09;tp://example.com/a">链接</a>');
    expect(clean).toMatch(/href="ht\ttp:\/\/example\.com\/a"/);
  });

  it('应该按用途限制 data 链接', () => {
    const clean = sanitizeHtml(
      '<img src="data:image/png;base64,iVBORw0KGgo="><img src="data:image/svg+xml;base64,PHN2Zz48L3N2Zz4="><img src="data:text/html;base64,AAA"><a href="data:text/html,<script>alert(1)</script>">数据链接</a>',
    );
    expect(clean).toContain('src="data:image/png;base64,iVBORw0KGgo="');
    expect(clean).not.toContain('image/svg+xml');
    expect(clean).not.toContain('data:text/html');
    expect(clean).not.toContain('href=');
    expect(clean).toContain('数据链接');
  });
});

describe('sanitizeHtml 内联样式', () => {
  it('应该只保留常见排版样式 当 style 含定位与外部资源时', () => {
    const clean = sanitizeHtml(
      '<p style="position: fixed; top: 0; left: 0; z-index: 9999; background-image: url(https://evil.example/x.png); color: red; font-weight: bold; text-align: center">正文</p>',
    );
    expect(clean).toContain('color: red');
    expect(clean).toContain('font-weight: bold');
    expect(clean).toContain('text-align: center');
    expect(clean).not.toMatch(/position|top|left|z-index|background|url\(/i);
  });

  it('应该移除任意 class 当 class 可能命中宿主样式时', () => {
    const clean = sanitizeHtml('<p class="el-overlay" style="color: red">正文</p>');
    expect(clean).not.toContain('class=');
    expect(clean).toContain('style="color: red"');
    expect(clean).toContain('正文');
  });

  it.each([
    ['超大字号', 'font-size: 5000px'],
    ['超大行高', 'line-height: 9999px'],
    ['超大行高倍率', 'line-height: 99'],
    ['负缩进', 'text-indent: -9999px'],
    ['超长缩进', 'text-indent: 9000px'],
    ['百分比缩进', 'text-indent: 900%'],
    ['相对字号 em', 'font-size: 4em'],
    ['相对字号 rem', 'font-size: 4rem'],
    ['百分比字号', 'font-size: 200%'],
  ])('应该移除越界排版数值 当 style 含%s时', (_name, declaration) => {
    const clean = sanitizeHtml(`<p style="${declaration}; color: red">正文</p>`);
    expect(clean).not.toContain(declaration.split(':')[0]);
    expect(clean).toContain('style="color: red"');
  });

  it('应该保留合理范围内的排版数值', () => {
    const clean = sanitizeHtml(
      '<p style="font-size: 16px; line-height: 1.5; text-indent: 2em; letter-spacing: 1px">正文</p>',
    );
    expect(clean).toContain('style="font-size: 16px; line-height: 1.5; text-indent: 2em; letter-spacing: 1px"');

    const keyword = sanitizeHtml('<p style="font-size: large; text-indent: 2em">正文</p>');
    expect(keyword).toContain('font-size: large');
    expect(keyword).toContain('text-indent: 2em');

    const point = sanitizeHtml('<p style="font-size: 12pt">正文</p>');
    expect(point).toContain('font-size: 12pt');
  });

  it('应该移除整个 style 属性 当只剩定位声明时', () => {
    const clean = sanitizeHtml('<div style="position: fixed; inset: 0">x</div>');
    expect(clean).not.toContain('style=');
  });

  it('重复清洗应保持同一输出 当多次调用共用同一个净化实例时', () => {
    const input = '<p style="color: red; position: fixed">x</p>';
    const first = sanitizeHtml(input);
    expect(first).toBe('<p style="color: red">x</p>');
    for (let i = 0; i < 5; i++) expect(sanitizeHtml(input)).toBe(first);
  });
});

describe('sanitizeHtml 图片尺寸', () => {
  it('应该按比例收缩超大图片尺寸', () => {
    const clean = sanitizeHtml('<img src="/ok.png" width="1800" height="1400" alt="图">');
    expect(clean).toContain('src="/ok.png"');
    expect(clean).toContain('width="1024"');
    expect(clean).toContain('height="796"');
    expect(clean).toContain('alt="图"');
  });

  it('应该只收缩超过上限的一边', () => {
    const clean = sanitizeHtml('<img src="/ok.png" width="1800"><img src="/ok.png" height="1400">');
    expect(clean).toContain('width="1024"');
    expect(clean).toContain('height="1024"');
    expect(clean).not.toContain('1800');
    expect(clean).not.toContain('1400');
    expect(clean).not.toContain('NaN');
  });

  it('应该保留合理图片尺寸与宽高比', () => {
    const clean = sanitizeHtml('<img src="/ok.png" width="320" height="240">');
    expect(clean).toBe('<img src="/ok.png" width="320" height="240">');
  });

  it('应该移除无效尺寸属性', () => {
    const clean = sanitizeHtml('<img src="/ok.png" width="100%" height="abc">');
    expect(clean).toContain('src="/ok.png"');
    expect(clean).not.toContain('width=');
    expect(clean).not.toContain('height=');
  });

  it('应该保留正常显式宽高 当声明比例与常见图片一致时', () => {
    const clean = sanitizeHtml('<img src="/ok.png" width="160" height="120">');
    expect(clean).toBe('<img src="/ok.png" width="160" height="120">');
  });

  it('应该拒绝溢出数值尺寸 当宽高为超长数字时', () => {
    const huge = '9'.repeat(400);
    const clean = sanitizeHtml(`<img src="/ok.png" width="${huge}" height="1400">`);
    expect(clean).not.toContain('NaN');
    expect(clean).not.toContain('width=');
    expect(clean).toContain('height="1024"');
  });

  it('应该保留无声明尺寸的图片并交由 CSS 限制', () => {
    expect(sanitizeHtml('<img src="/ok.png">')).toBe('<img src="/ok.png">');
  });
});
describe('sanitizeHtml 主动内容', () => {
  it('应该整段移除 SVG 与其动画 当富文本内嵌 SVG 时', () => {
    const clean = sanitizeHtml(
      '<p>前</p><svg><a href="https://safe.example"><animate attributeName="href" values="javascript:alert(1)" dur="1s"/><text>svg</text></a></svg><p>后</p>',
    );
    expect(clean).toContain('前');
    expect(clean).toContain('后');
    expect(clean).not.toContain('<svg');
    expect(clean).not.toContain('animate');
    expect(clean).not.toContain('javascript');
    expect(clean).not.toContain('safe.example');
  });

  it('应该移除 MathML、表单、脚本与事件属性 当内容含主动元素时', () => {
    const clean = sanitizeHtml(
      '<math><mtext>x</mtext></math><form action="/x"><input onfocus="alert(1)"><button formaction="javascript:alert(2)">go</button></form><script>alert(3)</script><p onclick="alert(4)">正文</p>',
    );
    expect(clean).not.toMatch(/math|mtext|form|input|button|script|onfocus|onclick|javascript/i);
    expect(clean).toContain('正文');
  });

  it('应该移除 srcset 与 iframe 等可绕过 URL 检查的内容', () => {
    const clean = sanitizeHtml(
      '<img src="/ok.png" srcset="https://evil.example/x.png 1x"><iframe srcdoc="<script>alert(1)</script>"></iframe>',
    );
    expect(clean).toContain('src="/ok.png"');
    expect(clean).not.toContain('srcset');
    expect(clean).not.toContain('srcdoc');
    expect(clean).not.toContain('iframe');
  });
});
