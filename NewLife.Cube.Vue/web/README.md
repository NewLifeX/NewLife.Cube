# @newlifex/cube-vue（Cube 默认前端模板）

> NewLife.Cube 的 Vue 3 默认前端模板 / 微前端框架。**元数据驱动**：后端 `EntityController` 下发字段元数据（`GET {type}/meta`），前端自动渲染动态列表、动态搜索、动态表单，无需为每个实体手写页面。

## 目录真相（务必先读）

| 目录                                            | 角色                         | 说明                                                                                      |
| ----------------------------------------------- | ---------------------------- | ----------------------------------------------------------------------------------------- |
| `web/core/`                                     | **框架引擎（默认模板本体）** | 所有动态列表/表单/布局/通用组件都在这里。**改默认模板逻辑只动这里。**                     |
| `web/src/`                                      | 遗留演示壳（**已废弃**）     | 旧版代码，**并未 import `@newlifex/cube-vue/core`**，不是默认模板。不要在此修改动态模板。 |
| `web/apps/`（cube-admin / cube-cube / cube-v1） | 消费 core 的应用壳           | 微前端子应用，运行时引用 `core`。                                                         |
| `web/docs/`                                     | 前端文档入口                 | 从 [`docs/README.md`](./docs/README.md) 按任务查找架构、规范、指南、参考与运行手册。      |
| `../skills/`                                    | AI 开发流程说明              | 新增页面、覆盖页面、布局、LOV 等专项流程。                                                |

包名 `@newlifex/cube-vue`，通过 pnpm workspace 别名引用；`vite.config.ts` 中 `'@newlifex/cube-vue' → web/`。

## 架构概览（web/core）

| 目录/文件                                                  | 职责                                                                                                             |
| ---------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------- |
| `views/index.vue`                                          | **动态列表页**（DefaultListPage）：表格 + 动态搜索 + 增删改入口                                                  |
| `views/form.vue`                                           | **动态新增/编辑表单页**（FormPage），被列表页弹窗调用                                                            |
| `views/components/`                                        | 列表/表单分段件：`ListTableContent` / `ListSearchBar` / `ListToolbar` / `FormContent`（字段渲染链）等            |
| `pages/DefaultEntity.vue`                                  | catch-all 路由：按后端菜单匹配并渲染 `views/index.vue`                                                           |
| `components/`                                              | 布局/原子 UI：`SearchBar` / `LovSelect` / `MenuItem` / `UserProfile` 等（`CbTable`/`CubeSearch` 等已孤立，勿用） |
| `composables/`                                             | `useSections`（页面区块覆盖）、`useCubeApi`、`useModal`、`useLayout`、`useTheme`                                 |
| `configure/`                                               | `UIConfig` 默认配置（`defaultConfig`）                                                                           |
| `dataset/`                                                 | `DataSet` 数据容器                                                                                               |
| `stores/`                                                  | `menu` / `tabs` / `user` 状态                                                                                    |
| `layouts/`                                                 | `Main` / `Cyber`（默认）/ `TopMenu` / `Root` 布局                                                                |
| `plugin/`                                                  | `cubeFront()` Vite 插件：自动注册页面 / Section、扫描应用                                                        |
| `router/` `routes/`                                        | 核心路由                                                                                                         |
| `types/` `utils/` `i18n/` `themes/`                        | 类型、工具、国际化、主题                                                                                         |
| `initApp.ts` / `main.ts` / `App.vue` / `microAppRouter.ts` | 应用初始化与微前端路由                                                                                           |

## 动态默认模板引擎（核心）

### 渲染流程
1. 路由由**后端菜单驱动**：`pages/DefaultEntity.vue` 匹配当前菜单路径，渲染 `views/index.vue`。
2. 列表页请求 `meta` 拿到 `setting / list / search / addForm / editForm / detail` 五区字段元数据。
3. `backendFieldsToFormFields()` 把后端字段转成前端 `FormField[]`。
4. 表单弹窗调用 `views/form.vue`（FormPage）→ `FormContent.vue` 按 `field.type` 渲染控件。

### 字段类型 → 控件映射（两段式）

**第一段：后端 CLR `typeName` → 内部 `type`**

列表页 `views/index.vue`：
```ts
// TYPE_TO_FORM_TYPE（index.vue L170-178）
const TYPE_TO_FORM_TYPE = {
  String: 'text', Int32: 'text', Int64: 'text', Decimal: 'text', Double: 'text',
  Boolean: 'select', DateTime: 'text',
};
```
表单页 `views/form.vue`：
```ts
// TYPE_TO_FORM_TYPE（form.vue L94-102）
const TYPE_TO_FORM_TYPE = {
  String: 'text', Int32: 'text', Int64: 'text', Decimal: 'text', Double: 'text',
  Boolean: 'switch', DateTime: 'datetime',
};
```
> ⚠️ **已知不一致（待修复）**：列表弹窗里 `Boolean→select`、`DateTime→text`；表单页里 `Boolean→switch`、`DateTime→datetime`。两处应统一。
>
> 搜索区 `TYPE_TO_SEARCH_TYPE`（index.vue L46-53）仅覆盖 `String/Int32/Int64/Decimal/Double→text`、`Boolean→select`，**无日期 / 枚举 / 数值范围**。

**第二段：内部 `type` → 实际控件**（`views/components/FormContent.vue` L68-135 的 `v-if/else` 链）：

| `field.type`                   | 渲染控件                                 |
| ------------------------------ | ---------------------------------------- |
| `textarea`                     | `<textarea>`（长度 > 50 的文本自动转此） |
| `select`                       | 原生 `<select>` + `options`              |
| `radio`                        | 原生单选组                               |
| `switch`                       | `<el-switch>`                            |
| `datetime`                     | `<el-date-picker type="datetime">`       |
| 其它（text/email/tel/number…） | 原生 `<input :type="field.type">`        |

> 表单**无字段级组件注册表**，控件靠 `FormContent.vue` 的 `v-if/else` 链决定；新增控件类型需扩展该链（或引入注册表）。

### 当前支持矩阵与缺口

| 后端类型 / ItemType                    | 当前渲染                              | 状态                                |
| -------------------------------------- | ------------------------------------- | ----------------------------------- |
| String（短）                           | text 输入                             | ✅                                   |
| 长文本（length > 50）                  | textarea                              | ✅（仅表单；列表仍按普通文本）       |
| Int32/64/Decimal/Double 等数值         | 原生 text 输入                        | ⚠️ 应改为 `number` / `inputNumber`   |
| Boolean                                | select（列表）/ switch（表单）        | ⚠️ 两处不一致                        |
| DateTime                               | datetime 选择器（表单）/ text（列表） | ⚠️ 列表未用日期控件                  |
| 枚举                                   | select（需 LOV 提供 options）         | ⚠️ options 未自动填充                |
| Guid                                   | text                                  | ❌ 主键通常被过滤；非主键会异常      |
| TimeSpan（时间）                       | —                                     | ❌ 无 timePicker                     |
| 附件（Byte[] / ItemType=file）         | —                                     | ❌ 无上传控件                        |
| ItemType=image                         | —                                     | ❌ 无图片上传 / 预览（列表仅加宽列） |
| ItemType=json                          | text                                  | ❌ 无 Json 编辑器                    |
| ItemType=color                         | —                                     | ❌ 无颜色选择器                      |
| ItemType=icon                          | —                                     | ❌ 无图标选择器                      |
| ItemType=html / markdown               | —                                     | ❌ 无富文本编辑器                    |
| ItemType=singleSelect / multipleSelect | select / —                            | ⚠️ 多选未实现                        |
| 搜索区日期范围 / 数值范围              | —                                     | ❌ 仅 text / select                  |

> **完善默认模板**（让每种字段类型都能正常渲染 / 编辑 / 提交）即补齐上表缺口，并统一列表 / 表单两处映射。LOV 值集系统（见下）已可用于枚举 / 列表型下拉。

### LOV 值集（枚举 / 列表下拉）
值集由后端 `LovController` + 前端 `LovSelect` 组件支撑：后端为字段配置 `LovCode`（`Enum.{FullName}` 或 `List.xxx`），`meta` 元数据携带 `lovCode`，前端自动渲染下拉并翻译列值。详见 `web/skills/cube-lov/SKILL.md`。

## 开发

### 环境要求
- Node.js ≥ 24，pnpm ≥ 9（初始化细节见 `skills/cube-init`）。

### 常用命令（在 `web/` 目录）
```sh
pnpm install

# 开发服务器
pnpm dev            # 开发服务器，端口 5187；API 按 VITE_API_URL 直连后端
pnpm build          # 生产构建，产物输出到 ../wwwroot（由 UserCenter 的 UseVue() 托管）

# Vitest 单元/组件测试
pnpm test:unit      # vitest run --config vitest.config.unit.ts

# Playwright 组件视觉测试（CT）— 见 docs/guides/component-visual-dev.md
pnpm ct:server      # 启动 gallery（端口 5190），手动浏览器预览组件
pnpm test:ct        # 无头模式，截图对比基线
pnpm test:ct:headed # 有头模式，肉眼观察渲染
pnpm test:ct:update # 更新基线截图（确认修改后）
pnpm test:ct:dev    # 开发循环：有头 + 截图存档（不对比）

# Playwright E2E
pnpm test:e2e       # Playwright E2E
pnpm test:e2e:ui    # Playwright UI 模式

# 静态检查
pnpm lint           # ESLint
```

### 后端联调
- `web/.env.development` 的 `VITE_API_URL` 配置后端地址；当前 `vite.config.ts` 不启用 API proxy，请求会直连该地址。
- 后端 demo 见 `NewLife.Cube/UserCenter`（SQLite 本地库，已接入本前端默认模板）。

## 开发流程 / 快捷指令（../skills）

`../skills/` 下为可复用的流程说明，AI 助手按场景调用；常规开发文档从 [`docs/README.md`](./docs/README.md) 开始：

| Skill                | 用途                                                                                   | 触发场景                 |
| -------------------- | -------------------------------------------------------------------------------------- | ------------------------ |
| `cube-init`          | 用 `@newlifex/cube-vue` 初始化新前端项目（布局 / 状态 / 路由 / API / 多语言 / 容器化） | 初始化项目、搭建前端     |
| `cube-add-app`       | 在微前端架构中新增子应用 / 模块（约 4 步）                                             | 新增应用、新模块         |
| `cube-add-page`      | 按后端 Controller 在前端创建页面（默认 CRUD 无需建文件）                               | 新增页面、给模块加页面   |
| `cube-add-api`       | **已迁移**至 `cube-add-page`，请勿再用                                                 | —                        |
| `cube-layout`        | 新增 / 注册 / 切换页面布局（`registerLayout` + CSS Token 规范）                        | 自定义布局、切换布局     |
| `cube-lov`           | LOV 值集（枚举 / 列表下拉）全链路配置                                                  | 配置值集、枚举下拉       |
| `cube-page-override` | Section 机制覆盖 / 扩展框架组件（搜索栏 / 表格 / 工具栏 / 表单字段…）                  | 覆盖页面区块、自定义组件 |
| `workbench-widget`   | 工作台业务部件的后端注册、角色策略与 Vue 渲染器                                      | 工作台部件扩展 |
| `modal-organize`     | 命令式弹窗组织规范（`.vue` + `openXxx.ts` 成对放置）                                   | 弹窗放哪、弹窗结构       |

> 详细步骤见各 `SKILL.md`。

## 扩展机制
- **Section 覆盖**：在应用 `views/<area>/<controller>/` 下放置大写开头的 `.vue`（如 `ListSearchBar.vue`、`FormContent.vue`），由 `cubeFront` 插件自动扫描注册，覆盖框架默认区块，无需改框架源码。完整约定见 [`docs/guides/customize-page.md`](./docs/guides/customize-page.md)。
- **弹窗**：遵循 `modal-organize`，每个弹窗一个文件夹（组件 + `openXxx.ts`）。
- **布局**：`registerLayout()` 注册，详见 `cube-layout`。

## 测试建议
- **组件测试（推荐锁死「字段类型渲染」）**：挂载 `FormContent` / 列表页，喂入不同 `typeName` / `itemType` 的字段元数据，断言渲染出正确控件（`inputNumber` / `switch` / `datePicker` / `timePicker` / `select` / `upload` / `colorPicker` / `iconSelector` / `textarea` / `jsonEditor`…）。正好覆盖「每种字段类型都能正常渲染」。
- **E2E（锁死「完整 CRUD」）**：Playwright 启动真实 `UserCenter` + `web` dev，走 新增 → 列表 → 编辑 → 提交 → 删除。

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
