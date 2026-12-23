# Cube Vue Lov 跨页选择 Demo

这是一个按 `@newlifex/cube-vue` 项目规范组织的可运行 Demo。项目使用框架 `initApp` 入口、`apps/demo` 应用目录和 `microAppConfig.json` 注册应用，页面使用真实的 `LovSelect`、`el-form` 与 CubeDemo 角色接口。

## 启动

```powershell
pnpm install
pnpm dev
```

页面地址为 `http://127.0.0.1:5190/Demo/LovCrossPage`。

Demo 通过 `VITE_API_URL` 直接请求后端，开发环境默认值为 `http://127.0.0.1:5050/api`。Vite 只负责提供 5190 页面，不配置 API 代理。连接其他后端时，将 `VITE_API_URL` 改为对应的完整接口地址，例如 `https://host.example.com/api`。

## 左侧菜单

`/Demo/LovCrossPage` 是纯前端页面，路由由 `apps/demo/src/routes.ts` 注册，不需要新增后端 Controller。前端路由存在并不等于左侧菜单自动出现。要在左侧菜单看到入口，需要给当前 CubeDemo 数据库的 `Menu` 表手动增加一条菜单数据，并把 `Url` 设置为 `/Demo/LovCrossPage`。

建议在现有业务菜单下新增叶子菜单，`ParentID` 使用目标父菜单的 ID，`Visible` 和 `Enable` 设为启用状态。示例字段如下，实际数据库字段以当前版本的 `Menu` 表结构为准：

```sql
INSERT INTO Menu (Name, DisplayName, ParentID, Url, Icon, Sort, Visible, Enable)
VALUES ('LovCrossPage', 'Lov 跨页选择 Demo', <父菜单ID>, '/Demo/LovCrossPage', 'fa-table', 900, 1, 1);
```

插入后重新登录或刷新菜单缓存，并确认当前用户角色拥有该菜单权限。没有菜单数据时，页面仍可直接访问 URL，但不会出现在左侧菜单中。

## 验证

1. 刷新页面，确认 10 个已选值立即显示角色名称。
2. 打开 Lov 表格，在第 1、2 页确认已选行均保持勾选。
3. 取消第 1 页的一项，再切换第 2 页，确认其他页选择仍然保留。
4. 点击确认，确认页面已选数量从 10 变为 9。

复制该目录到独立项目后，执行 `pnpm install` 即可使用已发布的 `@newlifex/cube-vue` 包。
