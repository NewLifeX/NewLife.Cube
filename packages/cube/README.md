# @newlifex/cube

魔方（NewLife.Cube）前端公共逻辑，框架无关。各前端皮肤（Vue / React / Angular / Svelte）共用同一套实现，避免每个皮肤各写一份。

| 能力 | 内容 |
|------|------|
| API 调用层 | axios 封装、统一请求/响应拦截、401 跳转、Token 管理、密码 RSA 加密（Challenge-Response） |
| 字段映射 | 后端 `DataField` 元数据 → 抽象控件类型（全 ItemType 矩阵）、列宽、对齐方式 |
| 地区级联 | `AreaCascade` / `createAreaCascade`：`area`/`area1~4` 的多级下拉状态机与 `/Cube/AreaChilds`、`/Cube/AreaParents` 接口 |
| 时长换算 | `timeSpanUnitOfDescription` / `splitTimeSpan` / `joinTimeSpan`：`ItemType=TimeSpan` 的时:分:秒换算，皮肤与列表格式化共用 |
| 页面工具 | 权限码（`Auth`）、菜单查找、URL 变量替换、导出链接 |
| 认证逻辑 | 登录 / 登出 / 注册 / 激活 / 找回密码 / MFA，框架无关核心 + Pinia/Zustand 适配器 |
| 列表页编排 | 字段加载、分页查询、CRUD、导入导出、页签、工作台视图模型 |
| 多语言词表 | `@newlifex/cube/i18n`：11 语（zh-CN/zh-TW/en-US/es-ES/de-DE/ja-JP/fr-FR/pt-BR/ru-RU/ko-KR/ar-SA）词表、语言归一化与译文查询，各皮肤共用同一份键集合 |
| 类型定义 | `CubeApi` / `DataField` / `UserInfo` / `PageMeta` 等 |

## 安装

```bash
pnpm add @newlifex/cube
```

`pinia`、`vue`、`zustand` 都是**可选** peer 依赖，只有用到对应适配器入口时才需要安装。

## 使用

```ts
// 主入口：框架无关
import { createCubeApi, resolveWidgets, Auth, AuthLogic, PageLogic } from '@newlifex/cube';

const api = createCubeApi({ baseURL: '/', tokenStorage: localStorage });
```

```ts
// Vue 系（需要 pinia + vue）
import { createPiniaAuthStore, usePageLogic } from '@newlifex/cube/pinia';

export const useUserStore = createPiniaAuthStore(api);
```

```ts
// React 系（需要 zustand）
import { createZustandAuthStore, createPageStore } from '@newlifex/cube/zustand';

export const useUserStore = createZustandAuthStore(api);
```

```ts
// 多语言词表（无框架依赖）
import { messages, supportedLanguages, translate } from '@newlifex/cube/i18n';

const text = translate('en-US', '保存', 'Save');
```

## OpenAPI 类型

公共包提供从后端 OpenAPI 基线生成的类型出口：

```bash
pnpm generate:api-types
```

重新构建 UserCenter 后，运行根目录 `pnpm generate:api-types`。脚本会检查 `src/openapi/contracts/generated/`：

- 找到临时契约：刷新 `Cube*.json` 正式快照，再生成类型。
- 未找到临时契约：直接使用现有 `Cube*.json` 快照生成类型。

契约快照位于：

```text
packages/cube/src/openapi/contracts/
├── Cube.json
├── Cube_admin.json
└── Cube_cube.json
```

跨 Vue、React 或其他皮肤使用时：

```ts
import type { CubeTypes } from '@newlifex/cube/openapi';

type WidgetGroupOrderRequest =
  CubeTypes.components['schemas']['WidgetGroupOrderRequest'];
```

`@newlifex/cube/openapi` 只导出契约类型，不包含 HTTP 请求函数。各皮肤继续使用自己的 Axios 或公共请求实例发送请求。

三个契约基线也可按子入口单独引用，避免同时导入时命名冲突：

```ts
import type { components as CubeBaseComponents } from '@newlifex/cube/openapi/base';
import type { components as AdminComponents } from '@newlifex/cube/openapi/admin';
import type { components as CubeComponents } from '@newlifex/cube/openapi/cube';
```

组合使用时仍可通过统一入口按命名空间引用：

```ts
import type {
  CubeBaseTypes,
  AdminTypes,
  CubeTypes,
} from '@newlifex/cube/openapi';
```

## 入口

| 入口 | 用途 | 需要的 peer 依赖 |
|------|------|------------------|
| `@newlifex/cube` | 框架无关核心 | 无 |
| `@newlifex/cube/pinia` | Vue 皮肤适配器 | `pinia`、`vue` |
| `@newlifex/cube/zustand` | React 皮肤适配器 | `zustand` |
| `@newlifex/cube/i18n` | 11 语共享词表与语言归一化 | 无 |
| `@newlifex/cube/openapi` | 三份契约的命名空间入口 | 无 |
| `@newlifex/cube/openapi/base` | 基础契约子入口 | 无 |
| `@newlifex/cube/openapi/admin` | Admin 区域契约子入口 | 无 |
| `@newlifex/cube/openapi/cube` | Cube 区域契约子入口 | 无 |

## 许可

MIT
