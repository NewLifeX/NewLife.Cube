# 数据保留

魔方内置 `DataRetentionService` 定时清理过期日志、通知记录、验证码记录和已失效用户令牌，并清理过期备份文件。服务随应用启动，无需额外注册。

## 执行方式

- 启动约 10 秒后先执行一次，此后按小时周期执行。
- 同一进程内不允许上一轮尚未结束时重入。
- 每轮只取一次当前时间，再为各类数据计算独立截止时间。
- 停止服务时在批次之间检查取消信号；已开始的单批删除允许完成提交。
- 各类清理独立执行、独立计数、独立捕获异常。某张表失败不影响其它类别。
- 数据清理和备份文件清理互不影响，可分别关闭。

## 保留配置

配置位于魔方设置中心“系统”分组，由 `CubeSetting` 提供，运行时通过 `DbConfigProvider` 保存到参数表（`Category=Cube`）。

| 配置项 | 类型 | 默认值 | 适用范围 |
|---|---:|---:|---|
| `DataRetention` | Int32 | 30 | 无用户关联的系统日志：普通 `AppLog` 系统/外部动作、`Log` 表中 `CreateUserId<=0` 的记录 |
| `OAuthLogRetention` | Int32 | 7 | 仅无用户关联的 `OAuthLog`（`UserId<=0` 且 `ConnectId<=0`） |
| `UserDataRetention` | Int32 | 365 | 用户关联的 `OAuthLog`、`AppLog`、`Log` 用户审计，`NotificationRecord`、`VerifyCodeRecord`，以及已失效的 `UserToken` |
| `FileRetention` | Int32 | 15 | 备份文件保留天数 |
| `FileRetentionSize` | Int32 | 1024 | 备份文件保留大小下限，单位 KB；小于该值的文件不删除 |

每个数据保留项 `<=0` 只关闭对应类别清理；`FileRetention<=0` 只关闭备份文件清理。`DataRetention` 保留旧的配置名和值，用于普通系统日志；OAuth 匿名外部记录不再跟随它，而由 `OAuthLogRetention` 单独控制。

## 按记录分类

不能按表名或 `CreateUser` 判断是否用户日志：三张日志表都同时存在外部噪声和用户记录，且 `AppLog` 的 `CreateUser` 会被 `UserFilter` 在写入时自动填充，匿名授权也会带非空创建者。

| 数据 | 系统/外部规则 | 用户规则 |
|---|---|---|
| `OAuthLog` | `UserId<=0` 且 `ConnectId<=0`，按 `OAuthLogRetention`（7 天） | `UserId>0` 或 `ConnectId>0`，按 `UserDataRetention`（365 天） |
| `AppLog` | `Action` 为空、`Authorize` 或 `ClientCredentials`，按 `DataRetention`（30 天） | 其余动作（`GetResult`、`GetToken`、`Password`、`RefreshToken` 及未知新动作），按 `UserDataRetention` |
| `Log`（XCode 审计日志） | `CreateUserId<=0`，按 `DataRetention` | `CreateUserId>0`，按 `UserDataRetention` |

- `GetResult` 会让授权记录从 `Authorize` 转为用户流程，`GetToken` 再更新动作；清理只处理窗口外的旧记录，因此不会删除正在进行的流程。
- 未知 `AppLog` 动作默认归用户数据，避免新增业务日志被提前清理。
- 旧授权记录即使被 `UserFilter` 自动填了 `CreateUser`，仍按 `Action=Authorize` 作为系统/外部记录清理，不再依赖 `CreateUser Is Null`。
- 按雪花 `Id` 的截止值定位旧记录，保留主键范围条件；已有的旧小整数编号都小于新的雪花截止值，同样可以清理。

## 通知记录与验证码

`NotificationRecord` 与 `VerifyCodeRecord` 位于日志库（`ConnName=Log`），默认与主业务库分离。它们和用户关联日志共用 `UserDataRetention`（默认 365 天），但必须先满足业务状态条件。

### NotificationRecord

只清理超过保留期且属于终态的记录：

- `Deleted=true`（已软删）；
- `Status=2`（成功，包含站内信）；
- `Status=4`（跳过）；
- `Status=3`（失败）且 `Attempts>=3`（已耗尽重试）。

以下记录无论多旧都不自动删除：

- `Status=0`（待发送）；
- `Status=1`（发送中）；
- `Status=3`（失败）且 `Attempts<3`（仍可重试）。

清理不会处理卡死的待发送/发送中记录；这类积压应由监控告警或人工处置。`Success` 包含站内信，所以超过保留期的未读站内信也会被清理。

### VerifyCodeRecord

只清理同时满足“超过 `UserDataRetention`”且已验证过期的记录：`ExpireTime` 为空或早于当前时间。仍有效的验证码无论配置多短都不删。短信/邮件验证码的实际校验使用缓存，数据库记录用于生命周期和审计，清理旧记录不影响验证码功能。

## 用户令牌

`OnlineService` 用独立定时器每 10 分钟停用有限有效期且已经到期的 `UserToken`，默认首次在启动约 10 秒后执行。这个定时器不复用在线会话清理，不受在线人数、在线统计开关或 `UserDataRetention` 影响；它只更新管理状态，过期校验仍由访问和刷新流程负责。

`DataRetentionService` 在 `UserDataRetention>0` 时，以“当前时间减保留天数”为截止点清理 `UserToken`：`Expire` 早于截止点的过期记录，或者 `Enable=false` 且 `UpdateTime` 早于截止点的已停用记录。仍有效的令牌、永不过期令牌，以及已停用但未超过保留期的记录都不删除。停用和删除后都会清除实体缓存和单对象缓存，让后续校验重新读取数据库。

## 限量与批处理

SQLite 的 `BuildDeleteSql` 使用 `rowid IN (SELECT rowid ... LIMIT n)` 实现真正的分批删除。此前 SQLite 方言没有重写该方法，`maximumRows` 被忽略，会退化为一条无上限 `DELETE`，大表清理时长时间占用写锁。

清理服务在 SQLite 修复之上限制每轮总工作量：

| 项目 | 值 |
|---|---:|
| 每批行数 | 1,000 |
| 批间暂停 | 100ms，复用 `XCodeSetting.BatchInterval` |
| 每个清理桶每轮上限 | 10,000 行 |
| 清理桶数量 | 9 个（三张日志表各系统/用户 + 通知 + 验证码 + 用户令牌） |
| 每轮总上限 | 最多 90,000 行 |

删除桶为：`OAuthLog.Anonymous`、`OAuthLog.User`、`AppLog.System`、`AppLog.User`、`Log.System`、`Log.User`、`NotificationRecord`、`VerifyCodeRecord`、`UserToken`。删不完的旧记录留给下一轮；每桶记录实际删除数、是否达到预算和异常。预算不足时不会一次删除整张表。

## 备份文件清理

`TrimFile()` 在 `FileRetention>0` 时递归扫描备份目录，删除早于保留期且不小于 `FileRetentionSize` KB 的文件。时间优先取文件名中的 `yyyyMMddHHmmss` 后缀，兼容 `.db`、`.zip`、`.db-journal`、`.db-shm` 等；解析不到时退回文件最后写入时间。文件删除失败只记日志，不阻断其它文件或数据清理。

## 与 VACUUM 的关系

日志和记录清理只删除逻辑数据，SQLite 会保留已释放的空闲页供后续写入复用，主库文件不会自动变小。`DataRetentionService` 不执行 `VACUUM`。需要回收磁盘空间时：

1. 先验证数据库备份和恢复能力；
2. 确认管理员有数据库压缩权限；
3. 预留至少约一个数据库大小的磁盘临时空间；
4. 在低峰或停写维护窗口执行 `VACUUM`，避免与外部写入争抢 SQLite 写锁。

“备份并压缩”只处理备份副本，不能代替对在线库的 `VACUUM`。
