# scripts 脚本目录

本目录保存仓库级构建、打包、发布决策、守卫与测试编排脚本。入口应放在仓库根目录；需要单独构建前端包时，再进入对应的前端或包目录。

## 职责分层

| 层级 | 职责 | 典型脚本 |
| --- | --- | --- |
| 构建与打包 | 安装依赖、编译、测试、生成本地产物并校验产物 | `pack-nuget.mjs`、`pack-npm-cube.mjs`、`pack-npm-vue.mjs` |
| 发布决策 | 计算版本、查重、选择稳定版或 beta、等待上游包可用 | `cube-vue-npm-release.mjs`、`set-beta-version.mjs`、`npm-release-guard.mjs` |
| 发布执行 | 调用注册表或平台的 push/publish 命令；管理令牌、OIDC 和渠道回退 | GitHub Actions 工作流，不放在本目录脚本中 |
| 仓库守卫 | 检查 OpenAPI、i18n、布局、主题或依赖版本 | `check-openapi.sh`、各 i18n 脚本、`update-newlife-packages.ps1` |
| 测试编排 | 发布应用、启动测试、收集报告和超时控制 | `e2e-api.cs`、`e2e-mvc.cs`、`i18n-audit.cs` |

这里刻意区分“产物生成”和“发布执行”。打包脚本只产出包或报错，不负责写入 npm/NuGet 注册表；发布凭据、Trusted Publisher、OIDC 和 GitHub Packages 推送仍由工作流持有。

## 构建与打包脚本

| 脚本 | 作用和用途 | 常用用法 | 使用者 |
| --- | --- | --- | --- |
| [`pack-nuget.mjs`](./pack-nuget.mjs) | NuGet 主链入口：安装前端依赖、构建公共包与 Vue 前端、构建后端解决方案、打包四个 NuGet 包并校验 nupkg/snupkg。 | `node scripts/pack-nuget.mjs`；`node scripts/pack-nuget.mjs --channel beta --out out`；仓库入口 `pnpm pack:nuget` | [publish.yml](../.github/workflows/publish.yml)、[publish-beta.yml](../.github/workflows/publish-beta.yml)、本地维护者 |
| [`pack-npm-cube.mjs`](./pack-npm-cube.mjs) | 构建、测试 `@newlifex/cube`，可选生成 tgz；本地根入口默认传 `--beta`，beta manifest 会在脚本结束后还原。 | `node scripts/pack-npm-cube.mjs`；`pnpm pack:npm:cube`；稳定版可直接 `node scripts/pack-npm-cube.mjs --out out/npm-cube` | [publish-npm.yml](../.github/workflows/publish-npm.yml)、本地维护者 |
| [`pack-npm-vue.mjs`](./pack-npm-vue.mjs) | 构建、测试 Vue npm 包并生成 `NewLife.Cube.Vue/web/dist/npm`；本地根入口默认生成 beta 版本，不修改原 manifest；可传稳定版或精确版本覆盖。 | `node scripts/pack-npm-vue.mjs --channel beta`；`pnpm pack:npm:vue`；可传 `--version` 和 `--cube-version` | [publish-npm-vue.yml](../.github/workflows/publish-npm-vue.yml)、本地维护者 |

根目录的三个 `pnpm pack:*` 命令是这三个脚本的本地入口；本地入口统一默认 beta：

```powershell
pnpm pack:nuget
pnpm pack:npm:cube
pnpm pack:npm:vue
```

其中本地 npm 两个入口默认生成 beta：

- `pnpm pack:npm:cube` 会修改公共包 manifest 后打包，脚本结束时还原。
- `pnpm pack:npm:vue --channel` 通过环境变量覆盖产物版本，不修改原 manifest。

CI 应传 `--skip-install` 或恢复对应的独立 Install 步骤；不要让脚本同时负责凭据和注册表推送。

## npm 发布决策脚本

| 脚本 | 作用和用途 | 常用用法 | 使用者 |
| --- | --- | --- | --- |
| [`cube-vue-npm-release.mjs`](./cube-vue-npm-release.mjs) | Vue 包发版前规划：计算 beta/latest 版本、查重、校验基础包版本、等待基础包发布；在 GitHub Actions 输出 `skip`、`version`、`cube-version`。无 `GITHUB_OUTPUT` 时改为标准输出，便于本地诊断。 | `node scripts/cube-vue-npm-release.mjs beta`；`node scripts/cube-vue-npm-release.mjs latest` | [publish-npm-vue.yml](../.github/workflows/publish-npm-vue.yml) |
| [`set-beta-version.mjs`](./set-beta-version.mjs) | 扫描 `packages/*`，只修改带 `@newlifex/` 且非 private 的公共包，追加 `-beta.YYYYMMDDHHMMSS`。这是版本修改脚本，不负责构建或发布。 | `node scripts/set-beta-version.mjs` | [publish-npm.yml](../.github/workflows/publish-npm.yml)、`pack-npm-cube.mjs --beta` |
| [`npm-release-guard.mjs`](./npm-release-guard.mjs) | 比较仓库 manifest 与 npm `latest`，防止旧提交标签降级 dist-tag；输出 `skip=true|false`。 | `node scripts/npm-release-guard.mjs <npm-latest> [manifest]` | [publish-npm.yml](../.github/workflows/publish-npm.yml)、[publish-npm-vue.yml](../.github/workflows/publish-npm-vue.yml)、`cube-vue-npm-release.mjs` |

## 仓库守卫与维护脚本

| 脚本 | 作用和用途 | 常用用法 | 使用者 |
| --- | --- | --- | --- |
| [`vue-i18n-scan.mjs`](./vue-i18n-scan.mjs) | 统计 Vue 源码中的硬编码中文，并支持允许清单和门禁阈值。 | `node scripts/vue-i18n-scan.mjs --detail`；`node scripts/vue-i18n-scan.mjs --max=0` | 本地维护者、[test.yml](../.github/workflows/test.yml) |
| [`i18n-key-coverage.mjs`](./i18n-key-coverage.mjs) | 检查 Vue 调用的静态 i18n 键是否存在于共享词表的 11 套语言中。 | `node scripts/i18n-key-coverage.mjs --detail`；`node scripts/i18n-key-coverage.mjs --strict` | 本地维护者、CI i18n 门禁 |
| [`i18n-key-coverage.selftest.mjs`](./i18n-key-coverage.selftest.mjs) | 注入不存在的探针键，验证键覆盖脚本不会因为漏扫描而误报“全部通过”。 | `node scripts/i18n-key-coverage.selftest.mjs` | 键覆盖脚本维护者 |
| [`check-layout.mjs`](./check-layout.mjs) | 按 layout ID 检查布局目录、入口组件、注册逻辑和词表对应关系。 | `pnpm check:layout -- <layout-id>`；`node scripts/check-layout.mjs <layout-id>` | 前端布局开发者、本地门禁 |
| [`check-openapi.sh`](./check-openapi.sh) | 比对 OpenAPI 基线与生成结果中的 `(path, method)`；可先构建或刷新基线。 | `bash scripts/check-openapi.sh --build`；`bash scripts/check-openapi.sh --update-baseline` | [test.yml](../.github/workflows/test.yml)、[install-hooks.sh](./install-hooks.sh)、本地提交守卫 |
| [`install-hooks.sh`](./install-hooks.sh) | 为当前克隆启用本地 OpenAPI pre-commit hook；控制器被暂存时触发后端构建和契约检查。 | `bash scripts/install-hooks.sh` | 使用本地 git 提交的维护者 |
| [`update-newlife-packages.ps1`](./update-newlife-packages.ps1) | 查询并更新仓库内 NewLife.* 包引用，也可只检查或限定单个包。 | `pwsh -File scripts/update-newlife-packages.ps1`；加 `-Check` 或 `-Package NewLife.Core` | .NET依赖维护者、可接入 CI |

## 测试编排脚本

| 脚本 | 作用和用途 | 常用用法 | 使用者 |
| --- | --- | --- | --- |
| [`e2e-api.cs`](./e2e-api.cs) | 发布 UserCenter、启动 WebAPI E2E 测试、收集 TRX/HTML 报告并输出摘要。 | `dotnet run scripts/e2e-api.cs -- --filter Category=Crud --timeout 20` | WebAPI 开发者、E2E维护者 |
| [`e2e-mvc.cs`](./e2e-mvc.cs) | 发布 CubeSSO、启动 MVC E2E 测试，支持无外部 OAuth 模式、筛选和超时。 | `dotnet run scripts/e2e-mvc.cs -- --no-external --filter Category=Auth --timeout 45` | MVC开发者、E2E维护者 |
| [`i18n-audit.cs`](./i18n-audit.cs) | 启动浏览器抓取多个页面，审计切换语言后残留的中日韩界面文本并生成 Markdown/JSON 报告。 | `dotnet run scripts/i18n-audit.cs -- --base http://localhost:8095 --lang en-US --out .tmp/i18n-audit` | 前端 i18n 人工审计、发布前体检 |

## 防止功能重复

- 不要在三个 `pack-*` 脚本之外再写一份 `dotnet pack`、`pnpm build` 或 `npm pack` 组合。
- 不要把 NuGet/npm 的注册表推送放进打包脚本；推送仍由工作流负责。
- [`cube-vue-npm-release.mjs`](./cube-vue-npm-release.mjs) 负责“能否发布”，[publish-npm-vue.yml](../.github/workflows/publish-npm-vue.yml) 负责“发布到哪里”。
- [`set-beta-version.mjs`](./set-beta-version.mjs) 负责修改 manifest，[`npm-release-guard.mjs`](./npm-release-guard.mjs) 负责比较版本；不要合并成只执行一次但职责模糊的脚本。
- Vue 包的低层构建脚本位于 `NewLife.Cube.Vue/web/scripts/build-npm.mjs`；根目录脚本只负责调用和产物校验，不重复实现其打包逻辑。
- i18n 有三个互补入口：`vue-i18n-scan` 看硬编码进度，`i18n-key-coverage` 看词表键完整性，`i18n-audit` 看运行时页面残留；不要用其中一个替代另外两个。
