# 第7章 菜单系统

> 本章介绍魔方的菜单系统，包括菜单的自动注册、手动配置、图标设置和可见性控制。
> 
> 菜单是用户访问系统功能的入口，合理的菜单结构可以提升用户体验。

---

## 7.1 菜单树接口 GetMenuTree

### 菜单树结构

魔方的菜单采用树形结构组织：

```
根菜单
├── 系统管理
│   ├── 用户管理
│   ├── 角色管理
│   └── 菜单管理
├── 日志管理
│   ├── 操作日志
│   └── 访问日志
└── 业务管理
    ├── 产品管理
    └── 订单管理
```

### 获取菜单树

```csharp
// 获取当前用户可见的菜单树
var menus = Menu.GetMyMenu();

// 获取所有菜单
var allMenus = Menu.FindAllWithCache();

// 获取指定父菜单下的子菜单
var children = Menu.FindAllByParentId(parentId);
```

### 菜单实体属性

| 属性 | 类型 | 说明 |
|------|------|------|
| Id | Int32 | 菜单ID |
| Name | String | 菜单名称 |
| DisplayName | String | 显示名称 |
| ParentId | Int32 | 父菜单ID |
| Url | String | 链接地址 |
| Icon | String | 图标类名 |
| Sort | Int32 | 排序序号 |
| Visible | Boolean | 是否可见 |
| Enable | Boolean | 是否启用 |
| Permission | String | 权限标识 |

---

## 7.2 菜单自动注册

### 控制器自动扫描

魔方在启动时自动扫描所有控制器，并注册菜单：

```csharp
// 使用 Menu 特性标记控制器
[Menu("产品管理", Icon = "fa-box")]
[AdminArea]
public class ProductController : EntityController<Product>
{
}
```

### MenuAttribute 特性

```csharp
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class MenuAttribute : Attribute
{
    /// <summary>菜单名称</summary>
    public String Name { get; set; }
    
    /// <summary>图标</summary>
    public String Icon { get; set; }
    
    /// <summary>排序</summary>
    public Int32 Order { get; set; }
    
    /// <summary>父菜单名称</summary>
    public String Parent { get; set; }
    
    /// <summary>是否可见</summary>
    public Boolean Visible { get; set; } = true;
}
```

### 自动注册规则

1. **扫描所有 Area 下的控制器**
2. **读取 Menu 特性配置**
3. **根据 Area 名称创建父菜单**
4. **按 Order 排序**
5. **区域外控制器不参与区域扫描**：没有 `[EntityAuthorize]` 或仅登录（无权限位）不建菜单；显式声明权限位时只创建一个不可见的功能权限项（`Type=功能`），供角色权限配置
6. **启动清理**：历史版本把区域外控制器扫描成菜单的数据会在启动时清理，无权限位的删除，有权限位的保留并隐藏

```csharp
// 示例：Admin 区域下的控制器
namespace MyApp.Areas.Admin.Controllers
{
    [Menu("产品管理", Order = 10)]
    public class ProductController : EntityController<Product>
    {
        // 自动注册到 "Admin" 父菜单下
        // 菜单名称：产品管理
        // 排序：10
    }
}
```

---

## 7.3 菜单手动配置

### 通过代码配置

在应用启动时手动注册菜单：

```csharp
public class Startup
{
    public void Configure(IApplicationBuilder app)
    {
        // 注册菜单
        RegisterMenus();
    }
    
    private void RegisterMenus()
    {
        // 创建父菜单
        var parent = Menu.FindByName("业务管理");
        if (parent == null)
        {
            parent = new Menu
            {
                Name = "业务管理",
                DisplayName = "业务管理",
                Icon = "fa-briefcase",
                Sort = 100,
                Visible = true
            };
            parent.Insert();
        }
        
        // 创建子菜单
        var menu = Menu.FindByName("产品管理");
        if (menu == null)
        {
            menu = new Menu
            {
                Name = "产品管理",
                DisplayName = "产品管理",
                ParentId = parent.Id,
                Url = "/Admin/Product",
                Icon = "fa-box",
                Sort = 10,
                Visible = true
            };
            menu.Insert();
        }
    }
}
```

### 通过数据库配置

直接在数据库中管理菜单：

```sql
-- 插入父菜单
INSERT INTO Menu (Name, DisplayName, ParentId, Icon, Sort, Visible)
VALUES ('业务管理', '业务管理', 0, 'fa-briefcase', 100, 1);

-- 插入子菜单
INSERT INTO Menu (Name, DisplayName, ParentId, Url, Icon, Sort, Visible)
VALUES ('产品管理', '产品管理', @ParentId, '/Admin/Product', 'fa-box', 10, 1);
```

### 菜单权限配置

为菜单配置访问权限：

```csharp
// 获取菜单
var menu = Menu.FindByName("产品管理");

// 设置权限
menu.Permission = "ProductController";  // 关联控制器

// 配置角色权限
var role = Role.FindByName("管理员");
role.Set(menu.Id, PermissionFlags.All);  // 赋予所有权限
role.Update();
```

---

## 7.4 菜单图标与排序

### 图标配置

魔方支持多种图标库：

```csharp
// Font Awesome 图标
[Menu("用户管理", Icon = "fa-users")]

// Bootstrap Icons
[Menu("设置", Icon = "bi-gear")]

// 自定义图标类
[Menu("首页", Icon = "icon-home")]
```

**常用图标**：

| 功能 | Font Awesome | 说明 |
|------|--------------|------|
| 首页 | fa-home | 仪表盘/首页 |
| 用户 | fa-user / fa-users | 用户管理 |
| 设置 | fa-cog / fa-cogs | 系统设置 |
| 日志 | fa-file-text | 日志查看 |
| 统计 | fa-bar-chart | 数据统计 |
| 订单 | fa-shopping-cart | 订单管理 |
| 产品 | fa-box / fa-cube | 产品管理 |

### 排序配置

```csharp
// 通过特性配置排序
[Menu("产品管理", Order = 10)]
[Menu("订单管理", Order = 20)]
[Menu("用户管理", Order = 30)]

// 通过代码调整排序
var menu = Menu.FindByName("产品管理");
menu.Sort = 5;  // 数值越小越靠前
menu.Update();
```

### 批量调整排序

```csharp
// 获取同级菜单
var menus = Menu.FindAllByParentId(parentId)
    .OrderBy(m => m.Sort)
    .ToList();

// 重新排序
for (int i = 0; i < menus.Count; i++)
{
    menus[i].Sort = (i + 1) * 10;
    menus[i].Update();
}
```

---

## 7.5 菜单可见性控制

### 基于角色的可见性

```csharp
// 检查当前用户是否有菜单访问权限
var menu = Menu.FindByName("产品管理");
var user = ManageProvider.User as IUser;

if (user.Has(menu, PermissionFlags.Detail))
{
    // 用户有访问权限，显示菜单
}
```

### 隐藏菜单

```csharp
// 隐藏菜单（不在导航中显示，但可以直接访问）
[Menu("内部工具", Visible = false)]
public class InternalToolController : EntityController<Tool>
{
}

// 通过代码隐藏
var menu = Menu.FindByName("内部工具");
menu.Visible = false;
menu.Update();
```

### 条件性显示

```csharp
// 根据配置决定是否显示
protected override Boolean GetMenuVisible(Menu menu)
{
    // 只在开发环境显示调试菜单
    if (menu.Name == "调试工具")
        return Runtime.IsDebug;
    
    // 只对特定租户显示
    if (menu.Name == "高级功能")
        return CurrentTenant?.Level >= 2;
    
    return base.GetMenuVisible(menu);
}
```

### 动态菜单

```csharp
// 根据业务数据动态生成菜单
public List<Menu> GetDynamicMenus()
{
    var menus = new List<Menu>();
    
    // 获取用户有权限的项目
    var projects = Project.FindAllByUserId(CurrentUser.Id);
    
    foreach (var project in projects)
    {
        menus.Add(new Menu
        {
            Name = $"Project_{project.Id}",
            DisplayName = project.Name,
            Url = $"/Project/Detail/{project.Id}",
            Icon = "fa-folder"
        });
    }
    
    return menus;
}
```

---

## 7.6 菜单搜索

菜单规模变大后（数百个菜单），逐级查找效率很低。魔方在导航栏提供菜单模糊搜索：输入关键字即可下拉匹配，选中后直接打开页面并定位模块与左侧菜单。两端都由配置项 `EnableMenuSearch` 控制（UI 分类，默认 `true`），可在「系统设置 → 魔方设置」关闭，关闭后搜索入口整体不渲染。

### 权限口径

搜索结果与导航**同源过滤**，当前用户没有权限的菜单搜不到：

- **MVC 版**：与左侧菜单相同的 `MenuHelper.FilterAvailable` + `IMenuFactory.GetMySubMenus(..., user, true)` 权限链路；开启多租户时按 `MenuHelper.CheckVisible(menu, isTenant)` 过滤租户/后台菜单。
- **API 版**：直接使用 `/Cube/MenuTree` 返回的菜单树，该接口已按当前用户角色过滤。

隐藏菜单（`Visible=false`，如基本设置/系统设置/星尘设置等设置页、用户在线等内部页）同样参与搜索：它们不显示在导航里，但页面真实存在且可被链接打开，因此也应能被搜到并直接跳转。仅排除无 `Url` 的分类节点，以及本站未部署控制器的菜单（`IsMenuAvailable`）。搜索不会额外暴露 `FullName`、权限子项等内部结构。

### 匹配规则

- 匹配显示名、菜单名、URL、拼音全拼与首字母，并支持父级路径匹配，忽略大小写；
- 空格分隔多个关键字时要求全部命中（如「系统 用户」可命中「系统管理 / 用户」，「xitong yh」可命中「系统管理 / 用户」）；
- 没有使用界面语言的限制：拼音按库中源文显示名（通常是中文）在后端预计算，英文界面下同样可以用 `yonghu`、`yh` 搜索；
- 结果按「最近使用 → 完全相同 → 显示名前缀 → 首字母前缀 → 全拼前缀 → 名称前缀 → 包含 → 父级路径 → URL 包含」排序，同优先级按路径长度升序；弹窗搜索最多 20 条，侧边栏内联搜索最多 10 条；
- 最近使用记录保存在浏览器 localStorage（键 `cube-menu-search-recent`，最多 12 条），输入框为空时展示前 8 条。

> 搜索数据是随外壳/菜单树一次性下发的本地索引，数百个菜单（实测 50 个菜单约 12 KB，300 个约 75 KB，gzip 后 10–20 KB）无需额外搜索接口。若菜单规模达到上千条、或需要跨租户/跨数据源检索，再引入服务端搜索接口（如 `/Admin/Index/SearchMenu`、`/Cube/SearchMenu`）替换本地索引即可，前端交互与定位逻辑不变。

### MVC 版实现

外壳页面（Skin=layui 或 ACE）在渲染时由 `IndexController.GetMenuSearch()` 生成全量可搜索菜单，写入 `ViewBag.MenuSearch`，由 `Views/Shared/_MenuSearch.cshtml` 序列化到页面内置的 JSON 中，**不新增任何搜索接口**，前端纯内存过滤：

| 文件 | 说明 |
| --- | --- |
| `NewLife.CubeNC/Membership/MenuHelper.BuildSearchMenus` | 权限过滤后的菜单树 → 扁平搜索数据（模块、层级路径、URL 归一化、全拼/首字母） |
| `NewLife.CubeNC/Views/Shared/_MenuSearch.cshtml` | 搜索框、结果面板、内置 JSON 数据 |
| `NewLife.CubeNC/wwwroot/Content/js/menu-search.js` | 输入即搜、拼音匹配、最近使用、键盘上下/回车/Esc、点击外部关闭 |
| `NewLife.CubeNC/wwwroot/Content/menu-search.css` | 主题中立样式，layui 深色头部与 ACE 浅色头部各自覆盖 |

选中结果后的定位行为：

- **同模块**：layui 外壳调用 `cubeAddTab` 打开标签并展开左侧菜单；ACE 外壳设置 `#main` iframe 并高亮左侧菜单。
- **跨模块**：跳转 `?module=<模块>` 重载外壳，layui 通过 `#<url>`、ACE 通过 `&page=<url>` 自动展开定位。
- `NewWindow` 菜单直接新窗口打开。

### API 版实现

官方 Vue 皮肤（TopMenu 默认布局、Cyber 布局）直接使用已加载的 `menuStore.flatMenus` 本地搜索，不额外请求接口；`/Cube/MenuTree` 为每个菜单下发 `pinYin`/`initials` 供拼音匹配。开关经 `/Cube/Site` 的 `features.menuSearch` 下发。`SearchBar` 组件在 `icon` 模式点击弹出搜索面板，`box` 模式使用内联下拉；MVC 与 API 两端使用同一 localStorage 键 `cube-menu-search-recent` 保存最近使用记录。

API 版菜单同样支持 `NewWindow` 与站外地址：

- `NewWindow=true`：菜单点击（含导航与搜索）新窗口打开服务端页面，适合非实体控制器的自包含 HTML/自定义页；
- `Url` 以 `http(s)://` 或 `//` 开头：整页跳转，不进入 vue-router，也不注册前端路由；
- 其余相对路径仍走 SPA 前端路由，未命中自定义视图时由 `/meta` 动态页兜底。

---

## 菜单最佳实践

### 1. 菜单层级建议

```
推荐：最多3级菜单
├── 一级菜单（功能模块）
│   ├── 二级菜单（具体功能）
│   │   └── 三级菜单（子功能）[可选]
```

### 2. 命名规范

| 类型 | 建议 | 示例 |
|------|------|------|
| 模块菜单 | 名词 | 用户管理、订单管理 |
| 功能菜单 | 动词+名词 | 用户列表、添加用户 |
| 工具菜单 | 简洁明了 | 导入、导出、设置 |

### 3. 图标一致性

同一层级的菜单图标风格应保持一致：

```csharp
// 好的做法：同一系列图标
[Menu("用户", Icon = "fa-user")]
[Menu("角色", Icon = "fa-users")]
[Menu("权限", Icon = "fa-lock")]

// 避免：图标风格混乱
[Menu("用户", Icon = "fa-user")]
[Menu("角色", Icon = "bi-people")]  // 混用图标库
```

### 4. 性能优化

```csharp
// 使用缓存获取菜单
var menus = Menu.FindAllWithCache();

// 避免在循环中查询菜单
foreach (var item in list)
{
    // 不好：每次循环都查询
    // var menu = Menu.FindByName(item.MenuName);
    
    // 好：使用缓存字典
    var menu = menuDict.GetValueOrDefault(item.MenuName);
}
```

---

## 本章小结

通过本章学习，你应该掌握了：

1. **菜单树结构**：理解菜单的层级组织方式
2. **自动注册**：使用 MenuAttribute 特性自动注册菜单
3. **手动配置**：通过代码或数据库手动管理菜单
4. **图标与排序**：配置菜单图标和显示顺序
5. **可见性控制**：根据权限和条件控制菜单显示

**下一步**：

- 学习 [权限系统](PERM-权限系统.md) 了解菜单权限控制
- 了解 [视图体系](MVC-视图体系.md) 的导航栏定制

---

## 参考资源

- [魔方功能特点与最佳实践](https://newlifex.com/cube/feature)
- [角色菜单与权限控制](https://newlifex.com/cube/permission)
