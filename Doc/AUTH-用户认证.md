# 用户登录验证（登录 / 注册 / 忘记密码）

> 本文档是魔方用户验证业务的**权威总览**，同时覆盖 **MVC（服务端渲染）** 与 **API（前后端分离）** 两种接入方式。
> 登录、注册、忘记密码三大业务，及其下所有登录/注册/找回方式，均在此完整定义。

---

## 1. 业务全景

```
用户验证业务
├── 登录
│   ├── 密码登录（RSA 加密传输 + 防爆破 + 外部验证）
│   ├── 手机验证码登录（支持自动注册）
│   ├── 邮箱验证码登录（支持自动注册）
│   ├── 三方登录（OAuth2.0：微信/QQ/钉钉/GitHub 等，全页跳转）
│   └── 微信登录（小程序 / App，API 专用）
├── 注册
│   ├── 用户名注册（用户名 + 密码）
│   ├── 手机注册（手机号 + 短信验证码 + 密码）
│   ├── 邮箱注册（邮箱 + 邮件验证码 + 密码）
│   └── 三方回跳注册/绑定（OAuth 登录后补全资料）
└── 忘记密码（重置密码）
    ├── 手机取回（手机号 + 短信验证码）
    ├── 邮箱取回（邮箱 + 邮件验证码）
    └── 验证问题取回（密保 Q&A）※ 未实现，见 §4.2
```

### 1.1 功能矩阵（实现状态）

| 业务 | 方式 | MVC | API | 后端核心 | 状态 |
|------|------|-----|-----|---------|------|
| 登录 | 密码登录 | ✅ | ✅ | `UserService.LoginByPassword` | 完整 |
| 登录 | 手机验证码 | — | ✅ | `UserService.LoginBySms` | 完整（MVC 页面不提供） |
| 登录 | 邮箱验证码 | — | ✅ | `UserService.LoginByMail` | 完整（MVC 页面不提供） |
| 登录 | 三方登录 | ✅ | ✅（全页跳转） | `SsoController` | 完整 |
| 登录 | 微信登录 | — | ✅ | `SsoController.WxMiniLogin/WxAppLogin` | 完整 |
| 注册 | 用户名注册 | ✅ | ✅ | `UserService.RegisterByPassword` | 完整 |
| 注册 | 手机注册 | — | ✅ | `UserService.RegisterByPhoneCode` | 完整（MVC 页面不提供） |
| 注册 | 邮箱注册 | — | ✅ | `UserService.RegisterByMailCode` | 完整（MVC 页面不提供） |
| 注册 | 三方回跳 | — | ✅ | `UserService.RegisterByOAuthBind` | 完整 |
| 忘记密码 | 手机取回 | — | ✅ | `UserService.ResetBySmsCode` | 完整（MVC 页面不提供） |
| 忘记密码 | 邮箱取回 | — | ✅ | `UserService.ResetByMailCode` | 完整（MVC 页面不提供） |
| 忘记密码 | 验证问题取回 | ❌ | ❌ | 实体无此字段，未实现 | 未实现 |

> **MVC 版简化（2026-08）**：MVC 登录页仅提供 **密码登录 + 用户名注册 + 第三方登录**；手机/邮箱验证码登录、手机/邮箱注册、忘记密码均不在 MVC 页面提供（后端 `UserService` 能力保留，API 版全部可用）。设计参考：`Doc/UI设计/登录页-MVC版.html`（二代简化版）/ `Doc/UI设计/登录页-API版.html`（完整版）。

### 1.2 接入方式差异

| 维度 | MVC（服务端渲染） | API（前后端分离） |
|------|------------------|------------------|
| 登录页 | `~/Admin/User/Login`（Razor 视图 + Bootstrap Tab） | 皮肤自带 `/login` 路由（Vue/React 等） |
| 端点前缀 / 控制器 | `/Admin/User/*`、`/Sso/*`（Admin 区域 `UserController`） | `/Auth/*`、`/Sso/*`（`AuthController`） |
| 请求格式 | HTML 表单 POST（`application/x-www-form-urlencoded`） | JSON（`application/json`） |
| 登录状态 | Cookie 会话（`token-{系统名}`）+ 自动跳转 | `accessToken/refreshToken`（前端自行保存） |
| 密码加密 | `GET /Admin/User/GetLoginKey` + JSEncrypt（PKCS#1v1.5） | `GET /Auth/Challenge` + Web Crypto（RSA-OAEP/SHA-256） |
| 验证码发送 | `POST /Admin/User/SendVerifyCode` | `POST /Auth/SendCode` |
| 登录配置 | `LoginViewModel`（服务端填充） | `GET /Auth/LoginConfig`（JSON） |
| 业务逻辑 | 两者**共用同一套** `UserService` / `SsoController`，不重复实现 | 同左 |

> 核心原则：**业务逻辑全部收敛在 `UserService`**（登录/注册/重置/发码），MVC 控制器与 API 控制器都是薄封装。控制器归属：**API 调用走 `AuthController`（`/Auth/*`），MVC 调用走 Admin 区域 `UserController`（`/Admin/User/*`）**，两侧共用 `AuthEnhancedService` / `UserService` 业务层，不重复实现认证逻辑。

---

## 2. 登录

登录入口统一为 `AuthEnhancedService.Login(LoginModel, HttpContext)`，按 `LoginModel.Category` 分发；**MVC（`UserController.Login`，`POST /Admin/User/Login`）与 API（`AuthController.Login`，`POST /Auth/Login`）均调用该入口**，控制器内不重复实现认证逻辑：

```
AuthEnhancedService.Login
├── Category=Password（默认） → UserService.LoginByPassword（密码 + RSA 解密 + 防爆破 + 外部验证）
├── Category=Mobile           → 本类 LoginBySms            （手机号 + 短信验证码，未注册可自动建号）
└── Category=Mail             → 本类 LoginByMail           （邮箱 + 邮件验证码，未注册可自动建号）
```

`LoginModel` 关键字段：

| 字段 | 说明 |
|------|------|
| `Username` | 用户名 / 手机号 / 邮箱（按 Category 语义） |
| `Password` | 密码，或 RSA 加密后的 Base64 密文；验证码登录时即验证码 |
| `Category` | `AuthCategory` 枚举：`Password=0 / Mobile=1 / Mail=2 / OAuth=3` |
| `Remember` | 记住登录（MVC 写长 Cookie，API 影响令牌有效期） |
| `ChallengeId` | RSA 挑战标识，非空时后端解密 `Password` |
| `CaptchaId/CaptchaCode` | 图片验证码（`CaptchaScene & 1` 启用时必填） |

登录成功后统一执行**多租户校验**（携带 `X-Tenant` 且开启多租户时，登录用户必须属于该租户，否则当作用户不存在返回），通过后走 `CompleteLogin`：记录登录统计 → 自动绑定租户 → 颁发 JWT → 写 Cookie / 返回 Token；用户开启 MFA 时中断返回挂起令牌。

### 2.1 密码登录

**流程**

```
① GET 登录页/登录配置
② （可选）GET Challenge/GetLoginKey 获取 RSA 公钥 → JSEncrypt/WebCrypto 加密密码
③ POST Login（category 缺省=Password），携带 username / 加密密码 / challengeId
④ 服务端：校验图片验证码（如启用）→ 防爆破计数检查 → 私钥解密密码 → 本地验证
    │        ├─ 失败 → 尝试外部验证服务（ExternalAuthUrl，可自动同步用户）
    │        └─ 成功 → CompleteLogin 颁发令牌 / 写 Cookie
⑤ 前端跳转 ReturnUrl 或首页
```

**MVC**（`UserController.Login`，Admin 区域）

```http
GET  /Admin/User/Login?r={returnUrl}            # 登录页（含 challengeId + 公钥）
POST /Admin/User/Login                          # 表单：username/password/challengeId/remember
GET  /Admin/User/GetLoginKey                    # 获取新鲜 RSA 公钥（登录提交前调用）
```

**API**（`AuthController.Login`）

```http
GET  /Auth/LoginConfig?tenant={tenant}          # 登录配置（含 login.password/captcha）
GET  /Auth/Challenge                            # 获取 challengeId + publicKey（RSA-OAEP/SHA-256）
POST /Auth/Login
Content-Type: application/json
{ "username": "admin", "password": "<明文或密文>", "challengeId": "", "captchaId": "", "captchaCode": "" }
```

**安全要点**

- `AllowPlainPassword=false` 时强制加密传输，未带 `challengeId` 直接拒绝；`challengeId` 无效（过期/伪造）明确报错，不静默降级明文
- Challenge 有效期 300 秒、一次性使用（防重放）；前端必须**提交时**获取新鲜公钥，禁止预取缓存复用
- 防爆破：用户名 / IP / 子网(24/16) 三级连续错误计数，超过 `MaxLoginError` 锁定 `LoginForbiddenTime` 秒

### 2.2 手机验证码登录

**流程**

```
① POST SendCode { channel: "Sms", username: 手机号, action: "Login" }  → 下发短信验证码
② POST Login { username: 手机号, password: 验证码, category: "mobile" }
③ 服务端：校验验证码（SmsLoginCodePrefix 缓存）→ 查 User.FindByMobile
    │        ├─ 不存在 → 若 AutoRegister=true 自动建号（Name=P{手机号}，MobileVerified=true）
    │        └─ 存在 → 检查 Enable → CompleteLogin
```

**MVC**（登录面板"手机验证码"子 Tab）

```http
POST /Admin/User/SendVerifyCode   # { channel:"Sms", username, action:"Login" }
POST /Admin/User/Login            # 表单：username=手机号, password=验证码, category=Mobile
```

**API**

```http
POST /Auth/SendCode   # { "channel": "Sms", "username": "13800138000", "action": "Login" }
POST /Auth/Login      # { "username": "13800138000", "password": "1234", "category": "mobile" }
```

> 手机/邮箱验证码登录的 `password` 字段是**验证码**，不做 RSA 加密。

### 2.3 邮箱验证码登录

与手机验证码登录同构：`channel: "Mail"`、`category: "mail"`、按 `User.FindByMail` 查用户，未注册自动建号（`Name=邮箱前缀`，`MailVerified=true`）。

### 2.4 三方登录（OAuth）

**流程（全页跳转，MVC 与 API 皮肤通用）**

```
① 登录页点击三方图标 → GET /Sso/Login?name={provider}&r={returnUrl}
② 记录 OAuthLog（state=log.Id）→ 重定向到提供商授权页
③ 用户授权 → 提供商回调 GET /Sso/LoginInfo/{provider}?code=&state=
④ 用 code 换 accessToken → 取用户信息（OpenID/UserName/Avatar...）
⑤ 按 OpenID 找 UserConnect：
    ├─ 已绑定 → 直接登录该本地用户
    ├─ 未绑定且用户已登录 → 绑定到当前用户
    ├─ 未绑定且未登录 → 自动注册（OAuthConfig.AutoRegister）或跳转补全资料页（OAuth 回跳注册）
    └─ 绑定后写 UserConnect + CompleteLogin
```

**入口**

| 场景 | 端点 |
|------|------|
| 发起三方登录 | `GET /Sso/Login?name={provider}&r={returnUrl}` |
| 授权回调 | `GET /Sso/LoginInfo/{provider}?code=&state=` |
| 绑定/取消绑定（已登录） | `POST /Admin/User/Binds`、`/Sso/Bind`、`/Sso/UnBind` |
| 回跳待注册预填信息 | `GET /Auth/OAuthPendingInfo?token=` |
| 回跳注册 | `POST /Auth/Register { category:"oauth", oauthToken, ... }` |

**说明**

- 提供商配置见 `OAuthConfig` 表（后台 系统管理 → OAuth配置），`Visible` 控制登录页显示
- 登录页仅显示 `Visible=true` 的提供商；`AutoRegister` 控制未绑定用户是否自动建号
- 单点登录场景：禁用本地登录且仅一个三方 → 登录页直接跳转该三方；多个三方 → 展示图标供选择
- 微信小程序/App 走专用端点 `POST /Sso/WxMiniLogin`、`POST /Sso/WxAppLogin`（`code` + `appId`），不走浏览器跳转

### 2.5 MFA 二步验证

`CubeSetting.EnableMfa=true` 且用户自助开启 TOTP 后：账密通过但不下发正式令牌，`Login` 响应 `message` 以 `mfa_required:` 开头并携带挂起令牌，前端引导进入 `/Auth/Mfa/*` 二步验证流程。

---

## 3. 注册

注册入口统一为 `UserService.Register(AuthRegisterModel, HttpContext)`，按 `Category` 分发：

```
UserService.Register
├── Category=Password → RegisterByPassword   （用户名 + 密码，邮箱/手机可选填，不校验验证码）
├── Category=Mobile   → RegisterByPhoneCode  （手机号 + 短信验证码 + 密码，须已发过验证码）
├── Category=Mail     → RegisterByMailCode   （邮箱 + 邮件验证码 + 密码）
└── Category=OAuth    → RegisterByOAuthBind  （三方回跳补全资料绑定）
```

`AuthRegisterModel` 关键字段：`Username / Email / Mobile / Password / ConfirmPassword / Code（验证码）/ Category / OAuthToken / CaptchaId/CaptchaCode`。

**统一规则**

- `AllowRegister=false` 禁止注册
- 图片验证码：`CaptchaScene & 2` 启用时注册须携带 captcha
- 租户：多租户下须携带 `X-App-Id` 或 `X-Tenant` 头
- 禁止使用 OAuth 前缀用户名（`{provider}_`）
- 用户名 / 邮箱 / 手机 均查重
- 密码强度：`PasswordService.Valid`（`PaswordStrength` 正则，空/`*` 不校验）
- **密码可选（手机/邮箱/OAuth 回跳注册）**：密码留空则生成**随机密码**，该账号无法使用密码登录（仅验证码/三方登录），登录后可再主动设置密码，不打扰用户；用户名注册仍须设置密码
- **协议勾选（合规，强制）**：前端注册表单须勾选同意《用户协议》《隐私政策》（未勾选前端拦截，不提交）；后端不再校验（纯前端强制）
- **联系方式验证状态**：只有验证码校验通过才标 `MailVerified/MobileVerified=true`；用户名注册填写的联系方式**保持未验证**（防"未验证却标已验证"）
- 注册成功后自动登录（`CompleteLogin` 写 Cookie/返回 Token），MVC 版落回登录页

### 3.1 用户名注册

用户名 + 密码 + 确认密码；邮箱/手机**可选填**（不校验验证码，保持未验证状态）。

**MVC**：登录页"注册"面板 → "用户名注册"子 Tab，`POST /Admin/User/Register { category:Password, username, password, confirmPassword }`。
**API**：`POST /Auth/Register { category:"", username, email?, mobile?, password, confirmPassword }`。

### 3.2 手机注册

手机号 + 短信验证码 + 密码（**可选**）+ 确认密码。须先 `SendCode(action=Register)` 发送验证码，后端校验 `SmsRegisterCodePrefix` 缓存。密码留空则随机密码（仅验证码登录，登录后可再设置）。

**MVC**：注册面板"手机注册"子 Tab，`POST /Admin/User/Register { category:Mobile, mobile, code, password, confirmPassword }`。
**API**：`POST /Auth/Register { category:"mobile", mobile, code, password, confirmPassword }`。

### 3.3 邮箱注册

邮箱 + 邮件验证码 + 密码（**可选**）+ 确认密码。校验 `MailRegisterCodePrefix` 缓存。密码留空则随机密码（仅验证码登录，登录后可再设置）。

**MVC**：注册面板"邮箱注册"子 Tab，`POST /Admin/User/Register { category:Mail, email, code, password, confirmPassword }`。
**API**：`POST /Auth/Register { category:"mail", email, code, password, confirmPassword }`。

### 3.4 三方回跳注册/绑定

三方登录后用户不存在且未自动注册时，跳转补全资料页：`GET /Auth/OAuthPendingInfo?token=` 取预填信息（建议用户名/邮箱/手机/头像），提交 `POST /Auth/Register { category:"oauth", oauthToken, username?, password, confirmPassword }` 完成建号 + 绑定。

---

## 4. 忘记密码（重置密码）

重置入口统一为 `UserService.ResetPassword(account, code, newPassword, confirmPassword, challengeId, ip)`，按账号格式自动分发：

```
UserService.ResetPassword
├── 账号是手机号 → ResetBySmsCode   （SmsResetCodePrefix 缓存校验）
└── 账号是邮箱   → ResetByMailCode  （MailResetCodePrefix 缓存校验）
```

**流程（两步）**

```
① POST SendCode { channel: Sms|Mail, username: 手机号|邮箱, action: "ResetPassword" } → 下发验证码
② POST ResetPassword { username: 手机号|邮箱, code, newPassword, confirmPassword, challengeId? }
    → 校验验证码 → 查用户 → 校验密码强度 → 更新密码 → 删除验证码缓存
```

**MVC**：登录页"忘记密码"面板两步表单（账号+发送验证码 → 验证码+新密码+确认），提交 `POST /Admin/User/ForgetPassword`（`ResetPwdModel`，新密码支持 GetLoginKey+RSA）。
**API**：`POST /Auth/ResetPassword`（JSON，新密码支持 Challenge 加密）。

**安全要点**

- 新密码同样受 `PasswordService.Valid` 强度校验
- `AllowPlainPassword=false` 时重置须带 `challengeId`（新密码加密传输）
- 验证码一次性、防重放；重置成功后删除验证码缓存
- 发送验证码按 IP 限频（`SmsResetIpPrefix` 等）

### 4.1 手机取回 / 邮箱取回

两者流程完全一致，仅通道不同：手机号 → 短信，邮箱 → 邮件。前端按输入格式自动识别通道（或提供通道切换按钮）。

### 4.2 验证问题取回（密保 Q&A）—— 未实现

- **`XCode.Membership.User` 实体没有 `Question` / `Answer` 字段**（已核实 `用户.cs` 实体与 `Member.xml` 模型，字段仅含 Name/Password/Mail/Mobile 等），密保功能**完全不存在**，管理端 `UserController` 里的 `RemoveField("Question","Answer")` 只是对不存在的历史字段的防御性清理
- **不建议实现**：验证码取回（短信/邮件）是主流且更安全，密保答案易泄露/遗忘
- 若未来需要，需先在 XCode 的 `Member.xml` 增加 `Question`/`Answer` 字段并重新生成实体，再补充 Q&A 流程设计（校验答案 → 直接重置密码，注意 Answer 需加密存储）

---

## 5. 支撑能力

### 5.1 发送验证码

| 端点 | 参数 |
|------|------|
| MVC `POST /Admin/User/SendVerifyCode` | `channel`(Sms/Mail)、`username`(手机号/邮箱)、`action`(Login/Register/ResetPassword/Bind/Notify)、`captchaId/captchaCode` |
| API `POST /Auth/SendCode` | 同上（JSON） |

- 通道实现：`ISmsVerifyCode`（阿里云短信）/ `IMailVerifyCode`（SMTP），后台"系统管理→短信配置/邮件配置"管理
- 按 IP + 账号限频（发送间隔、10 分钟累计次数）
- 验证码缓存前缀：`Sms{Action}CodePrefix` / `Mail{Action}CodePrefix`，过期自动失效
- `CaptchaScene & 4` 启用时发送验证码前须过图片验证码

### 5.2 图片验证码（Captcha）

- `GET /Auth/Captcha`（API）→ 返回 `captchaId` + PNG base64 图片（`DrawingCaptchaService` 算术题，TTL 300 秒）。**MVC 端点未实现**：CubeNC `UserController` 无 `Captcha` action、`ICaptchaService` 未在 CubeNC DI 注册、`UserService` 无验证码校验 → MVC 登录页不提供图形验证码；如需启用需补齐上述后端
- **场景强制（`CaptchaScene` 位掩码）**：`1`=登录、`2`=注册、`4`=发验证码，可组合（如 `3`=登录+注册）；强制要求**不受**自适应豁免
- **风险自适应（`CaptchaRisk`，默认 true）**：CaptchaScene 未覆盖的场景按"机器安全度"动态决定——内网/可信设备/无异常免验证码，公网+近期登录失败/封禁中要求验证码（`UserService.RequireCaptcha`）
  - 风险评分：`0`=内网（127/10/172.16-31/192.168/::1），`1`=公网，`2`=公网+近期登录失败（IP/账号/子网维度），`3`=封禁中（达到 `MaxLoginError`/子网阈值）
  - `CaptchaRiskThreshold`（默认 2）：风险评分达到该值要求验证码
  - **可信设备**：登录/注册成功后标记设备（`CubeDeviceId` Cookie 指纹），有效期内（`TrustedDeviceDays`，默认 30 天）免**自适应**验证码；换 IP 视为不可信；`CaptchaScene` 强制场景**不豁免**
  - 发码场景（防短信轰炸）**不豁免**可信设备
- 校验成功立即失效（防重放）
- 前端（API 皮肤）：按登录配置 `login.captcha`/`register.captcha` 动态显示验证码行；提交/发码被拒（"验证码错误或已过期"）时自动显示并刷新验证码，保证动态风险生效。MVC 登录页不提供

### 5.3 RSA Challenge（密码加密传输）

| MVC | API | 算法 | 用途 |
|-----|-----|------|------|
| `GET /Admin/User/GetLoginKey` | `GET /Auth/Challenge` | 服务端 RSA 密钥对 | 登录密码 / 重置新密码 |

- MVC 用 JSEncrypt（PKCS#1v1.5），API 用 Web Crypto（RSA-OAEP/SHA-256，公钥 PKCS#8 SPKI）
- 挑战 300 秒有效、一次性

### 5.4 登录配置

- API：`GET /Auth/LoginConfig?tenant=` → `{ enableTenant, code, login{password,sms,mail,captcha,sendCode}, register{enabled,password,sms,mail,captcha,requireMailVerify,requireMobileVerify}, oauth[], security{challengeRequired,mfaAvailable,passwordComplexity,passwordStrength} }`；`login.captcha`/`register.captcha`/`login.sendCode` 按当前请求环境**动态判定**（CaptchaScene 强制 + 风险自适应），非静态位掩码。站点名称/Logo/版权/备案/语言选项等品牌信息由匿名接口 `GET /Cube/Site` 提供（见《Api/认证接口设计》2.2）
- MVC：`LoginViewModel` 服务端填充（`DisplayName/AllowLogin/AllowRegister/EnableSms/EnableMail/EnablePasswordComplexity/PasswordStrength/RequireCaptcha/RequireCaptchaRegister/OAuthItems/...`）

### 5.5 令牌与会话

- JWT：`accessToken` + `refreshToken`；`POST /Auth/Refresh` 刷新（自动轮换 + 旧令牌黑名单防重放）
- 登录令牌的 `UserToken.Expire` 取访问令牌与刷新令牌中较晚的到期时间：记住登录为 365 天，普通登录为刷新令牌的 7 天（刷新令牌自身签名期限不变）。访问校验同时检查 JWT 未过期和令牌记录未停用、未过期；旧记录不按 JWT 反推，仍以库里的 `Expire` 为准
- 用户令牌通过 `TokenType` 区分登录、列表分享、附件分享和手工接口令牌；注销、强制下线、刷新轮换和分享撤销在把 `Enable` 改为 false 后，会清除实体缓存和单对象缓存，后续校验重新读取数据库
- 在线服务另有独立定时任务，每 10 分钟把已过期的有限有效期用户令牌改为停用，不依赖在线统计；数据保留服务按 `UserDataRetention`（默认 365 天）删除过期或已停用超过保留期的令牌。会话访问仍以 `Expire` 和启用状态为准
- 官方 Vue 皮肤在 `configs/config.ts` 启用 `auth.tokenRefresh`：访问令牌过期收到 401 后，用刷新令牌与用户名换取新令牌并重放原请求一次；SSO 回跳认证片段同时携带 `refresh_token` 与 `u`，SSO 登录同样具备刷新资格（`SsoSafeDomains` 需只包含可信站点）；密码登录需勾选“记住我”
- 滑动续期仅对纯 Cookie 来源的令牌生效；Bearer 请求由前端持有访问令牌并走 `/Auth/Refresh`，避免服务端静默轮换 Cookie 时吊销当前令牌
- MVC Cookie：`token-{系统名}`（`TokenCookie` 控制）；`LogoutAll` 支持全局注销
- `POST /Auth/Logout` / `GET /Admin/User/Logout` 注销
- `TokenExpire` / `SessionTimeout` 控制有效期

### 5.6 多租户

- 注册/登录通过 `X-App-Id`（OAuth 应用租户）或 `X-Tenant`（租户编码）定位租户
- 登录/注册成功后自动绑定租户（`EnsureTenantUser`）并写租户 Cookie

### 5.7 外部验证

`ExternalAuthUrl` 配置后，本地密码验证失败自动转外部认证服务（企业统一认证），验证成功自动创建/同步本地用户（`ExternalAuthHelper`）。

### 5.8 账号管理（更换绑定 / 注销 / 导出）

| 功能 | MVC | 说明 |
|------|-----|------|
| 更换手机/邮箱 | `POST /Admin/User/BindByVerifyCode { account, code }` | 验证码校验**新号**所有权后绑定/更换（按格式分发手机/邮箱），旧号自动失效；API 可复用 `UserService.BindByVerifyCode` |
| 注销账号 | —（并入 API，原 MVC `/Admin/User/CloseAccount` 已移除） | 依次调起已注册的清理处理器（默认处理器吊销令牌、解绑三方、清理在线/OAuth日志/通知/验证码/用户参数/租户关系/委托代理并脱敏用户行），随后框架**兜底禁用**账号，保留 ID/Name 防重名与审计（见 §5.9） |
| 导出个人数据 | `GET /Admin/User/ExportData` | JSON 文件下载：个人资料 + 第三方绑定 + 令牌记录 |

> 注销与导出依据《中华人民共和国个人信息保护法》、欧盟《通用数据保护条例》（GDPR）等法规提供（注销对应删除权、导出对应数据可携带权），前端入口位于用户信息页"安全中心"区块，按钮与确认弹窗已标注法规说明。

### 5.9 注销与个人数据清理（处理器扩展）

账号注销按 **处理器链 → 兜底禁用** 两段执行：

1. 校验通过后取用户**脱敏前快照**，按注册顺序逐个调用所有 `IAccountCloseHandler`。全部尽力而为，单个处理器异常被隔离记录，不影响其它处理器；
2. 处理器全部跑完后，框架**兜底**将账号 `Enable=false` 并保存。因此即使部分处理器失败，账号也不可再登录，注销结果始终为成功。

框架通过 `TryAddEnumerable` 默认注册 `DefaultAccountCloseHandler`，负责清理框架侧个人数据：

| 数据 | 处理 |
|------|------|
| 令牌 `UserToken` | `RevokeByUser` 全部吊销（置 `Enable=false` 保留审计痕迹，不物理删除） |
| 三方绑定 `UserConnect` | 按 UserID 删除 |
| 在线记录 `UserOnline` | 按 UserID 删除 |
| `OAuthLog` | 按 UserId 删除（含第三方 OpenID/访问令牌等敏感信息） |
| `NotificationRecord` | 按 UserId 删除（站内信/短信/邮件等个人消息） |
| `VerifyCodeRecord` | 按 UserId 删除；并按注销前手机/邮箱匹配删除（未登录发码时 UserId 可能为 0） |
| `Parameter`（用户字典参数） | 按 UserID 删除；`UserID=0` 的系统参数保留 |
| `TenantUser` | 按 UserId 删除租户关系 |
| `PrincipalAgent` | 委托人与代理人双向删除 |
| `User` 行 | 脱敏：`Password/Mail/Mobile/DisplayName/Avatar/Code/LastLoginIP/RegisterIP/Ex4~Ex6` 置空，`Age/AreaId/Ex1~Ex3` 置零，邮箱手机验证标记复位；保留 `ID/Name` 与 `Enable`（由兜底统一禁用） |

> 保留不清理：日志类 `Log`/`AppLog` 与统计 `UserStat`——属审计与运营统计范畴，按合规要求保留。
> 冷静期/自助恢复暂不提供：注销为不可逆操作，如需恢复账号请联系管理员。

| 维度 | 说明 |
|------|------|
| 接口 | `NewLife.Cube.Services.IAccountCloseHandler.HandleAsync(IUser user, String ip, CancellationToken)` |
| 快照 | `user` 为**脱敏前快照**（含 ID/Name/Mail/Mobile/DisplayName 等原始值），可安全用于定位下游数据 |
| 注册 | `services.AddSingleton<IAccountCloseHandler, MyHandler>()`，AddCube 前后任意时机均可；**必须 Singleton**（框架从根容器解析全部实现，不支持 Scoped/Transient） |
| 失败策略 | 全部尽力而为：单个处理器异常被隔离记录，不影响其它处理器；账号禁用由框架兜底完成 |
| 埋点 | 每个处理器调用处生成 `CloseAccount:{处理器名}` 子 Span，成功记 Value，异常记错误 |
| 触发范围 | 当前仅用户自助注销：API `POST /Auth/CloseAccount`（`AuthController`；原 MVC `/Admin/User/CloseAccount` 已移除）；管理端删除用户暂不触发 |

```csharp
/// <summary>订单模块：注销时清理账号关联数据</summary>
public class OrderAccountCloseHandler : IAccountCloseHandler
{
    public Task HandleAsync(IUser user, String ip, CancellationToken cancellationToken = default)
    {
        // 删除与该账号关联的业务数据（务必幂等）
        // ErpOrder.DeleteByUserId(user.Id);
        return Task.CompletedTask;
    }
}

// 注册（Program.cs / Startup.cs）。必须 Singleton
services.AddSingleton<IAccountCloseHandler, OrderAccountCloseHandler>();
```

---

## 6. 配置项（CubeSetting）速查

| 配置项 | 默认 | 说明 |
|--------|------|------|
| `AllowLogin` | true | 允许密码登录 |
| `AllowRegister` | true | 允许注册 |
| `EnableSms` | false | 短信验证码：手机登录/注册/找回通道 |
| `EnableMail` | false | 邮件验证码：邮箱登录/注册/找回通道 |
| `AutoRegister` | — | 手机/邮箱验证码登录时未注册自动建号 |
| `AllowPlainPassword` | true | 允许明文密码；false 强制 RSA 加密传输 |
| `PaswordStrength` | 强密码正则 | 密码强度正则（空/`*` 不校验），注意拼写 |
| `EnablePasswordComplexity` | true | 是否启用密码复杂度校验（注册与修改密码；登录页不校验，仅要求密码非空） |
| `CaptchaScene` | 0 | 图片验证码**场景强制**位（1=登录,2=注册,4=发码，可组合；强制不受自适应豁免） |
| `CaptchaRisk` | true | 风险自适应验证码：自动感知机器安全度，不安全环境要求验证码 |
| `CaptchaRiskThreshold` | 2 | 风险阈值（0=内网,1=公网,2=公网+失败,3=封禁），达到该值要求验证码 |
| `TrustedDeviceDays` | 30 | 可信设备有效期（天），期内免**自适应**验证码 |
| `MaxLoginError` / `LoginForbiddenTime` | — | 防爆破：错误次数 / 锁定秒数 |
| `MaxLoginErrorBySubnet24/16` | — | 子网级防爆破 |
| `EnableMfa` | false | 开放 MFA（TOTP）能力 |
| `TokenCookie` | — | MVC 是否写令牌 Cookie |
| `TokenExpire` / `SessionTimeout` | — | 令牌 / 会话有效期 |
| `DefaultRole` | — | 注册默认角色 |
| `ExternalAuthUrl` | 空 | 外部验证服务地址 |
| `LoginTip` / `LoginLogo` / `LoginBackground` / `Copyright` / `Registration` | — | 登录页展示配置 |

---

## 7. 端点对照总表

> 列含义：**MVC**＝Admin 区域 `UserController`（`/Admin/User/*`）；**API**＝`AuthController`（`/Auth/*`）。登录两端点 `UserController.Login` / `AuthController.Login` 共用 `AuthEnhancedService.Login`（含多租户校验）。

| 业务 | MVC | API |
|------|-----|-----|
| 登录页/配置 | `GET /Admin/User/Login` | `GET /Auth/LoginConfig` |
| 图片验证码 | `GET /Admin/User/Captcha` | `GET /Auth/Captcha` |
| RSA 公钥 | `GET /Admin/User/GetLoginKey` | `GET /Auth/Challenge` |
| 登录 | `POST /Admin/User/Login` | `POST /Auth/Login` |
| 发送验证码 | `POST /Admin/User/SendVerifyCode` | `POST /Auth/SendCode` |
| 注册 | `POST /Admin/User/Register` | `POST /Auth/Register` |
| 重置密码 | `POST /Admin/User/ForgetPassword` | `POST /Auth/ResetPassword` |
| 令牌刷新 | `POST /Admin/User/RefreshToken` | `POST /Auth/Refresh` |
| 当前用户 | `GET /Admin/User/Info` | `GET /Auth/Info` |
| 注销 | `GET /Admin/User/Logout` | `POST /Auth/Logout` |
| 三方登录 | `GET /Sso/Login` / `GET /Sso/LoginInfo` | 同左（全页跳转） |
| 微信登录 | — | `POST /Sso/WxMiniLogin` / `POST /Sso/WxAppLogin` |
| 绑定 | `POST /Admin/User/BindByVerifyCode`、`/Sso/Bind` | `POST /Auth/Register(category=oauth)` |
| 更换手机/邮箱 | `POST /Admin/User/BindByVerifyCode` | 复用 `UserService.BindByVerifyCode` |
| 注销账号 | —（并入 API，原 MVC 端点已移除） | `POST /Auth/CloseAccount`（`AuthController`，复用 `UserService.CloseAccount`，触发下游清理处理器） |
| 导出个人数据 | `GET /Admin/User/ExportData` | 复用 `UserService` 数据组装 |

---

## 8. MVC 登录页设计（2026-08 二代简化版）

MVC 登录页采用"两大面板"结构（`~/Admin/User/Login`，ACE 风格，设计参考 `Doc/UI设计/登录页-MVC版.html`）：

```
登录卡片
├── 品牌区（Logo / 系统名 / 副标题）
├── 主 Tab：登录 | 注册(可选)
├── 登录面板
│   └── 密码登录：用户名 + 密码 + 记住我 + 登录按钮（RSA 加密，`GetLoginKey` 新鲜公钥）
├── 注册面板
│   └── 用户名注册：用户名 + 密码 + 确认密码 + 协议勾选（密码强度动态校验）
└── 第三方登录（OAuthConfig.Visible 图标列表，flex 换行居中）
```

要点：

- **MVC 版定位简化**：不支持手机/邮箱验证码登录、无忘记密码面板；注册仅用户名方式（手机/邮箱注册需验证码，MVC 页面不提供）
- 图形验证码 MVC 后端未实现（见 §5.2），登录页不提供
- 密码强度正则由 `CubeSetting.PaswordStrength` 下发前端动态校验（空/`*` 跳过），仅用于注册面板；登录面板不校验复杂度，存量弱密码（如默认 admin）必须允许登录；所有密码框支持 RSA 加密传输
- 样式独立于 `Cube.css`（`@res/cube-login.css`），图标用 FontAwesome；`MLogin.cshtml`（移动版）与桌面版同构
- 完整功能参考（API 版）：`Doc/UI设计/登录页-API版.html`（含 密码/手机/邮箱 登录子Tab、三方式注册、忘记密码、第三方登录）

---

## 9. 常见问题

- **注册后是否自动登录？** MVC 版注册成功落回登录页（历史行为，需手动登录）；API 版 `/Auth/Register` 直接返回 Token。
- **手机/邮箱验证码登录提示"验证码已过期"？** 发送验证码与登录间隔超过有效期（默认 10 分钟），重新发送即可。
- **验证码登录提示"用户不存在"？** 未开启 `AutoRegister`；开启后首次验证码登录自动建号。
- **`AllowPlainPassword=false` 但登录报"禁止明文"？** 前端未走 Challenge 流程，检查是否调用 `GetLoginKey`/`Challenge` 并携带 `challengeId`。
- **密保问题找回可用吗？** 未实现，请使用手机/邮箱验证码取回。

---


    
