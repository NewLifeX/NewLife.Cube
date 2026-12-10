# 多租户

> 本文是多租户这一子系统的唯一说明文档，合并自原《PERM-魔方多租户架构》与手册《第10章 多租户架构》。
>
> 前缀说明：多租户是**横切子系统**（实体、成员关系、登录识别、数据隔离、界面可见性都涉及），与 `DATA-`、`MVC-`、`SPA-` 同级，因此独立使用 `TENANT-` 前缀，不再挂在权限域 `PERM-` 下。
>
> 阅读顺序按功能链路：租户是什么 → 怎么建 → 谁属于它 → 怎么登录进来 → 怎么切换 → 数据怎么隔离 → 怎么配置 → 出问题怎么查。
>
> 在线教程：https://newlifex.com/cube/cube_tenant

---

## 0. 一页纸速览

| 问题 | 结论 |
|------|------|
| 有几种用法？ | 三种：纯后台（`EnableTenant=false`）、租户模式下的管理后台（`TenantId=0`）、租户模式下的租户（`TenantId>0`） |
| 数据怎么隔离？ | 共享数据库、共享表，靠 `TenantId` 行级隔离；没有独立库/独立 Schema 模式 |
| 进入租户后用什么角色？ | **租户关系里的角色替代用户自有角色**，后台角色不会带进租户 |
| 租户能自己建角色吗？ | **不能**。租户复用全局角色，权限位由系统管理员在后台维护 |
| 租户默认有哪些角色？ | 普通用户、高级用户、租户管理员（`TenantMemberRules.DefaultRoleNames`） |
| 历史租户没有角色组怎么办？ | 不用迁移脚本。保存租户时写回默认三角色，读取与校验同样兜底 |
| 为什么后台能看用户列表，进租户就 403？ | 租户内用的是租户角色；提示会带上当前租户名（`TenantDeniedTip`） |
| 登录页怎么知道在哪个租户？ | `LoginShowTenant` 显示「正在登录：{租户}」，`LoginTenantSwitch` 再提供切换下拉 |

---

## 1. 多租户模式对比

| 模式 | 数据库 | 表 | 隔离级别 | 成本 | 适用场景 |
|------|--------|-----|---------|------|---------|
| 独立数据库 | 每租户独立 | 独立 | 最高 | 高 | 大客户、高安全要求 |
| 共享数据库独立 Schema | 共享 | 每租户独立 | 高 | 中 | 中型 SaaS |
| **共享表（魔方采用）** | 共享 | 共享 + `TenantId` | 中 | 低 | 标准 SaaS |

魔方的取舍：用行级隔离换低运维成本。数据量特别大的租户，按第 9.2 节「大租户处理」独立部署，不在代码里做分库分表。

---

## 2. 租户实体 `Tenant`

位置：`XCode.Membership.Tenant`（模型定义见 `XCode/Membership/Models/TenantModel.cs`，接口见 `Interfaces/ITenant.cs`）。

| 字段 | 含义 | 使用说明 |
|------|------|---------|
| `Id` | 编号 | `0` 保留给"管理后台"，不指向任何真实租户 |
| `Code` | 编码 | 唯一，可出现在 URL / `X-Tenant` 请求头中 |
| `Name` | 名称 | 界面展示；登录页提示、无权限提示都用它 |
| `Type` | 类型 | 免费 / 个人 / 企业 / 旗舰，用于业务分级 |
| `Enable` | 启用 | 关闭后该租户的用户无法登录、查询返回空 |
| `Level` | 等级 | 租户级别或套餐版本，数字越大功能越多 |
| `ManagerId` | 管理者 | 租户管理员用户编号 |
| `RoleIds` | 角色组 | **本租户可选的全局角色**，见第 3 章 |
| `Expired` | 过期时间 | 到期自动禁用租户，空表示永不过期 |
| `Logo` / `Domain` | 品牌与域名 | 站点品牌、独立域名识别 |
| `MaxUsers` / `MaxStorage` | 配额 | 0 表示不限制；字段已存在，**框架未内置强制校验**，需要时自行在业务里判断 |
| `DatabaseName` / `TableName` | 分库/分表名 | 预留，默认空 |
| `Remark` | 描述 | |

---

## 3. 成员关系与租户角色

### 3.1 `TenantUser` 记录"谁在哪个租户"

字段：`TenantId`、`UserId`、`Enable`、`DepartmentId`、`RoleId`（主角色）、`RoleIds`（附加角色）。

一个用户可以属于多个租户，每个租户里的角色可以不同。

### 3.2 进入租户后，角色被"替代"而不是叠加

| 用法 | 租户上下文 | 鉴权用的角色 |
|------|-----------|-------------|
| 纯后台（非租户） | `EnableTenant=false` | 用户自有角色（`User.RoleId` + `User.RoleIds`） |
| 租户模式 · 管理后台 | `TenantId=0` | 用户自有角色 |
| 租户模式 · 进入租户 | `TenantId>0` | **租户关系角色**（`TenantUser.RoleId` + `TenantUser.RoleIds`） |

`User.GetRoleIds()` 在租户上下文下只取租户关系的角色。因此"后台能看的页面，租户里不一定能看"是设计本意，不是 bug。反过来，曾尝试在自有角色上叠加租户角色，会导致 `User.Roles` 与 `ManageProvider.Has` 两条鉴权路径不一致，已放弃。

### 3.3 租户内复用全局角色

- 可用角色全部来自全局角色（`Role.TenantId = 0`），租户内**不新建角色**。
- 原因：新建角色必须勾选菜单与权限位，而租户管理员不应该看到全系统的菜单和权限体系。
- 系统管理员在 **管理后台 → 角色 → 权限** 配好权限位，租户只负责"选角色"。

### 3.4 角色组为空时自动兜底

`Tenant.RoleIds` 为空时，按默认三角色（普通用户、高级用户、租户管理员）处理：

- **保存租户时**补齐并写回数据库，不是只在读的时候假装有；
- **读取与校验时**同样兜底（`TenantMemberRules.ResolveAllowedRoleIds`），所以历史租户不需要迁移脚本。

> 2026-12 之前有个缺陷：成员角色下拉在 `RoleIds` 为空时是空的，导致成员分配不了角色，进租户后处处 403。现已统一走 `ResolveAllowedRoleIds`。

### 3.5 成员操作保护

- 不能停用或移除最后一个租户管理员；
- 租户管理员只能在本租户可用角色里选，不能给自己提权；
- 成员入口默认从「租户列表 → 成员」进入，租户关系页不参与菜单搜索。

---

## 4. 登录与租户识别

### 4.1 登录页先说明"正在登录哪个租户"

`GET /Auth/LoginConfig` 返回三个字段：

| 字段 | 作用 |
|------|------|
| `tenantName` | 当前解析到的租户名 |
| `loginShowTenant` | 是否在登录页显示提示 |
| `loginTenantSwitch` / `tenants[]` | 是否提供租户下拉，以及可切换的租户列表（只含启用租户的编号/编码/名称） |

登录链接可以带 `?tenant={编号|编码|名称}`。登录页切换租户只重新拉取登录配置，**不调用切换接口**（此时还没登录）。

### 4.2 请求里怎么识别租户

优先级从高到低（`HttpContext.GetTenantId()`）：

1. 请求头 `X-Tenant`：传**租户编码**，适合前后端分离、小程序；
2. 请求头 `X-Tenant-Id`：传数字编号，已由 `X-Tenant` 取代，仅为兼容旧客户端保留；
3. 查询串 `?tenantId=`：数字编号，调试/回调用；
4. Cookie `TenantId-{系统名}`：数字编号，浏览器模式使用；已设 `HttpOnly`，脚本改不了。

伪造、不存在或已停用的租户标识一律拒绝。

### 4.3 JWT 里不放租户

用户可能属于多个租户，登录后还要能切换，所以租户不进令牌，靠请求头/Cookie 携带。

认证层统一执行 `ValidateTenant`：

- 未开启多租户 → 放行；
- 系统管理员 → 可进管理后台（`TenantId=0`），也可进任意租户；
- 普通用户 → 必须处于有效租户（`TenantId>0`），否则拒绝，避免落到租户 0 或空上下文看到全量数据。

---

## 5. 切换租户

三处入口，行为一致：

| 入口 | 说明 |
|------|------|
| 壳层切换器 | 顶栏或用户信息区，显示当前租户，展开可选；系统管理员额外有「系统管理后台」 |
| 我的租户页 | 个人中心列出本人加入的全部租户（角色、状态、加入时间），可切换 |
| 接口 `Auth/SwitchTenant` | 前端调用入口，`tenantId=0` 表示回到系统管理后台 |

规则：

- `tenantId=0` 是合法值，不能当"没选"过滤掉；
- 管理后台（租户 0）只有系统管理员能进；普通用户只能切到自己有效的成员租户；
- 切换成功后菜单、列表、按钮权限都要刷新；
- 切换失败保持原租户并提示，不能静默。
- 前端调用切换接口时要清空 `X-Tenant` 头，否则服务端会优先信头、切换不生效。

界面完整要求见《[皮肤功能清单](UI设计/皮肤功能清单.md)》SPA-12（B-04）、SPA-72（G-04）。

---

## 6. 数据隔离

### 6.1 三层防线

| 层 | 位置 | 做什么 |
|----|------|--------|
| 数据层 | `TenantFilter`（XCode 实体过滤器，旧名 `TenantModule` 已废弃） | 新增时自动写 `TenantId`；增删改校验归属 |
| 控制器层 | `ReadOnlyEntityController2.CreateWhere` | 为租户数据源实体追加 `TenantId` 过滤 |
| 单实体 | 写操作校验 | 修改/删除前比对实体 `TenantId` 与当前租户 |

### 6.2 查询 fail-closed

多租户开启且实体是租户数据源时：

| 当前上下文 | 查询结果 |
|-----------|---------|
| 无租户上下文 | `1=0` 空集（可配置为直接抛错，见 `TenantQueryPolicy`） |
| `TenantId=0`（管理后台） | 不加过滤，可看全部租户 |
| `TenantId>0` 且租户有效 | 追加 `TenantId` 过滤 |
| 租户不存在或已禁用 | `1=0` 空集 |

宁可返回空，也不返回全量——这是防"伪造租户 Id 绕过隔离"的关键。

### 6.3 写操作强制归属

新增时强制 `TenantId` = 当前租户；修改/删除时校验实体归属，不匹配直接拒绝。

### 6.4 跨租户读取

确实需要跨租户读数据时（例如租户列表、成员关系汇总），用 `EntityFilterScope.SuppressAll()` 临时抑制过滤，作用域结束自动恢复。不要用"伪造 `TenantId=0`"来绕过。

---

## 6.5 租户上下文的单一设置者

**一句话：租户上下文只由 `DataScopeMiddleware` 设置和还原，其他任何地方都不许改。**

### 谁设、谁还原

| 时机 | 位置 | 做什么 |
|------|------|--------|
| 请求进入 | `DataScopeMiddleware.Invoke` | 按 `GetTenantId()` 解析一次，`SetTenant` 写入 `TenantContext` |
| 请求结束 | 同一方法的 `finally` | 无条件还原为进入时的值 |

`finally` 里"无条件还原"是硬要求：`TenantContext` 存在 `AsyncLocal` 上，不还原就会泄漏到线程池里的下一个请求或后台任务。

### `GetTenantId` 的解析顺序

```
Cookie（用户在界面上点选的租户）
  → X-Tenant（租户编码）
  → X-Tenant-Id（旧客户端兼容）
  → Query tenantId（调试 / 回调用）
```

**Cookie 排第一**是有意的：租户切换器把用户的选择写在 Cookie 里，如果让请求头优先，前端随手注入的 `X-Tenant` 就会盖掉用户的选择，"切回管理后台"这类操作永远不会生效。

### 谁可以读

任何地方都可以读 `TenantContext.CurrentId`，这是只读操作，也是 `User.GetRoleIds()` 判断"当前在哪个租户取角色"的依据。

### 谁不可以改

鉴权、授权过滤器、服务层、业务代码**一律不得修改租户上下文**。原因：

- 鉴权跑在 `DataScopeMiddleware` 的 `_next()` 内部，此时上下文本来就是有效的，不需要再设一次
- 在不同位置各设一次，会出现"同一个请求里不同代码看到不同租户"的错位，排查成本极高

### 允许的临时覆盖

极少数场景确实需要在请求内切换租户，**必须成对使用并按原值还原**：

| 场景 | 做法 |
|------|------|
| 登录成功后选定租户 | `ChooseTenant` 内部 `SetTenant`，`UserService` 据此写 Cookie |
| SSO 指定登录租户 | `try { SetTenant(...) } finally { TenantContext.Current = 原值 }` |
| 注册接口按入口租户落库 | 同上，`finally` 还原 |

写法上参考 `UserController.Register`：进入前保存 `oldTenant`，`finally` 里还原。

---

## 7. 配置与使用

### 7.1 开启多租户

```csharp
[Description("多租户。是否支持多租户，租户模式禁止访问系统管理，平台管理模式禁止访问租户页面")]
[Category("系统功能")]
public Boolean EnableTenant { get; set; }
```

也可以在数据库参数表里设 `Cube:EnableTenant = true`。开启后，`DataScopeMiddleware` 会在请求入口解析租户、写入上下文，并在请求结束时无条件恢复（防止跨请求泄漏）。

### 7.2 菜单按模式区分

```csharp
[Menu(100, true, Mode = MenuModes.Admin)]                    // 只在管理后台显示
[Menu(100, true, Mode = MenuModes.Tenant)]                   // 只在租户里显示
[Menu(100, true, Mode = MenuModes.Admin | MenuModes.Tenant)] // 两边都显示
```

菜单模式校验在授权层执行，URL 直达也会被拦。

### 7.3 界面可见性三个开关

| 配置项 | 默认 | 作用 |
|--------|------|------|
| `TenantDeniedTip` | `true` | 租户内无权限时，提示里追加「(Current tenant: {租户名})」 |
| `LoginShowTenant` | `false` | 登录页显示「正在登录：{租户}」 |
| `LoginTenantSwitch` | `false` | 登录页提供租户下拉（依赖 `LoginShowTenant` 才有意义） |

建议先开 `LoginShowTenant` 再开 `LoginTenantSwitch`。这三个开关是**全局**的，不做租户级配置：某个租户自己关掉提示，会让其他用户更难判断自己在哪，排查成本反而上升；要差异化就换 Logo、名称，而不是藏上下文。

### 7.4 实体接入租户

1. 实体增加 `TenantId` 字段（`Model.xml`），实现 `ITenantSource`；
2. 控制器无需特殊处理，`CreateWhere` 自动追加过滤，`TenantFilter` 自动校验；
3. 自定义配置类想按租户区分时，查询方法加 `tenantId` 参数，例如 `OAuthConfig.GetValids(tenantId, grantType)`。

---

## 8. 排查清单

### 8.1 进租户就 403

1. 看提示里的租户名，确认不是进错租户；
2. 看该用户在**租户关系**里的角色（后台角色不带进租户）；
3. 看该角色的权限位是否覆盖目标菜单的查看权限；
4. 新租户或历史租户，确认 `Tenant.RoleIds` 是否已兜底为默认三角色。

### 8.2 首次请求 403、刷新后正常

按当前架构，鉴权与判权限都发生在 `DataScopeMiddleware` 的 `_next()` 内，租户上下文当时有效，**不应该出现这种抖动**。若仍出现，按下面顺序排查：

1. 是不是"首次带 JWT、之后带 Cookie"造成的差异——检查首次请求的 `Authorization` 头与 `getRoleIds` 结果；
2. 有没有代码在请求中途改写了租户上下文（搜 `TenantContext.Current =`），且没有在 `finally` 还原；
3. 请求是否绕过了 `DataScopeMiddleware`（自建管道、单元测试里的裸 `HttpContext`）。

### 8.3 菜单看不到

先确认当前是管理后台还是租户：纯 `MenuModes.Admin` 的菜单在租户里不出现，纯 `MenuModes.Tenant` 的菜单在后台也不出现。

### 8.4 切换租户没反应

- 检查前端是否还带着 `X-Tenant` 头（会覆盖切换结果）；
- 检查当前用户是否真有目标租户的有效成员关系；
- 检查目标租户是否已停用。

### 8.5 登录时提示"用户不存在"

登录请求显式带了无效租户（不存在、已停用、所属应用未分配租户）时，会按"用户不存在"拒绝登录，不泄露租户是否存在。处理步骤：

1. 核对链接里的 `?tenant=` 或请求头 `X-Tenant` 的编码是否写错；
2. 确认租户的 `Enable` 是否为真；
3. 小程序/开放平台场景还要确认 `X-App-Id` 是否绑定了该租户（应用未设租户时显式声明租户会被拒）。

### 8.6 常见问答

**如何判断当前是哪种模式？**

```csharp
var tenantId = TenantContext.CurrentId;   // 0 = 管理后台，>0 = 租户
var enabled = CubeSetting.Current.EnableTenant;
```

**后台任务里怎么按租户执行？**

```csharp
var old = TenantContext.Current;
TenantContext.Current = new TenantContext { TenantId = 123 };
try { /* 查询自动带租户过滤 */ }
finally { TenantContext.Current = old; }
```

---

## 9. 开发与运维建议

### 9.1 新建租户要做什么

1. 在管理后台创建租户，填编码、名称；角色组留空会自动补默认三角色；
2. 加成员：从租户列表进「成员」，搜用户、选角色；
3. 需要专属负责人时，指定租户管理员（`ManagerId`）；
4. 品牌、域名、语言等按需在该租户上配置。

### 9.2 大租户处理

某个租户数据量特别大时，推荐**独立部署一套系统**并把该租户迁过去（新系统可 `EnableTenant=false`），不要在共享表上做分库分表，复杂度不划算。

### 9.3 缓存

共享数据库、主键全局唯一，因此缓存不需要按租户拆 Key，实体缓存可正常使用。

### 9.4 配额

`MaxUsers` / `MaxStorage` 目前只是字段，没有内置强制。需要在新增用户、上传文件等处自行判断并给出明确错误提示。

---

## 附录：相关源码位置

| 组件 | 路径 |
|------|------|
| `ITenant` / `ITenantUser` | `NewLife.XCode/XCode/Membership/Interfaces/` |
| `Tenant` / `TenantUser` 模型 | `NewLife.XCode/XCode/Membership/Models/` |
| `TenantContext` | `NewLife.XCode/XCode/Membership/ITenantSource.cs` |
| `TenantFilter`（实体过滤器） | `NewLife.XCode/XCode/Membership/TenantFilter.cs` |
| 鉴权扩展点 `ICubeTenantAuthHint` | `NewLife.XCode/XCode/Membership/ICubeTenantAuthHint.cs` |
| 租户上下文中间件 | `NewLife.CubeNC/WebMiddleware/DataScopeMiddleware.cs` |
| 租户解析、校验、切换、成员授权 | `NewLife.CubeNC/Membership/ManagerProviderHelper.cs` |
| 查询过滤 | `NewLife.Cube/Common/ReadOnlyEntityController2.cs` |
| 租户角色兜底规则 | `NewLife.Cube/Areas/Admin/TenantMemberRules.cs` |
| 租户与成员管理页 | `NewLife.CubeNC/Areas/Admin/Controllers/TenantController.cs`、`TenantUserController.cs` |
| 配置项 | `NewLife.Cube/Setting.cs` |

历史实现细节另见《[架构设计](架构设计.md)》的设计决策表。

## 设计决策

| 决策 | 原因 | 回退损失 |
|------|------|----------|
| 租户上下文只由 `DataScopeMiddleware` 设置 | 多一个设置点就多一套时序假设，出问题表现为"同一请求不同代码看到不同租户" | 少数场景需显式 `try/finally` 自行还原 |
| `GetTenantId` 中 Cookie 优先于请求头 | Cookie 是用户在界面上的显式选择，请求头常由前端注入，不能盖掉用户意图 | 依赖 `X-Tenant` 覆盖 Cookie 的老客户端需改用 Cookie |
| 撤销 `ICubeTenantAuthHint` 鉴权快照 | 鉴权与判权限同处 `DataScopeMiddleware` 的 `_next()` 内，上下文始终有效，快照解决的是不存在的问题 | 无；`GetRoleIds()` 直接读 `TenantContext` 即可 |

## 变更记录

| 版本 | 日期 | 说明 |
|------|------|------|
| v2.1 | 2026-12-10 | 明确租户上下文单一设置者（仅 `DataScopeMiddleware`），`GetTenantId` 改为 Cookie 优先；撤销曾引入的 `ICubeTenantAuthHint` 鉴权快照方案 |
| v2.0 | 2026-12-10 | 合并两份旧文档，改为按功能链路组织；补充租户角色体系、可见性开关、排查清单；删除与代码不符的示例 |
| v1.1 | 2025 | 统一 `TenantContext` 体系，增强 `TenantModule` 校验 |
| v1.0 | 2024 | 初始多租户架构设计 |
