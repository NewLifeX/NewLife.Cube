# 第19章 自定义登录与启动页

> 本章介绍如何自定义魔方的登录页和系统启动页。
> 
> 详细教程：https://newlifex.com/cube/login

---

## 19.1 自定义登录页

### 19.1.1 两种登录页实现要分开看

| 实现 | 登录页入口 | 适用场景 |
|---|---|---|
| MVC 登录页 | `Areas/Admin/Views/User/Login.cshtml` | Razor/ACE 等 MVC 皮肤 |
| Vue API 登录页 | `NewLife.Cube.Vue/web/core/pages/LoginPage.vue` | 官方 Vue SPA 皮肤及使用同一套登录组件的业务皮肤 |

Vue 登录页已经拆成三层：

- `LoginPage.vue`：租户、登录配置、密码/短信/邮箱/MFA/OAuth、注册与激活逻辑的容器
- `LoginForm.vue`：密码登录表单、前端校验、记住我
- `RegisterForm.vue`：注册表单、注册方式校验、发送验证码
- `login/AuthShell.vue`：登录外壳，包含品牌展示区、右侧表单面板、页脚及语言入口

因此自定义登录页时，优先只换外壳，不复制登录逻辑。

### 19.1.2 只调整后台品牌和文案配置

先通过站点设置和 `/Cube/Site` 配置以下品牌元素：

| 页面元素 | 配置项 |
|---|---|
| 系统名称 | 系统名、租户名或租户按语言覆盖名 |
| Logo | 租户 Logo 或 `CubeSetting.LoginLogo` |
| 左侧说明 | `CubeSetting.LoginTip` |
| 左侧背景图 | `CubeSetting.LoginBackground` |
| 版权、备案号 | `CubeSetting.Copyright`、`CubeSetting.Registration` |
| 语言入口 | `CubeSetting.EnableLanguageSwitch` 与站点语言设置 |

接口与实现：

- 匿名站点配置接口：`GET /Cube/Site`
- 配置模型：[SiteConfigModel.cs](../NewLife.Cube/Models/SiteConfigModel.cs)
- 登录配置：[Setting.cs](../NewLife.Cube/Setting.cs)
- Vue 壳层读取：[AuthShell.vue](../NewLife.Cube.Vue/web/core/pages/login/AuthShell.vue)

配置可以定制品牌、背景和页脚，但不能覆盖所有界面文案。下面固定由前端词表提供：

- 左侧副标题、主标语、标签
- 欢迎语、登录标题、登录说明
- 注册、忘记密码、验证码等界面文案

词表位置：

- 通用登录标题：[core/i18n/index.ts](../NewLife.Cube.Vue/web/core/i18n/index.ts)
- 副标题、标签、登录说明：[core/i18n/skin.ts](../NewLife.Cube.Vue/web/core/i18n/skin.ts)

如只需覆盖一组界面文案，不重做登录组件，可在应用初始化时覆盖当前语言的词表：

```ts
import i18n from '@newlifex/cube-vue/core/i18n';

i18n.global.mergeLocaleMessage('zh-CN', {
  'login.brandSubtitle': 'XX 用户中心',
  'login.workspaceBadge': '企业统一身份平台',
  'login.brandTagline': '安全接入，协同工作',
  'login.welcomeEyebrow': '欢迎登录',
  'login.formHeading': '登录 XX 管理平台',
  'login.formDescription': '请输入账号密码，进入工作台。',
  'login.brandDescription': '统一成员、权限、应用与审计入口。',
  'login.tagIdentity': '统一身份',
  'login.tagPermission': '精细权限',
  'login.tagAudit': '安全审计',
});
```

覆盖词表后仍应按支持的语言分别调用 `mergeLocaleMessage`，并保持登录表单中的 `t(...)` 键不变。

### 19.1.3 Vue 登录页只替换外壳

推荐自定义组件只放品牌区、整体布局和自定义 `div.login-body`，继续渲染框架传入的表单插槽：

```vue
<!-- CustomAuthShell.vue -->
<template>
  <main class="custom-login-layout">
    <aside class="custom-login-showcase">
      <img src="/custom-logo.png" alt="Logo" />
      <h2>XX 统一工作台</h2>
    </aside>

    <section class="custom-login-panel">
      <div class="login-body">
        <slot name="top" />
        <slot />
      </div>
    </section>
  </main>
</template>
```

然后让登录页使用这个壳层：

```vue
<!-- CustomLoginPage.vue -->
<script setup lang="ts">
import LoginPage from '@newlifex/cube-vue/core/pages/LoginPage.vue';
import CustomAuthShell from './CustomAuthShell.vue';
</script>

<template>
  <LoginPage :shell-component="CustomAuthShell" />
</template>
```

`LoginPage.vue` 会继续负责：

- 登录配置加载与租户切换
- 密码、短信、邮箱登录
- 注册与发码
- MFA 二步验证
- OAuth / SSO 跳转
- 图片验证码、记住我、找回密码、账号激活

不要在自定义壳层中重写这些逻辑。自定义组件只需替换外部布局和样式。

### 19.1.4 AuthShell 内置插槽

不接管整个登录页壳层时，也可以复用默认 `login/AuthShell.vue` 的插槽：

| 插槽 | 用途 |
|---|---|
| `#showcase` | 替换左侧品牌区域 |
| `#utility` | 替换语言/工具栏区域 |
| `#body` | 替换整个右侧 `.login-body` |
| `#heading` | 替换右侧标题与说明 |
| `#footer` | 替换版权页脚 |
| 默认插槽 | 登录、注册及附属表单内容 |

`#body` 插槽示例：

```vue
<AuthShell title="登录" description="自定义外壳">
  <template #body>
    <div class="login-body custom-login-body">
      <!-- 保留 LoginPage 传入的默认表单内容 -->
      <slot />
    </div>
  </template>
</AuthShell>
```

> 上例中的 `slot` 只能由自定义组件包裹 `AuthShell` 时使用；如果直接替换路由，应使用上一节的自定义壳层，把 LoginPage 自带的默认插槽渲染到自定义 `.login-body` 中。

默认壳层同时支持以下展示属性：`showcaseClass`、`panelClass`、`bodyClass`、`bodyStyle`。仅调整容器类名或内联样式时优先使用这些属性，不复制壳层组件。

### 19.1.5 接管 `/login` 路由

需要整页替换而不只是替换壳层时，通过框架的外部路由声明覆盖 `/login`：

```ts
import { initApp } from '@newlifex/cube-vue/core/initApp';

initApp({
  externalRoutes: [
    {
      path: '/login',
      name: 'login',
      component: () => import('./views/login/CustomLoginPage.vue'),
      meta: {
        auth: false,
        layout: false,
      },
    },
  ],
});
```

外部路由声明会优先于框架静态路由、菜单路由及微应用路由。完整规则见 [路由覆盖文档](./../NewLife.Cube.Vue/web/docs/architecture/routing.md)。

### 19.1.6 MVC 登录页结构

默认登录页位于 `Areas/Admin/Views/User/Login.cshtml`。

### 完全自定义登录页

```html
@{
    Layout = null;
}
<!DOCTYPE html>
<html>
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>登录 - 魔方管理系统</title>
    <link rel="stylesheet" href="~/lib/bootstrap/css/bootstrap.min.css" />
    <style>
        body {
            background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
            height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
        }
        .login-box {
            width: 400px;
            background: white;
            border-radius: 10px;
            padding: 40px;
            box-shadow: 0 15px 35px rgba(0,0,0,0.2);
        }
        .login-logo {
            text-align: center;
            margin-bottom: 30px;
        }
        .login-logo img {
            width: 80px;
            height: 80px;
        }
        .login-logo h1 {
            font-size: 24px;
            margin-top: 10px;
            color: #333;
        }
    </style>
</head>
<body>
    <div class="login-box">
        <div class="login-logo">
            <img src="~/images/logo.png" alt="Logo" />
            <h1>魔方管理系统</h1>
        </div>
        
        <form action="Login" method="post" id="loginForm">
            @Html.AntiForgeryToken()
            <input type="hidden" name="returnUrl" value="@ViewBag.ReturnUrl" />
            
            <div class="form-group">
                <label>用户名</label>
                <input type="text" name="username" class="form-control" 
                       placeholder="请输入用户名" required autofocus />
            </div>
            
            <div class="form-group">
                <label>密码</label>
                <input type="password" name="password" class="form-control"
                       placeholder="请输入密码" required />
            </div>
            
            <div class="form-group">
                <label>验证码</label>
                <div class="input-group">
                    <input type="text" name="captcha" class="form-control"
                           placeholder="请输入验证码" required />
                    <span class="input-group-addon" style="padding:0;">
                        <img src="/Captcha" onclick="this.src='/Captcha?t='+Date.now()"
                             style="height:34px;cursor:pointer;" title="点击刷新" />
                    </span>
                </div>
            </div>
            
            <div class="form-group">
                <label class="checkbox-inline">
                    <input type="checkbox" name="remember" value="true" /> 记住我
                </label>
            </div>
            
            <button type="submit" class="btn btn-primary btn-block">登 录</button>
        </form>
        
        <!-- 第三方登录 -->
        @if (ViewBag.OAuthEnabled)
        {
            <div class="social-auth-links text-center mt-4">
                <p>- 或使用第三方账号登录 -</p>
                @foreach (var provider in ViewBag.OAuthProviders)
                {
                    <a href="/Sso/Login?provider=@provider" class="btn btn-outline-secondary">
                        <i class="fab fa-@provider.ToLower()"></i> @provider
                    </a>
                }
            </div>
        }
    </div>
    
    <script src="~/lib/jquery/jquery.min.js"></script>
    <script>
        $('#loginForm').on('submit', function(e) {
            e.preventDefault();
            $.post(this.action, $(this).serialize(), function(res) {
                if (res.code === 0) {
                    location.href = res.url || '/';
                } else {
                    alert(res.msg);
                }
            });
        });
    </script>
</body>
</html>
```

---

## 19.2 自定义启动页（首页）

### 仪表盘首页

创建 `Areas/Admin/Views/Index/Index.cshtml`：

```html
@{
    ViewBag.Title = "仪表盘";
}

<section class="content">
    <!-- 统计卡片 -->
    <div class="row">
        <div class="col-lg-3 col-6">
            <div class="small-box bg-info">
                <div class="inner">
                    <h3>@ViewBag.UserCount</h3>
                    <p>用户总数</p>
                </div>
                <div class="icon"><i class="fa fa-users"></i></div>
                <a href="/Admin/User" class="small-box-footer">
                    查看详情 <i class="fa fa-arrow-circle-right"></i>
                </a>
            </div>
        </div>
        
        <div class="col-lg-3 col-6">
            <div class="small-box bg-success">
                <div class="inner">
                    <h3>@ViewBag.OrderCount</h3>
                    <p>订单总数</p>
                </div>
                <div class="icon"><i class="fa fa-shopping-cart"></i></div>
                <a href="/Admin/Order" class="small-box-footer">
                    查看详情 <i class="fa fa-arrow-circle-right"></i>
                </a>
            </div>
        </div>
        
        <div class="col-lg-3 col-6">
            <div class="small-box bg-warning">
                <div class="inner">
                    <h3>@ViewBag.TodayVisit</h3>
                    <p>今日访问</p>
                </div>
                <div class="icon"><i class="fa fa-eye"></i></div>
            </div>
        </div>
        
        <div class="col-lg-3 col-6">
            <div class="small-box bg-danger">
                <div class="inner">
                    <h3>@ViewBag.TotalAmount.ToString("N0")</h3>
                    <p>销售总额</p>
                </div>
                <div class="icon"><i class="fa fa-money"></i></div>
            </div>
        </div>
    </div>
    
    <!-- 图表区域 -->
    <div class="row">
        <div class="col-md-8">
            <div class="card">
                <div class="card-header">
                    <h3 class="card-title">销售趋势</h3>
                </div>
                <div class="card-body">
                    <div id="salesChart" style="height: 300px;"></div>
                </div>
            </div>
        </div>
        
        <div class="col-md-4">
            <div class="card">
                <div class="card-header">
                    <h3 class="card-title">分类占比</h3>
                </div>
                <div class="card-body">
                    <div id="categoryChart" style="height: 300px;"></div>
                </div>
            </div>
        </div>
    </div>
</section>

@section Scripts {
    <script src="~/lib/echarts/echarts.min.js"></script>
    <script>
        // 销售趋势图
        var salesChart = echarts.init(document.getElementById('salesChart'));
        salesChart.setOption({
            xAxis: { type: 'category', data: @Html.Raw(ViewBag.Dates.ToJson()) },
            yAxis: { type: 'value' },
            series: [{ data: @Html.Raw(ViewBag.Sales.ToJson()), type: 'line', smooth: true }]
        });
        
        // 分类占比图
        var categoryChart = echarts.init(document.getElementById('categoryChart'));
        categoryChart.setOption({
            series: [{
                type: 'pie',
                data: @Html.Raw(ViewBag.CategoryData.ToJson())
            }]
        });
    </script>
}
```

---

## 19.3 登录后跳转配置

```csharp
// 配置默认首页
public class CubeSetting
{
    /// <summary>登录后默认跳转页面</summary>
    public String DefaultPage { get; set; } = "/Admin";
    
    /// <summary>根据角色跳转不同页面</summary>
    public Dictionary<String, String> RoleHomePage { get; set; } = new()
    {
        ["管理员"] = "/Admin/Index",
        ["编辑员"] = "/Admin/Content",
        ["财务"] = "/Admin/Finance"
    };
}

// 登录成功后的跳转逻辑
public ActionResult Login(String username, String password, String returnUrl)
{
    // ... 验证逻辑
    
    // 确定跳转地址
    var url = returnUrl;
    if (url.IsNullOrEmpty())
    {
        var user = ManageProvider.User as User;
        var setting = CubeSetting.Current;
        
        url = setting.RoleHomePage.GetValueOrDefault(user.RoleName) 
            ?? setting.DefaultPage;
    }
    
    return Json(new { code = 0, url });
}
```

---

## 本章小结

通过本章学习，你应该掌握了：

1. **自定义登录页**：完全覆写登录界面
2. **第三方登录集成**：OAuth 登录按钮
3. **自定义首页**：仪表盘设计
4. **跳转配置**：登录后的页面跳转

---

## 参考资源

- [自定义登录页](https://newlifex.com/cube/login)
