# 魔方 NewLife.Cube - 把数据库表变成可用后台系统

![GitHub top language](https://img.shields.io/github/languages/top/NewLifeX/NewLife.Cube?logo=github)
![GitHub License](https://img.shields.io/github/license/NewLifeX/NewLife.Cube?logo=github)
![NuGet Downloads](https://img.shields.io/nuget/dt/NewLife.Cube?label=NewLife.Cube&logo=nuget)
![NuGet](https://img.shields.io/nuget/v/NewLife.Cube?label=NewLife.Cube&logo=nuget)
![NuGet prerelease](https://img.shields.io/nuget/vpre/NewLife.Cube?label=dev%20nuget&logo=nuget)
![NuGet Downloads (Cube.Core)](https://img.shields.io/nuget/dt/NewLife.Cube.Core?label=NewLife.Cube.Core&logo=nuget)
![NuGet (Cube.Core)](https://img.shields.io/nuget/v/NewLife.Cube.Core?label=NewLife.Cube.Core&logo=nuget)
[![test](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/test.yml/badge.svg?branch=master)](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/test.yml)
[![AOT](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/aot.yml/badge.svg?branch=master)](https://github.com/NewLifeX/NewLife.Cube/actions/workflows/aot.yml)
<!-- metrics:start -->
[![AOT smoke](https://img.shields.io/badge/AOT%20smoke-21%2F21-brightgreen?logo=dotnet)](Doc/AOT兼容性分析.md)
[![TFM](https://img.shields.io/badge/TFM-6%20%28net6.0%20%E2%86%92%20net11.0%29-512BD4?logo=dotnet)](https://www.nuget.org/packages/NewLife.Cube)
[![locales](https://img.shields.io/badge/locales-31-2ea44f?logo=dotnet)](Doc/多语言本地化.md)
<!-- metrics:end -->
![platform](https://img.shields.io/badge/platform-Windows%20%7C%20Linux%20%7C%20macOS-blue)
![arch](https://img.shields.io/badge/arch-x64%20%7C%20x86%20%7C%20arm64%20%7C%20arm%20%7C%20loongarch64%20%7C%20riscv64%20%7C%20s390x-orange)
[![contributors](https://img.shields.io/github/contributors/NewLifeX/NewLife.Cube?logo=github)](https://github.com/NewLifeX/NewLife.Cube/graphs/contributors)

<!-- lang:start -->
🌐 [English](README.md) | [繁體中文](README.zh-TW.md) | [Español](README.es.md) | [Deutsch](README.de.md) | [日本語](README.ja.md) | [Français](README.fr.md) | [Português](README.pt.md) | [Русский](README.ru.md) | [Italiano](README.it.md) | [Nederlands](README.nl.md) | [Polski](README.pl.md) | [Türkçe](README.tr.md) | [Bahasa Indonesia](README.id.md) | [فارسی](README.fa.md) | [한국어](README.ko.md) | [Tiếng Việt](README.vi.md) | [العربية](README.ar.md) | [ไทย](README.th.md) | [Bahasa Melayu](README.ms.md)
<!-- lang:end -->

**魔方（NewLife.Cube）是一个把数据库表变成可用后台系统的 .NET Web 框架。** 你给它一个实体类（或一张数据库表），它给你登录、用户、角色、菜单、按钮级权限、列表/详情/增删改、搜索、导出、图表、审计日志、多租户和标准 Web API。前端代码一行都不用写。

它和一般脚手架的区别有三点：

- **字段定义一次，所有页面自动跟随。** 后端在 `/meta` 输出字段元数据，所有皮肤据此渲染列表、表单、搜索和详情；实体加一列，界面自动多一列。
- **一套后端，多套前端。** 三代魔方是 API 优先、前后端分离：同一套后端既可用官方 Vue 皮肤，也可用 10 套独立皮肤（React、Angular、Svelte 等）。换皮肤只改一个包引用。
- **不是演示品。** 同一份代码跑着公开演示 <https://cube.newlifex.com> 和新生命用户中心 <https://sso.newlifex.com>；数据层经历过单表 100 亿行考验。

**目录**：[能做什么](#能做什么) · [界面预览](#界面预览) · [怎么用](#怎么用) · [两代怎么选](#两代怎么选) · [皮肤矩阵](#皮肤矩阵) · [用户中心](#新生命用户中心) · [文档](#文档)

## 能做什么

| 你需要 | 魔方给你 |
| --- | --- |
| 给数据库表配管理后台 | `EntityController<T>`：一个控制器类就是列表、详情、新增、编辑、删除、批量删除、搜索、导出、图表和变更日志 |
| 用户、角色、权限 | 内置用户/角色/菜单/按钮权限模型，首个登录用户成为管理员 |
| 用户中心 / 单点登录 | OAuth 2.0 服务端、SSO 客户端/服务端、JWT、第三方登录、MFA、邮箱/短信验证 |
| 多租户 SaaS | 一个开关启用租户隔离、租户菜单、租户字段和运行时切换租户 |
| 给其它客户端用的 API | RESTful CRUD、`/meta` 字段元数据、Swagger/Scalar 文档、标准 `ApiResponse` 信封 |
| 大数据量 | XCode ORM：自动分表、读写分离、二级缓存；真实项目单表 100 亿行 |
| AI | 内置 AI 助手：对话、表单智能填充、数据洞察、SSE 流式输出 |
| 数据工坊 | `NewLife.Cube.DataStudio`：连接数据库，配置数据表、查询与看板，生成标准数据页，并支持 AI 建议与页面版本治理 |
| 多语言 | 后端 32 种区域运行时本地化 + 前端共享 11 语词表（`@newlifex/cube/i18n`）；系统名、菜单与 `/meta` 字段随请求语言切换 |
| 任意前端 | 官方 Vue 皮肤 + 10 套独立皮肤，全部由同一份元数据驱动 |

## 界面预览

<p align="center">
  <a href="Doc/screenshots/zh-CN/workbench.png"><img src="Doc/screenshots/zh-CN/workbench.png" width="900" alt="Workbench"></a>
</p>

<table>
  <tr>
    <td align="center"><a href="Doc/screenshots/zh-CN/login.png"><img src="Doc/screenshots/zh-CN/login.png" width="420" alt="登录"></a><br><sub>登录 · 验证码 / OAuth / 多租户</sub></td>
    <td align="center"><a href="Doc/screenshots/zh-CN/list.png"><img src="Doc/screenshots/zh-CN/list.png" width="480" alt="列表页"></a><br><sub>列表页 · 搜索 / 列设置 / 图表切换</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/zh-CN/form.png"><img src="Doc/screenshots/zh-CN/form.png" width="480" alt="表单页"></a><br><sub>表单页 · 元数据驱动控件</sub></td>
    <td align="center"><a href="Doc/screenshots/zh-CN/user-center.png"><img src="Doc/screenshots/zh-CN/user-center.png" width="480" alt="用户中心"></a><br><sub>用户中心 · 资料与安全</sub></td>
  </tr>
  <tr>
    <td align="center"><a href="Doc/screenshots/zh-CN/ai-assistant.png"><img src="Doc/screenshots/zh-CN/ai-assistant.png" width="480" alt="AI 助手"></a><br><sub>AI 助手 · 流式对话与表单填充</sub></td>
    <td align="center"><a href="Doc/screenshots/zh-CN/dark.png"><img src="Doc/screenshots/zh-CN/dark.png" width="480" alt="暗色主题"></a><br><sub>暗色主题</sub></td>
  </tr>
  <tr>
    <td colspan="2" align="center"><a href="Doc/screenshots/zh-CN/mobile.png"><img src="Doc/screenshots/zh-CN/mobile.png" width="220" alt="移动端"></a><br><sub>移动端适配</sub></td>
  </tr>
</table>

## 怎么用

### 先跑现成的用户中心（推荐第一步）

```bash
git clone https://github.com/NewLifeX/NewLife.Cube
cd NewLife.Cube
dotnet run --project UserCenter/UserCenter.csproj
```

打开控制台提示的地址，用 `admin/admin` 登录，首个用户成为管理员。你会看到一个可用的用户中心：用户、角色、菜单、权限、OAuth/SSO、审计日志。项目不新增实体、表或演示控制器，启动后只有内置的“系统管理”和“魔方管理”两套菜单。

### 新建自己的项目

```bash
dotnet new install NewLife.Templates
dotnet new cube --name MyAdmin
cd MyAdmin
dotnet run
```

### 加一张表

```csharp
[Menu(100)]
public class StudentController : EntityController<Student>
{
    static StudentController()
    {
        ListFields.RemoveField("Secret");
    }
}
```

前端要做的就这些。列表、表单、搜索、详情和 API 都由实体元数据自动生成。

## 两代怎么选

| | 二代（MVC） | 三代（API，推荐） |
| --- | --- | --- |
| NuGet | `NewLife.CubeNC` | `NewLife.Cube` |
| 渲染 | 服务端 Razor | 前后端分离 SPA |
| 皮肤 | ACE（默认）、Layui；7 套冻结主题 | 官方 Vue + 10 套独立皮肤 |
| 适合 | 已有 MVC 项目、服务端渲染页面 | 新项目、多端、小程序、移动端 |
| 用户中心 | `CubeSSO` | `UserCenter` |

## 皮肤矩阵

### 二代（MVC）：常用 ACE 和 Layui

| 皮肤 | 技术栈 | 位置 | 状态 |
| --- | --- | --- | --- |
| **ACE**（默认） | Razor + Bootstrap | `NewLife.CubeNC/Views/ACE` | 维护中 |
| **Layui** | Razor + Layui | `NewLife.CubeNC/Views/layui` | 维护中 |
| AdminLTE、ElementUI、LayuiAdmin、Metronic、Metronic8、Tabler、Blazor | Razor | 本仓，独立 NuGet 包 | 冻结：只保证编译，不再加功能 |

### 三代（API）：官方 Vue + 10 套独立皮肤

| 皮肤 | 技术栈 | 仓库 |
| --- | --- | --- |
| **Vue**（官方） | Vue 3 + Element Plus | 本仓 `NewLife.Cube.Vue` |
| React | React 19 + Ant Design 6 | [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) |
| ArcoVue | Vue 3 + Arco Design Vue | [NewLife.Cube.ArcoVue](https://github.com/NewLifeX/NewLife.Cube.ArcoVue) |
| Soybean | Vue 3 + Soybean Admin + Element Plus | [NewLife.Cube.Soybean](https://github.com/NewLifeX/NewLife.Cube.Soybean) |
| NaiveUI | Vue 3 + Naive UI | [NewLife.Cube.NaiveUI](https://github.com/NewLifeX/NewLife.Cube.NaiveUI) |
| Vuetify | Vue 3 + Vuetify 3 | [NewLife.Cube.Vuetify](https://github.com/NewLifeX/NewLife.Cube.Vuetify) |
| TDesign | Vue 3 + TDesign | [NewLife.Cube.TDesign](https://github.com/NewLifeX/NewLife.Cube.TDesign) |
| MUI | React 19 + MUI 6 | [NewLife.Cube.MUI](https://github.com/NewLifeX/NewLife.Cube.MUI) |
| Shadcn | React 19 + Radix UI + Tailwind CSS 4 | [NewLife.Cube.Shadcn](https://github.com/NewLifeX/NewLife.Cube.Shadcn) |
| Angular | Angular 19 + NG-ZORRO | [NewLife.Cube.Angular](https://github.com/NewLifeX/NewLife.Cube.Angular) |
| Svelte | SvelteKit 2 + Svelte 5 + Tailwind CSS 4 | [NewLife.Cube.Svelte](https://github.com/NewLifeX/NewLife.Cube.Svelte) |

> 三代皮肤都消费同一份后端元数据和共享 npm 包 `@newlifex/cube`。引用皮肤包（或项目）后魔方自动发现，用 `SpaSkin` 配置切换当前皮肤。官方 Vue 与 10 套独立皮肤各自仓库都带有 `publish.yml`（NuGet）和 `publish-npm.yml`（npm）发布流水线：NuGet 包名为 `NewLife.Cube.<皮肤>`，npm 包名为 `@newlifex/cube-<皮肤>`（Vue 为 `@newlifex/cube-vue`，Soybean 为 `@newlifex/cube-soybean`）。npm 首次发布需在 npm 上为该包配置 Trusted Publisher 或仓库 Secret `NPM_TOKEN`。

## 新生命用户中心

`UserCenter/` 是基于三代魔方的可部署用户中心，专注身份与平台能力：用户、角色、菜单、权限、OAuth/SSO、多租户、安全审计。它刻意做成薄宿主：不新增实体、表、演示控制器或测试模型，启动后只有内置的“系统管理”和“魔方管理”两套菜单，业务数据全部来自 Cube/SSO 既有表。

每个三代皮肤仓库都带一份同样的 `UserCenter` 项目，只把皮肤换成自己。想换用户中心的外观，就发布对应仓库的 `UserCenter`；数据库、权限和数据都不变。这样一套用户中心可以按月轮换 10 套皮肤，不需要数据迁移。

```bash
dotnet run --project UserCenter/UserCenter.csproj
```

默认账号 `admin/admin`；首个用户成为管理员。

## 在线演示

| 站点 | 内容 |
| --- | --- |
| <https://cube.newlifex.com> | 三代魔方演示（官方 Vue 皮肤） |
| <https://sso.newlifex.com> | 新生命用户中心（MVC 版，正在被 `UserCenter` 替代） |
| <https://cube3.newlifex.com> | API 文档（Swagger + Scalar） |

## 平台支持

| 项目 | 覆盖范围 |
| --- | --- |
| 目标框架 | net6.0、net7.0、net8.0、net9.0、net10.0、net11.0 |
| 系统与架构 | Windows、Linux、macOS；x64、x86、arm64、arm、loongarch64、riscv64、s390x |
| 数据库 | MySql、SQLite、SqlServer、Oracle、PostgreSql、SqlCe、Access、达梦 |
| NativeAOT | 非 MVC 底座 21 个冒烟场景，JIT/AOT 双跑 |

## 文档

- 魔方教程：<https://newlifex.com/cube>
- XCode 教程：<https://newlifex.com/xcode>
- 核心库教程：<https://newlifex.com/core>
- 需求、功能清单与架构（中文）：[`Doc/`](Doc/)

## 参与贡献

- 前端改动先读 [`Doc/规范/前端.md`](Doc/规范/前端.md)。
- 编译与测试：`dotnet build NewLife.Cube/NewLife.Cube.csproj -c Release`、`dotnet test XUnitTest -c Release`。
- 提 Issue 请写清场景、预期和复现步骤；性能问题附数据规模。
- 新皮肤放独立仓库，并附构建说明。
- 提交前确保所有目标框架都能编译。

## 生态版图

NewLife 生态按依赖分层，各项目独立版本、独立发版。下面的版图在所有 NewLife 仓库中逐字一致；每个项目链接到代码仓库与对应的 NuGet 包。

| 项目 | 一句话定位 | 下载量 |
| --- | --- | --- |
| **基础底座** | | |
| [NewLife.Core](https://github.com/NewLifeX/X) | NewLife 生态的基础核心库：统一提供日志、配置、缓存、网络、序列化、定时调度与 APM 追踪，兼顾高性能与低分配。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Core?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Core) |
| [NewLife.XCode](https://github.com/NewLifeX/NewLife.XCode) | 高性能 .NET 数据中间件：以多级缓存、自动分表分库与强类型查询支撑百亿级单表，兼容数十种数据库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCode?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCode) |
| [NewLife.Net](https://github.com/NewLifeX/NewLife.Net) | 高性能 .NET 网络通信库，支持 TCP/UDP 与 SRMP 协议，单机实测 177 万 pps、400 万长连接。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Net?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Net) |
| [NewLife.Remoting](https://github.com/NewLifeX/NewLife.Remoting) | 统一的 .NET 远程通信框架：以 SRMP、HTTP 与 WebSocket 承载 RPC、流式推送、设备指令下发与自动更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Remoting?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Remoting) |
| [NewLife.Agent](https://github.com/NewLifeX/NewLife.Agent) | 面向长期运行 .NET 应用的跨平台服务框架：把程序安装为系统服务，统一提供启停、监控、重启与自愈。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Agent?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Agent) |
| [NewLife.Templates](https://github.com/NewLifeX/NewLife.Zero) | NewLife 项目的 dotnet new 模板集：覆盖管理后台、WebApi、数据层、后台任务、系统守护与网络服务。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Templates?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Templates) |
| **数据存储与消息** | | |
| [NewLife.Redis](https://github.com/NewLifeX/NewLife.Redis) | 高性能 .NET Redis 客户端：微秒级延迟，内置连接池与消息队列，并适配阿里云、腾讯云和华为云 Redis。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Redis?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Redis) |
| [NewLife.RocketMQ](https://github.com/NewLifeX/NewLife.RocketMQ) | 纯托管 .NET RocketMQ 客户端：支持 Remoting 与 gRPC 双协议接入，零第三方依赖，适配 Apache RocketMQ 与多家云消息队列。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.RocketMQ?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.RocketMQ) |
| [NewLife.MQTT](https://github.com/NewLifeX/NewLife.MQTT) | 零第三方依赖的 MQTT 协议实现：同一包提供客户端与 Broker，覆盖 3.1 至 5.0，内置集群、桥接与规则引擎。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MQTT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MQTT) |
| [NewLife.NovaDb](https://github.com/NewLifeX/NewLife.NovaDb) | 纯 C# 混合数据库：嵌入与网络双模运行，一套引擎融合关系型、时序、消息队列与键值存储，拷贝文件夹即可备份迁移。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.NovaDb?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.NovaDb) |
| [NewLife.MySql](https://github.com/NewLifeX/NewLife.MySql) | 纯 C#、零第三方依赖的 MySQL ADO.NET 驱动：以管道化批量写入和全链路异步提升吞吐，支持 XCode 与 EF。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.MySql?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.MySql) |
| [NewLife.TDengine](https://github.com/NewLifeX/NewLife.TDengine) | 纯 C# TDengine ADO.NET 驱动：按地址自动选择 REST、WebSocket 或原生 RPC，前两者无需本机动态库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.TDengine?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.TDengine) |
| [NewLife.Presto](https://github.com/NewLifeX/NewLife.Presto) | 纯 C#、零第三方依赖的 ADO.NET 驱动：一个包兼容 PrestoDB 与 Trino，优先适配 XCode，并支持只读 EF Core/EF6。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Presto?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Presto) |
| **Web 与分布式** | | |
| [NewLife.Cube](https://github.com/NewLifeX/NewLife.Cube) | 面向 .NET 的后台快速开发基础设施：定义实体即得带用户权限与标准 API 的管理后台，内置 SSO、OAuth 服务端与多租户能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube) |
| [NewLife.Cube.Vue](https://github.com/NewLifeX/NewLife.Cube/tree/master/NewLife.Cube.Vue) | 魔方 Vue 3 + Element Plus 前端皮肤：后端定义控制器与字段元数据后即得可用 CRUD 页面，支持局部覆盖与微前端装配。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.Vue?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.Vue) |
| [NewLife.Cube.React](https://github.com/NewLifeX/NewLife.Cube.React) | 魔方 React 19 + Ant Design 6 前端皮肤：按后端字段元数据生成列表与表单，与 NewLife.Cube 配合引包即可获得完整管理后台。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Cube.React?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Cube.React) |
| [Stardust](https://github.com/NewLifeX/Stardust) | 把分布式应用的注册发现、配置、监控、发布与网关收进一个平台，应用加两行代码、节点装一个代理即可接入。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Stardust?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Stardust) |
| [AntJob](https://github.com/NewLifeX/AntJob) | 纯 .NET 的分布式任务调度与实时数据计算平台：把大任务切成并行分片，失败自动重试，业务只需写一个 Handler。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AntJob?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AntJob) |
| **AI、界面与视觉** | | |
| [NewLife.AI](https://github.com/NewLifeX/NewLife.AI) | 面向 .NET 的开源 AI 基础库：用统一 IChatClient 接口接入 47 家模型服务商，提供函数调用、MCP、多模态与多智能体能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.AI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.AI) |
| [ChatAI](https://github.com/NewLifeX/NewLife.AI/tree/master/NewLife.ChatAI) | 基于 NewLife.AI 的开源标准 Web 对话系统与 AI 网关：提供多模型对话、技能与用量管理，可独立部署或嵌入 ASP.NET Core。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ChatAI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ChatAI) |
| [NewLife.Imaging](https://github.com/NewLifeX/NewLife.Imaging) | 纯托管的 .NET 图像基础库：无需系统图形组件即可完成多格式编解码、像素处理与 2D 渲染，并支持 NativeAOT。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Imaging?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Imaging) |
| [NewLife.UI](https://github.com/NewLifeX/NewLife.UI) | 面向工控 HMI、监控面板与信创办公的跨平台界面框架：纯托管提供界面树、布局、样式与输入路由，原生桥接优先、自绘兜底。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UI?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UI) |
| [NewLife.Vision](https://github.com/NewLifeX/NewLife.Vision) | 面向 .NET 的视觉理解库：把像素变成可检索、可决策的文字、条码、目标与人脸结果，识别引擎可替换。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Vision?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Vision) |
| [NewLife.ML](https://github.com/NewLifeX/NewLife.ML) | 面向 .NET 的表格与流水数据机器学习库：用取数、训练、保存、预测四步把业务表变成可部署模型，并通过 ONNX 复用外部训练成果。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.ML?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.ML) |
| **工业与物联网** | | |
| [NewLife.IoT](https://github.com/NewLifeX/NewLife.IoT) | 物联网标准库：定义统一的驱动接口、物模型与传输契约，解耦 IoT 平台与硬件驱动，并提供串口、TCP、HTTP 等通用驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IoT?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IoT) |
| [NewLife.Modbus](https://github.com/NewLifeX/NewLife.Modbus) | 工业现场 Modbus 协议库：主从双端齐备，覆盖 19 个功能码与 TCP/UDP/RTU/ASCII 传输，支持连续地址合并批量采集。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Modbus?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Modbus) |
| [NewLife.Siemens](https://github.com/NewLifeX/NewLife.Siemens) | 西门子 S7 协议库：纯托管访问 S7-200 至 S7-1500 等系列，支持 DB 与输入输出区读写，内置 PLC 模拟器并可作为 IoT 标准驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Siemens?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Siemens) |
| [NewLife.Omron](https://github.com/NewLifeX/NewLife.Omron) | 欧姆龙 PLC 协议库：以 FINS/TCP、FINS/UDP 与 HostLink 覆盖网口和串口机型，零第三方依赖实现存储区读写与设备监控。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Omron?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Omron) |
| [NewLife.Melsec](https://github.com/NewLifeX/NewLife.Melsec) | 三菱 PLC 通信库：以串口 FxLinks 与 MC、SLMP 以太网帧覆盖 FX、Q、iQ-R 等系列，纯托管且不依赖商业授权库。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Melsec?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Melsec) |
| [NewLife.Schneider](https://github.com/NewLifeX/NewLife.Schneider) | 施耐德 PLC 通信驱动：基于 Modbus TCP 解析 %MW、%M、%I、%QW 等原生地址，以标签式读写和自动类型转换屏蔽协议细节。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Schneider?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Schneider) |
| [NewLife.OPC](https://github.com/NewLifeX/NewLife.OPC) | OPC UA 与 OPC DA 协议驱动：把两类 OPC 服务器统一为 IoT 点位读写接口，返回带质量码与时间戳的结果，面向过程控制和制造业采集。 | [![OPC UA](https://img.shields.io/nuget/dt/NewLife.OpcUa?style=flat-square&logo=nuget&label=OPC%20UA)](https://www.nuget.org/packages/NewLife.OpcUa) [![OPC DA](https://img.shields.io/nuget/dt/NewLife.OpcDa?style=flat-square&logo=nuget&label=OPC%20DA)](https://www.nuget.org/packages/NewLife.OpcDa) |
| [NewLife.BACnet](https://github.com/NewLifeX/NewLife.BACnet) | BACnet/IP 楼宇自控协议栈：纯托管实现设备发现、属性读写、COV 变更订阅与报警处理，客户端与服务端兼备，可作 IoT 平台驱动。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.BACnet?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.BACnet) |
| [NewLife.LoRa](https://github.com/NewLifeX/NewLife.LoRa) | LoRaWAN 网络与应用服务器全栈：纯 C# 实现，接入 Semtech 网关并完成 OTAA/ABP 入网、Class A/C 下行调度与数据持久化。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.LoRa?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.LoRa) |
| [ZeroIoT](https://github.com/NewLifeX/ZeroIoT) | 轻量级物联网平台与边缘网关：南向以 NewLife.IoT 驱动采集设备数据，北向经 HTTP/MQTT 上报并下发控制，可作自定义平台脚手架。 | — |
| **车联网** | | |
| [NewLife.JT808](https://github.com/NewLifeX/NewLife.JT808) | JT/T 808 车辆定位与监控全链路：覆盖 2011/2013/2019 三版协议与 70+ 消息体，并配套 TCP 网关、Web 管理与消费服务。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT808?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT808) |
| [NewLife.JT809](https://github.com/NewLifeX/NewLife.JT809) | JT/T 809 部标平台互联协议：提供上下级运输监管平台的客户端与服务端，支持链路加密，覆盖 2011/2013/2019 三版业务消息。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT809?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT809) |
| [NewLife.JT1078](https://github.com/NewLifeX/NewLife.JT1078) | JT/T 1078 车载视频协议：解析 RTP 并转封装为 FLV/fMP4，提供 TCP/UDP 接入、HTTP/WebSocket 直播与录像回放。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.JT1078?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.JT1078) |
| **领域组件** | | |
| [NewLife.Office](https://github.com/NewLifeX/NewLife.Office) | 面向 .NET 的开源办公文档库：以零外部依赖统一读写 Excel、Word、PPT、PDF 等格式，并面向 AI 编辑提供结构快照与锚点补丁。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Office?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Office) |
| [NewLife.Audio](https://github.com/NewLifeX/NewLife.Audio) | 面向 .NET 的跨平台音频处理库：以纯托管优先实现编解码、DSP、语音前处理与容器读写，信号链可自由组合。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Audio?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Audio) |
| [NewLife.Video](https://github.com/NewLifeX/NewLife.Video) | 面向物联网监控与实时流媒体的 .NET 视频库：以帧级 API 组织编解码、容器与推流，覆盖 ONVIF、GB/T 28181 等视频场景。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Video?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Video) |
| [NewLife.Map](https://github.com/NewLifeX/NewLife.Map) | 用一套 IMap 接口统一百度、高德、腾讯、天地图等地理服务，内置坐标互转与多 Key 熔断，业务切换厂商无需改代码。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Map?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Map) |
| [NewLife.IP](https://github.com/NewLifeX/NewLife.IP) | 面向服务端的 IPv4 归属地库：离线以内存映射二分检索避免整表加载，在线可选并带缓存，数据文件自动更新。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.IP?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.IP) |
| [NewLife.Holiday](https://github.com/NewLifeX/NewLife.Holiday) | 面向考勤、排班与计费的离线中国假期库：内置历年放假与调休安排，可推算未来年份，并附农历与二十四节气。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.Holiday?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.Holiday) |
| **工具与产品** | | |
| [CrazyCoder](https://github.com/NewLifeX/XCoder) | 面向开发者与运维的跨平台离线工具箱：集成代码生成、网络与工业设备调试、加解密、正则与文本处理等常用能力。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.XCoder?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.XCoder) |
| [NewLife.UnitTest](https://github.com/NewLifeX/NewLife.UnitTest) | xUnit 测试执行顺序控制库：支持按源码顺序执行，也可用 TestOrder 特性指定优先级，让有先后依赖的用例按预期运行。 | [![NuGet](https://img.shields.io/nuget/dt/NewLife.UnitTest?style=flat-square&logo=nuget&label=downloads)](https://www.nuget.org/packages/NewLife.UnitTest) |
| [XProxy](https://github.com/NewLifeX/XProxy) | 代理服务器宿主：单进程同时托管 NAT 端口转发、HTTP 正向与反向代理，可装为系统服务，支持配置热更新和 NativeAOT。 | — |
| [GitCandy](https://github.com/NewLifeX/GitCandy) | 开箱即用的自托管 Git 平台：支持公有、私有仓库和团队、个人两级权限，内置代码浏览、Blame 审阅与操作审计。 | — |
| [LuckyClover](https://github.com/NewLifeX/LuckyClover) | 可从低版本宿主启动的 .NET 运行时安装器：按系统自动选择 LTS/STS 版本并静默安装，覆盖老旧 Windows 及 Linux。 | — |

> 徽章取各项目主要 NuGet 包；OPC 并列展示 UA 与 DA 两个包，其它主题包、扩展包与卫星包见对应 NuGet 页面。未在表中列出的其它组件（Office 扩展、各类协议驱动与皮肤等）见 [NewLifeX 组织](https://github.com/NewLifeX) 与 [newlifex.com](https://newlifex.com)。

## 新生命开发团队

<img src="https://newlifex.com/logo.png" width="48" align="right" alt="NewLife" />

新生命团队（NewLife）成立于 2002 年，二十余年专注 .NET、物联网与 AI 技术生态，主导开源项目近百个（生态版图收录 48 个主干项目），以“学无先后达者为师”为信条。

开源项目覆盖电力、物流快递、医疗健康、汽车电子、工业控制、教育、跨境电商、企业管理、互联网、大数据与信创等行业，为这些行业提供软硬件一体化解决方案。

开源组件在 NuGet 累计下载 <!--nuget-total:start-->6.97M<!--nuget-total:end--> 次（全生态口径，截至 2026-12）。

官网：https://newlifex.com · 开源组织：https://github.com/NewLifeX · NuGet：https://www.nuget.org/profiles/newlife

<details>
<summary>微信公众号：智能大石头（扫码关注）</summary>

![智能大石头](https://newlifex.com/stone.jpg)

</details>

## 许可证

[MIT](https://github.com/NewLifeX/NewLife.Cube/blob/master/LICENSE) 协议；强名称证书 `newlife.snk` 已公开，可自行编译替换程序集，源码可修改与再分发且无需署名。

> 如果这个项目对你有帮助，欢迎 Star、分享给团队，或通过 Issue/PR 提出改进建议。
