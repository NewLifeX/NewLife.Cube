# 构建与发布

## 本地构建

在 `web/` 目录执行：

```powershell
pnpm build
```

Vite 默认将产物写入 `../wwwroot`，并生成 source map。发布前建议顺序执行：

```powershell
pnpm run type-check
pnpm run lint:eslint
pnpm run test:unit
pnpm build
```

### 嵌入 DLL 后验证本站已换新包

`NewLife.Cube.Vue.dll` 会把 `wwwroot` 下的全部产物嵌进程序集，`Bin/UserCenter` 运行的是这份 DLL，而不是源码目录里的静态文件。因此跑完 `pnpm build` 后，必须重新执行完整的 `dotnet build UserCenter/UserCenter.csproj`（不要加 `--no-dependencies`），再重启正在运行的 UserCenter，并核对首页返回的 `index.html` 所引用的 `assets/index-*.js` 与 `NewLife.Cube.Vue/wwwroot/index.html` 一致。只重建后端或只刷新浏览器不会换掉旧前端，常见表现是接口已正常、页面仍在使用旧版本的卡片地址或图表 key。

## npm 包

在 `web/` 目录执行 `pnpm pack:npm`。该命令生成预编译 npm 包，包含 ESM、类型声明及 CSS。
也可先执行 `pnpm build:npm`，再将 `dist/npm` 交给 npm 发布。
构建读取 `CUBE_VUE_VERSION` 和 `CUBE_JS_VERSION` 作为 Vue 包版本及公共逻辑包版本的可选覆盖。
仓库根目录也提供统一本地入口：`pnpm pack:npm:vue`；该入口依次执行依赖安装、Vue 单测、`build:npm`，
并默认在 `out/npm-vue` 生成 tgz。基础公共包可使用 `pnpm pack:npm:cube`，NuGet 可使用
`pnpm pack:nuget`。这三个脚本与 GitHub Actions 工作流共用构建和校验逻辑，不需要另写本地发版命令。
本地包根入口默认打 beta；Vue 包通过版本环境变量覆盖，不修改原 manifest；公共包脚本会临时修改
manifest 后打包，并在正常或异常退出时还原。

### 自动发布

`publish-npm-vue.yml` 在 GitHub `master` 上收到 Vue 源码、基础包或工作区依赖的相关变更时，
发布带时间戳的 `@newlifex/cube-vue@beta`。推送 `v*` 标签时，按 `web/package.json` 的版本发布
`latest`，只有高于 npm 当前稳定标签的版本才会发布。也可在 Actions 手动运行，`master` 发布
`beta`，其他引用发布 `latest`。

Vue 包使用已在 npmjs.org 上可安装的基础包版本。预发布使用同一基础版本、同一份基础包源码的
正式版或 beta，稳定版依赖 `packages/cube/package.json` 中的正式版本。两个包在同一次推送中
发版时，Vue 流水线会等待对应的基础包出现在 npm。npmjs.org 发布成功后，流水线再尝试分发到
GitHub Packages。

首次发布需要由 npm 组织维护者创建 `@newlifex/cube-vue`。可以先打包一个依赖已发布基础包的
beta 版本，用 `npm stage publish ./dist/npm --access public --tag beta` 暂存并在 npm 上审批。
在包的 Settings 添加 Trusted Publisher，组织填 `NewLifeX`，仓库填 `NewLife.Cube`，工作流名填
`publish-npm-vue.yml`，允许 `npm publish`，然后在有效期内从 `master` 跑一次该工作流。
如果已有可发布此包的仓库 `NPM_TOKEN`，流水线会在 OIDC 发布失败时尝试用它发布。

宿主通过包导出导入 Vite 插件、Vue 组件和工具函数。将旧 Vite 配置中指向包目录的
`@newlifex/cube-vue` 路径别名移除，使包管理器按 `package.json` 的 `exports` 解析。
宿主入口继续加载 `@newlifex/cube-vue/core/global.css`，该入口包含预编译组件的样式。

Cube 构建时收集内置页面。宿主 Vite 插件按宿主目录发现自己的自定义页，同路径时宿主优先。
找不到自定义视图时，框架按菜单与页面元数据加载通用页面。
源码兼容包可用 `pnpm build:npm --source` 生成，发布目录为 `dist/npm-source`。
源码包的宿主继续提供 TypeScript 和 Sass，并用 Vite 的 `--configLoader runner` 加载插件。

## CI/CD 卡点

为保证 [前端可测试渐进式开发与测试规范](../standards/frontend-testable-development.md) 不被破坏，流水线加入强制卡点（工具尚未安装，首次落地需 `pnpm add -D husky lint-staged @vitest/coverage-v8`）。

1. **提交前检查（husky + lint-staged）**：`pre-commit` 运行 ESLint（`pnpm run lint:eslint` 作用于改动文件）与相关单元测试；不通过禁止提交。
2. **PR 准入检查**：CI 执行 `pnpm run check && pnpm run test:coverage`（类型检查 + 主题 token 检查 + ESLint + 覆盖率）。**硬性规则**：新增代码覆盖率低于 `vitest.config.unit.ts` 设定的门槛（statements 80 / branches 75 / functions 80 / lines 80），或导致整体覆盖率下降，PR 自动打回。**前置：`test:coverage` 脚本与 `@vitest/coverage-v8` 需先按上条（安装工具）落地；当前未装，本门禁暂不可用。**
3. **定期审查**：每个迭代结束，Tech Lead 审查覆盖率报告，识别薄弱模块并补充测试。

> 本地可等价运行 `pnpm run check`（类型检查 + 主题检查 + ESLint）预检，避免 PR 被打回。`pnpm run test:coverage` 需待上条「安装工具」落地后可用。

## 运行时配置

构建时读取 `configs/config.production.ts`。`cubeFront()` 插件会把该文件中的 `BUILD_*` 占位符注入 HTML，部署环境可写入 `window._CUBE_CONFIG_` 覆盖运行时配置。

运行时覆盖只用于公开配置，例如 API 基地址；不得把密钥、令牌或私有凭据打入前端资源。

## 微应用清单

发布前确认 `configs/microAppConfig.json` 只包含需要发布的应用，且每个应用包路径可解析并导出 `routes`。错误清单会导致微应用路由初始化失败，用户被转到 `/loading`。
