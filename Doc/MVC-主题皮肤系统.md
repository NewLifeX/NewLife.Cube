# 第20章 主题皮肤系统

> 本章介绍魔方的主题皮肤系统，支持多种 UI 主题切换。
> 
> 详细教程：https://newlifex.com/cube/skin

---

## 20.1 内置主题皮肤

魔方提供多种主题皮肤。`NewLife.Cube.Core` 内置 ACE、layui、Tabler 三套，无需额外安装；其余皮肤为独立兼容包且已冻结。

| 主题 | 来源 | 依赖版本 | 特点 |
|------|------|----------|------|
| ACE | Core 内置（默认） | Bootstrap 3.4.1 + ACE 主题（上游已归档） | 经典 ACE 蓝、iframe 多标签、现有系统零迁移 |
| layui | Core 内置 | layui 2.13.9 | 轻量、中文后台习惯、layui 自带多标签 |
| Tabler | Core 内置 | Tabler 1.8.1（当前最新正式版） | 现代简洁、侧栏 + 顶栏（combined）、整页导航 |
| AdminLTE | NewLife.Cube.AdminLTE（冻结） | 经典管理后台主题 |
| Metronic / Metronic8 | 独立包（冻结） | 企业级主题 |
| LayuiAdmin / ElementUI | 独立包（冻结） | Layui / ElementUI 风格 |

---

## 20.2 主题切换

### 安装主题包

ACE / layui / Tabler 已内置到 `NewLife.Cube.Core`，无需安装。旧项目如仍引用 `NewLife.Cube.Tabler`，可保留引用；新版本已改为兼容 shim，视图与静态资源由 Core 提供。

```bash
# 其它冻结主题按需安装
dotnet add package NewLife.Cube.AdminLTE
```

### 配置主题

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services.AddCube();
    
    // 使用 AdminLTE 主题
    services.AddAdminLTE();
    
    // 或使用 Tabler 主题
    // services.AddTabler();
}
```

### 运行时切换主题

```json
// appsettings.json
{
  "Cube": {
    "Theme": "Tabler",  // 内容页主题：ACE / layui / Tabler
    "Skin": "Tabler"    // 外壳皮肤：ACE / layui / Tabler
  }
}
```

> `Theme` 与 `Skin` 建议同时切换；只配置 `Skin` 时，内容页主题跟随皮肤。
>
> 设置页的 `Theme`/`Skin` 下拉保留“默认”空选项：`Theme` 为空时内容页跟随 `Skin`。Tabler 是整页导航皮肤，不能作为 iframe 内容主题；`Theme` 或 `Skin` 任一配置为 `Tabler` 时，运行时统一按整页 Tabler 渲染，避免旧配置把完整 HTML 嵌套进内容区。

### 依赖升级规则（2026-12-04）

- **同代原则**：皮肤只在其框架的同一主版本内升级到最后一个正式版（如 Bootstrap 3.3.7 → 3.4.1、layui 2.6.8 → 2.13.9），不做跨大版本重写。
- **上游停滞即冻结**：ACE 主题上游（`bopoda/ace`）2020 年起归档且无新版本，因此 ACE 保持视觉与结构不变，只升级其运行时依赖 Bootstrap 的同代补丁版。
- **layui 2.8+ 模块机制**：内置模块全部打进 `layui.js`，自定义模块必须 `layui.extend({ element_cube: 'modules/element_cube' })` 显式映射；外壳视图通过 `window.CUBE_LAYUI_BASE` 注入资源基址。
- **升级必须带 E2E**：`Category=TablerUi`、`Category=LayuiUi` 分别覆盖整页导航皮肤与 layui 外壳；两套用例通过 `DatabaseHelper.SetSkin` + `AppFixture.RestartServerAsync` 切换皮肤并在结束时恢复默认，互不污染。

### 三套内置皮肤的内容页分工

| 皮肤 | 外壳（Shell） | 内容页（列表/表单/工作台） |
| --- | --- | --- |
| ACE | `Views/ACE/_Layout.cshtml` + iframe 多标签 | `Content/ace-ui.css` 完整内容皮肤 |
| layui | `Views/layui/_Layout.cshtml`（深色侧栏 + 自带标签页） | **复用 Shared 视图**，再由 `Content/layui/css/layui_cube.css` 覆盖外观 |
| Tabler | `Views/Tabler/_Layout*.cshtml`（侧栏 + 顶栏 combined） | 复用 Shared 视图 + `Content/tabler/css/cube-tabler.css` |

> layui 不再保留自己的 `List.cshtml`/`_List_Toolbar.cshtml` 等分片（历史上是 layui 官方示例的残留，导致工具栏退化成演示按钮且缺少新增/搜索）。皮肤只负责**外壳与样式**，内容语义统一由 `Views/Shared` 提供。

### 多标签（ACE）

`CubeSetting.EnableTabs` 默认 `true`，ACE 外壳以 iframe 标签打开多个内容页，支持会话恢复与关闭操作；设置为 `false` 后完全回到单 iframe 行为。layui 使用自带多标签；Tabler 为整页导航，不使用该配置。

---

## 20.3 AdminLTE 主题

### 特点

- 基于 Bootstrap 3/4
- 丰富的组件和小部件
- 响应式布局
- 多种配色方案

### 配置选项

```csharp
services.AddAdminLTE(options =>
{
    options.Skin = "skin-blue";  // 皮肤颜色
    options.SidebarMini = true;   // 迷你侧边栏
    options.FixedLayout = true;   // 固定布局
});
```

---

## 20.4 Tabler 主题

### 特点

- 基于 Bootstrap 5
- 现代简洁设计
- 丰富的图表组件
- 深色模式支持

### 配置选项

```csharp
services.AddTabler(options =>
{
    options.DarkMode = false;     // 深色模式
    options.NavbarVariant = "dark"; // 导航栏样式
});
```

---

## 20.5 自定义主题

### 创建自定义主题

1. 创建主题项目
2. 实现 `ICubeSkin` 接口
3. 提供嵌入式视图资源

```csharp
public class MySkin : ICubeSkin
{
    public String Name => "MySkin";
    
    public void ConfigureServices(IServiceCollection services)
    {
        // 注册主题服务
    }
    
    public void Configure(IApplicationBuilder app)
    {
        // 配置主题中间件
    }
}
```

### 主题资源结构

```
MySkin/
├── Areas/
│   └── Admin/
│       └── Views/
│           └── Shared/
│               ├── _Layout.cshtml
│               ├── _Left.cshtml
│               └── ...
├── wwwroot/
│   ├── css/
│   ├── js/
│   └── images/
└── MySkinModule.cs
```

---

## 20.6 皮肤配色

### AdminLTE 配色

```css
/* 可用的皮肤类 */
.skin-blue      /* 蓝色 */
.skin-blue-light
.skin-yellow    /* 黄色 */
.skin-yellow-light
.skin-green     /* 绿色 */
.skin-green-light
.skin-purple    /* 紫色 */
.skin-purple-light
.skin-red       /* 红色 */
.skin-red-light
.skin-black     /* 黑色 */
.skin-black-light
```

### 用户自选皮肤

```csharp
// 保存用户皮肤偏好
public ActionResult SetSkin(String skin)
{
    var user = ManageProvider.User as User;
    user.Skin = skin;
    user.Update();
    
    return JsonRefresh("皮肤设置成功");
}
```

---

## 本章小结

通过本章学习，你应该掌握了：

1. **内置主题**：AdminLTE、Tabler 等主题
2. **主题切换**：安装和配置主题
3. **自定义主题**：创建自己的主题
4. **皮肤配色**：更换颜色方案

---

## 参考资源

- [魔方主题皮肤](https://newlifex.com/cube/skin)

### 10.5 主题回退（2026-12-04）

`Theme` 与 `Skin` 均可独立配置：`Theme` 为空时内容页跟随 `Skin`，仍为空回退 `ACE`。该逻辑收敛在 `NewLife.Cube.ThemeHelper.GetTheme()`，共享内容视图、`_ViewStart` 与视图定位扩展统一调用，禁止在视图里再各自兜底。
