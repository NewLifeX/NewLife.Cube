# 第35章 快速开始（WebAPI版）

> 本章介绍第三代魔方（WebAPI版）的快速入门，包括项目创建、配置和与 MVC 版的区别。

---

## 35.1 创建 WebAPI 项目

### 使用 Visual Studio 创建

1. **新建项目**
   - 打开 Visual Studio 2022
   - 选择"创建新项目"
   - 选择"ASP.NET Core Web API"模板
   - 设置项目名称，如 `MyApp.WebApi`
   - 选择 .NET 8.0（或更高版本）
   - 勾选"启用 OpenAPI 支持"

2. **安装 NuGet 包**
   ```
   Install-Package NewLife.Cube
   ```

3. **配置 Program.cs**
   ```csharp
   using NewLife.Cube;
   
   var builder = WebApplication.CreateBuilder(args);
   
   // 添加控制器
   builder.Services.AddControllers();
   
   // 添加魔方 WebAPI
   builder.Services.AddCube();
   
   // 添加 Swagger
   builder.Services.AddEndpointsApiExplorer();
   builder.Services.AddSwaggerGen();
   
   var app = builder.Build();
   
   // 使用魔方
   app.UseCube(app.Environment);
   
   if (app.Environment.IsDevelopment())
   {
       app.UseSwagger();
       app.UseSwaggerUI();
   }
   
   app.UseHttpsRedirection();
   app.UseAuthorization();
   app.MapControllers();
   
   app.Run();
   ```

### 使用命令行创建

```bash
# 创建 WebAPI 项目
dotnet new webapi -n MyApp.WebApi

# 进入项目目录
cd MyApp.WebApi

# 添加魔方包
dotnet add package NewLife.Cube

# 运行项目
dotnet run
```

---

## 35.2 与 MVC 版的区别

### 包引用对比

| 版本 | NuGet 包 | 说明 |
|------|----------|------|
| MVC 版（第二代） | `NewLife.Cube.Core` | 服务端渲染，包含完整视图 |
| WebAPI 版（第三代） | `NewLife.Cube` | 前后端分离，只提供 API |

### 功能对比

| 功能 | MVC 版 | WebAPI 版 |
|------|--------|-----------|
| 视图渲染 | ✅ Razor 服务端渲染 | ❌ 无视图，由 SPA 渲染 |
| 管理界面 | ✅ 内置 | ✅ 引用前端皮肤包即可获得完整界面 |
| API 接口 | ✅ 支持 | ✅ 主要形态，统一信封与 `/meta` |
| Swagger | ◐ 需额外配置 | ✅ 推荐使用 `NewLife.Cube.Swagger` |
| 前端技术 | Razor + 主题皮肤 | Vue / React / Angular / Svelte 等 SPA 皮肤 |
| 前端公共逻辑 | 视图内共享 | `@newlifex/cube` 共享包（认证/字段/列表/词表） |

### 控制器基类对比

```csharp
// MVC 版：继承 EntityController
public class StudentController : EntityController<Student>
{
    // 同时支持视图和 API
}

// WebAPI 版：继承 EntityController，由基类提供路由与 [ApiController]
[SchoolArea]
public class StudentController : EntityController<Student>
{
    // 基类已提供 /api/School/Student 的 CRUD、/meta、导入导出、/charts 等端点
    // 不要重复声明 [Route] 与 [ApiController]
}
```

---

## 35.3 配置说明

### appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "ConnectionStrings": {
    "Membership": "Data Source=..\\Data\\Membership.db;Provider=SQLite",
    "Cube": "MapTo=Membership",
    "Log": "MapTo=Membership"
  },
  "CubeSetting": {
    "EnableTenant": false,
    "TokenExpire": 7200,
    "JwtSecret": "your-jwt-secret-key-here",
    "CorsOrigins": "*"
  }
}
```

### 跨域配置

```csharp
// 在 AddCube 中已自动配置 CORS
// 可通过 CubeSetting.CorsOrigins 设置允许的来源

// 自定义跨域
builder.Services.AddCors(options =>
{
    options.AddPolicy("MyPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// 使用
app.UseCors("MyPolicy");
```

---

## 35.4 配合 Swagger 文档

### 安装 Swagger 包

```bash
dotnet add package NewLife.Cube.Swagger
```

### 配置 Swagger

```csharp
using NewLife.Cube.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCube();

// 添加魔方 Swagger
builder.Services.AddCubeSwagger();

var app = builder.Build();

app.UseCube(app.Environment);

// 使用 Swagger
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "MyApp API V1");
});

app.MapControllers();
app.Run();
```

### Swagger 区域分组

魔方会自动按区域对 API 进行分组：

```csharp
// Admin 区域的控制器会分到 Admin 组
[AdminArea]
[Route("api/admin/[controller]")]
public class UserController : EntityController<User> { }

// School 区域的控制器会分到 School 组
[SchoolArea]
[Route("api/school/[controller]")]
public class StudentController : EntityController<Student> { }
```

---

## 35.5 前后端分离架构

### 架构图

```
┌─────────────────┐     ┌─────────────────┐
│   前端应用      │     │   后端 API      │
│   Vue/React     │ ←→  │   NewLife.Cube  │
│   localhost:3000│     │   localhost:5000│
└─────────────────┘     └─────────────────┘
         ↓                      ↓
    ┌─────────────────────────────────┐
    │           数据库                │
    │     SQLite/MySQL/MSSQL          │
    └─────────────────────────────────┘
```

### 开发流程

1. **后端开发**
   - 创建实体类
   - 创建控制器
   - 配置路由
   - 编写业务逻辑

2. **前端开发**
   - 调用后端 API
   - 获取字段元数据
   - 动态渲染表单
   - 处理 CRUD 操作

### 典型 API 交互

```javascript
// 前端调用示例（JavaScript）

// 1. 登录获取令牌（服务端点不带 /api 前缀）
const loginResult = await fetch('/Auth/Login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ username: 'admin', password: '123456' })
});
const { data: login } = await loginResult.json();
const token = login?.accessToken;

// 2. 获取页面元数据（实体端点带 /api 与 Area）
const metaResult = await fetch('/api/School/Student/meta', {
    headers: { 'Authorization': `Bearer ${token}` }
});
const { data: meta } = await metaResult.json();

// 3. 获取数据列表
const listResult = await fetch('/api/School/Student?pageIndex=1&pageSize=20', {
    headers: { 'Authorization': `Bearer ${token}` }
});
const { data, page } = await listResult.json();

// 4. 添加数据
const addResult = await fetch('/api/School/Student', {
    method: 'POST',
    headers: {
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
    },
    body: JSON.stringify({ name: '张三', classId: 1 })
});
```

---

## 35.6 示例项目 UserCenter

### 项目结构

```
UserCenter/
├── Controllers/
│   ├── HomeController.cs
│   └── Areas/
│       └── School/
│           └── Controllers/
│               ├── StudentController.cs
│               └── ClassController.cs
├── Data/
│   ├── Student.cs
│   └── Class.cs
├── Models/
│   └── StudentInput.cs
├── Program.cs
├── appsettings.json
└── UserCenter.csproj
```

### 核心代码

**Program.cs**
```csharp
using NewLife.Cube;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCube();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseCube(app.Environment);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
```

**StudentController.cs**
```csharp
using NewLife.Cube;
using NewLife.Web;

namespace UserCenter.Areas.School.Controllers;

// Area 特性提供 /api/{area}/{controller} 的路由段与菜单归属；
// 路由与 [ApiController] 由基类 ControllerBaseX 统一提供，无需重复声明
[SchoolArea]
public class StudentController : EntityController<Student>
{
    static StudentController()
    {
        ListFields.RemoveField("Password", "Remark");
        ListFields.AddField("ClassName", "ClassId");
    }

    protected override IEnumerable<Student> Search(Pager p)
    {
        var classId = p["classId"].ToInt(-1);
        var name = p["Q"];

        return Student.Search(classId, name, p);
    }
}
```

### 运行示例

```bash
# 克隆示例项目
git clone https://github.com/NewLifeX/NewLife.Cube.git

# 进入 WebAPI 示例目录
cd NewLife.Cube/UserCenter

# 运行
dotnet run

# 访问 Swagger
# http://localhost:5000/swagger
```

---

## 35.7 认证与授权

### 登录接口

服务控制器（`Auth`/`Sso`）由 `[Route("[controller]/[action]")]` 暴露，**不带 `/api` 前缀**：

| 接口 | 方法 | 说明 |
|------|------|------|
| `/Auth/Login` | POST | 用户名密码登录，返回访问令牌与刷新令牌 |
| `/Auth/Refresh` | POST | 用刷新令牌换取新的访问令牌 |
| `/Auth/LoginConfig` | GET | 登录页配置（是否允许密码/短信/邮件登录等） |

登录结果放在 `data` 里，字段为 `accessToken` / `refreshToken`（响应格式见 [WebAPI接口规范](WebAPI接口规范.md) 36.3）。

### 令牌传递方式

令牌来源依次为 `Authorization`、`X-Token`、`?token=`、`?jwtToken=` 与 Cookie `token-{系统名}`，401/403 报文格式统一见 [WebAPI接口规范](WebAPI接口规范.md) 36.9。最常用的是请求头：

```http
Authorization: Bearer {token}
X-Token: {token}
```

只接受三段式 JWT；`X-Token`、query 令牌与 Cookie 仅作兼容，新代码统一用 `Authorization` 头。

### 需要认证的接口

实体控制器基类已内置权限校验，业务代码只需继承 `EntityController<T>` 并重写 `Search`：

```csharp
// 基类已按 PermissionFlags.Detail 校验权限，无需重复标注
public class StudentController : EntityController<Student>
{
    protected override IEnumerable<Student> Search(Pager p)
    {
        var classId = p["classId"].ToInt(-1);
        return Student.Search(classId, p["Q"], p);
    }
}
```

完整路由、响应信封、错误码与异常边界见 [WebAPI接口规范](WebAPI接口规范.md)。

---

## 35.8 接入前端皮肤（推荐路径）

WebAPI 版只提供 API，管理界面由前端皮肤提供。最省事的做法是引用官方皮肤 NuGet 包，无需前端开发：

```xml
<!-- 任选其一；皮肤包只提供静态前端，控制器仍由 NewLife.Cube + 业务项目提供 -->
<PackageReference Include="NewLife.Cube.Vue" Version="1.1.*" />
```

```csharp
using NewLife.Cube;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddCube();

var app = builder.Build();

// UseCube 自动发现已引用的皮肤包，注册嵌入式静态资源与 SPA 回退
app.UseCube(app.Environment);

// MapControllers 必须在 UseCube 之后：API 端点优先，SPA 回退兜底
app.MapControllers();

app.Run();
```

- **不需要**额外调用 `UseVue`、`MapFallbackToFile` 或 `UseStaticFiles`；皮肤包把 `wwwroot` 编译进 DLL，由 `UseCube` 统一注册。
- 多皮肤包可同时引用；通过 `CubeSetting.SpaSkin` 切换，或代码强制 `app.UseCubeSkin(skin: "Vue")`。
- 皮肤包版本应与 `NewLife.Cube` 同批次（日期后缀一致），避免前端与后端契约错位。
- 发布时确认包内含 `wwwroot/index.html`；缺失时打包会直接报错。
- 皮肤选择、嵌入式资源与回退细节见《[内置前端皮肤](内置前端皮肤.md)》；功能完整度验收见《[皮肤功能清单](../UI设计/皮肤功能清单.md)》。

**最短验收路径**：打开首页看到登录页 → 登录 → 菜单 → 任意实体列表 → 新增/编辑 → 刷新页面不 404。

## 35.9 自建 SPA 接入

如果要自己写 Vue/React/Angular/Svelte 前端，优先使用框架无关的 `@newlifex/cube`，不要重新实现认证、字段映射与列表编排：

```ts
import { createCubeApi } from '@newlifex/cube';

const api = createCubeApi({ baseURL: '/', tokenStorage: localStorage });

// 1. 登录（服务路由不带 /api）
const login = await api.user.login({ username: 'admin', password: 'admin' });
// login.data.accessToken / refreshToken

// 2. 用户与菜单
const info = await api.user.info();
const menus = await api.menu.getMenuTree();

// 3. 页面元数据（实体路由带 /api/{area}/{controller}）
const meta = await api.page.getPage('/api/Admin/User');

// 4. 列表与 CRUD
const list = await api.page.getList('/api/Admin/User', { pageIndex: 1, pageSize: 20 });
```

接入要点：

1. **路径前缀**：`/Auth`、`/Sso`、`/Mfa`、`/Notify`、`/Ai`、`/Cube/*` 不带 `/api`；实体与后台控制器为 `/api/{area}/{controller}/...`。
2. **元数据驱动**：列表列、查询项、表单字段、工具栏按钮全部来自 `/meta`；字段名与提示取后端，禁止前端手写字段标签。
3. **统一信封**：只按 `code === 0` 判成功；`401/403`、`-2 fieldErrors`、`-6 captcha`、`-7 mfaToken`、`429` 都要处理。
4. **权限**：按 `menuId + requiredPermissions + UserInfo.permission` 控制按钮；后端仍强校验。
5. **刷新与退出**：`/Auth/Refresh` 轮换令牌；401 清理并跳登录；SSE 等场景用一次性 ticket，不把令牌放 URL。
6. **验收**：按《[皮肤功能清单](../UI设计/皮肤功能清单.md)》的 P0/P1/P2 逐项实现；设计交互按《[皮肤设计规范](../UI设计/皮肤设计规范.md)》核对。

> `@newlifex/cube` 的入口：`@newlifex/cube`（框架无关）、`/pinia`（Vue）、`/zustand`（React）、`/i18n`（11 语词表）。

---

## 本章小结

本章介绍了 WebAPI 版魔方的快速入门：

1. **项目创建**：使用 VS 或命令行创建 WebAPI 项目
2. **与 MVC 版的区别**：前后端分离，只提供 API；管理界面由皮肤包提供
3. **配置说明**：连接字符串、跨域、JWT
4. **Swagger 集成**：API 文档自动生成
5. **前后端分离架构**：典型的开发流程
6. **前端皮肤接入**：引用 NuGet 皮肤包即可开箱即用；自建 SPA 复用 `@newlifex/cube`
7. **功能验收**：按《[皮肤功能清单](../UI设计/皮肤功能清单.md)》的 P0/P1/P2 逐项核对

WebAPI 版魔方适合构建现代化的前后端分离应用。

---

**下一章**：[WebAPI接口规范](WebAPI接口规范.md) - 了解魔方 API 的标准规范
