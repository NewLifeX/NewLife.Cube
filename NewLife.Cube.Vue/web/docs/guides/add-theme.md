# 新增主题

## 规则

主题只改变 Element Plus 语义颜色；页面布局和组件代码不得为某个主题写特例。完整 UI 约束见 [ui-spec.md](../standards/ui-spec.md)。

## 步骤

1. 在 `core/themes/<name>.css` 新建主题文件：分别声明 `html[data-theme='<name>']`（浅色）与 `html.dark[data-theme='<name>']`（深色），覆盖主色 / 语义色及其明暗变体、页面 / 卡片 / 填充 / 边线 / 文字等 `--el-*` 语义令牌；确需新设计系统自定义 token 时先登记 `scripts/custom-tokens-allow.json`。
2. 在 `core/themes/index.ts` 静态引入主题 CSS（首屏即生效，避免按需加载导致闪烁），并在 `THEME_CSS_FILES` 保留映射。
3. 在 `core/composables/useTheme.ts` 扩展 `ThemeFamily`、`THEME_FAMILIES` 与 `THEME_GROUPS`，补齐全部语言的 `theme.*` 词条；主题卡缩略图色在 `core/themes/previews.css` 的 `.theme-preview[data-preview-family]` 中声明。
4. 切换新主题，检查 Element Plus 按钮、表格、输入框、分页、错误状态与 Tailwind 语义类是否同步变化。
5. 若新增的是可复用的主题策略而非单个主题值，补 ADR 和 UI 规范；不要创建 `--app-*`、`--tn` 等平行 token 层。

## 验收

- [ ] `bg-primary`、`text-primary`、`border-primary` 随主题变化。
- [ ] `bg-bg-page`、`text-text-primary`、`border-border` 在浅色/深色均可读。
- [ ] 页面没有硬编码主题颜色。
- [ ] Element Plus 官方暗色变量仍在 `core/initApp.ts` 导入。
