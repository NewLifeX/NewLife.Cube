using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace E2EMvcTest.Fixtures;

/// <summary>SQLite 数据库查询辅助类，用于测试后验证数据库状态</summary>
public static class DatabaseHelper
{
    #region 连接字符串

    /// <summary>Membership 数据库连接字符串</summary>
    private static String MembershipConnStr =>
        $"Data Source={System.IO.Path.Combine(AppFixture.DataDir, "Membership.db")};Mode=ReadOnly";

    /// <summary>Log 数据库连接字符串</summary>
    private static String LogConnStr =>
        $"Data Source={System.IO.Path.Combine(AppFixture.DataDir, "Log.db")};Mode=ReadOnly";

    /// <summary>确认内置 admin 账号可用。注册首个用户会抢占管理员并禁用 admin，测试间需要复位</summary>
    /// <returns>受影响行数</returns>
    public static Int32 EnsureAdminEnabled()
    {
        const String sql = "UPDATE User SET Enable = 1 WHERE Name = 'admin'; SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql);
    }

    /// <summary>统计 Role 表中角色名精确匹配的行数</summary>
    /// <param name="name">角色名</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountRolesByName(String name)
    {
        const String sql = "SELECT COUNT(*) FROM Role WHERE Name = @name";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", name));
    }

    /// <summary>按角色名获取角色编号</summary>
    /// <param name="name">角色名</param>
    /// <returns>角色编号，不存在时返回 0</returns>
    public static Int32 GetRoleIdByName(String name)
    {
        const String sql = "SELECT IFNULL(Id, 0) FROM Role WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", name));
    }

    /// <summary>按角色名删除角色（测试清理）</summary>
    /// <param name="name">角色名</param>
    /// <returns>受影响行数</returns>
    public static Int32 DeleteRoleByName(String name)
    {
        const String sql = "DELETE FROM Role WHERE Name = @name; SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@name", name));
    }

    /// <summary>把内置 admin 恢复为默认密码（MD5("admin")）并启用</summary>
    /// <returns>受影响行数</returns>
    public static Int32 RestoreAdminPassword()
    {
        const String sql = "UPDATE User SET Password = '21232F297A57A5A743894A0E4A801FC3', Enable = 1 WHERE Name = 'admin'; SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql);
    }

    #endregion

    #region User 表查询

    /// <summary>统计 User 表中用户名精确匹配的行数</summary>
    /// <param name="username">用户名</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountUsersByName(String username)
    {
        const String sql = "SELECT COUNT(*) FROM User WHERE Name = @name";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", username));
    }

    /// <summary>获取 User 表总行数</summary>
    /// <returns>用户总数</returns>
    public static Int32 CountAllUsers()
    {
        const String sql = "SELECT COUNT(*) FROM User";
        return ExecuteScalar<Int32>(MembershipConnStr, sql);
    }

    /// <summary>获取指定用户名的指定字段值</summary>
    /// <param name="username">用户名</param>
    /// <param name="field">字段名（须为 User 表已知字段）</param>
    /// <returns>字段值，不存在时返回 null</returns>
    public static String? GetUserField(String username, String field)
    {
        // 字段名不能参数化，使用白名单校验防止注入
        var allowedFields = new HashSet<String>(StringComparer.OrdinalIgnoreCase)
        {
            "Id", "Name", "DisplayName", "Mail", "Mobile", "Code", "Password", "Remark",
            "Logins", "LastLogin", "CreateTime", "UpdateTime", "Enable",
        };

        if (!allowedFields.Contains(field))
            throw new ArgumentException($"不允许查询字段: {field}", nameof(field));

        var sql = $"SELECT {field} FROM User WHERE Name = @name LIMIT 1";
        return ExecuteScalar<String?>(MembershipConnStr, sql, ("@name", username));
    }

    /// <summary>获取指定用户的登录次数</summary>
    /// <param name="username">用户名</param>
    /// <returns>Logins 字段值</returns>
    public static Int32 GetUserLogins(String username)
    {
        const String sql = "SELECT IFNULL(Logins, 0) FROM User WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", username));
    }

    /// <summary>获取指定用户最后登录时间字符串</summary>
    /// <param name="username">用户名</param>
    /// <returns>LastLogin 字段值（ISO 字符串），用户不存在时返回 null</returns>
    public static String? GetUserLastLogin(String username)
    {
        const String sql = "SELECT LastLogin FROM User WHERE Name = @name LIMIT 1";
        return ExecuteScalar<String?>(MembershipConnStr, sql, ("@name", username));
    }

    #endregion

    #region UserConnect 表查询

    /// <summary>统计指定用户和提供商的 UserConnect 绑定记录数</summary>
    /// <param name="userId">用户 Id（0 表示不限）</param>
    /// <param name="provider">OAuth 提供商名称，如"NewLife"</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountUserConnect(Int32 userId, String provider)
    {
        if (userId > 0)
        {
            const String sql = "SELECT COUNT(*) FROM UserConnect WHERE UserId = @uid AND Provider = @p";
            return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@uid", userId), ("@p", provider));
        }
        else
        {
            const String sql = "SELECT COUNT(*) FROM UserConnect WHERE Provider = @p";
            return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@p", provider));
        }
    }

    /// <summary>写入一条用户链接（指定归属用户），返回记录 Id</summary>
    /// <param name="provider">提供商（用唯一值便于断言）</param>
    /// <param name="openid">身份标识</param>
    /// <param name="userId">归属用户 Id</param>
    /// <returns>记录 Id</returns>
    public static Int32 SeedUserConnect(String provider, String openid, Int32 userId)
    {
        const String sql = """
            INSERT INTO UserConnect (Provider, UserId, OpenId, Enable, CreateUserId, CreateIP, CreateTime, UpdateUserId, UpdateIP, UpdateTime)
            VALUES (@p, @uid, @openid, 1, @uid, '::1', @now, @uid, '::1', @now)
            RETURNING Id;
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql,
            ("@p", provider), ("@openid", openid), ("@uid", userId), ("@now", now));
    }

    /// <summary>写入一条用户令牌，返回记录编号</summary>
    /// <param name="token">令牌值</param>
    /// <param name="userId">归属用户编号</param>
    /// <param name="url">地址</param>
    /// <param name="tokenType">令牌类型</param>
    /// <param name="expire">过期时间</param>
    /// <returns>记录编号</returns>
    public static Int32 SeedUserToken(String token, Int32 userId, String url, Int32 tokenType, DateTime expire)
    {
        const String sql = """
            INSERT INTO UserToken (Token, Url, UserId, TokenType, Expire, Enable, Times, CreateUserId, CreateTime, UpdateUserId, UpdateTime)
            VALUES (@token, @url, @uid, @type, @expire, 1, 0, @uid, @now, @uid, @now);
            SELECT last_insert_rowid();
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql,
            ("@token", token), ("@url", url), ("@uid", userId), ("@type", tokenType),
            ("@expire", expire.ToString("yyyy-MM-dd HH:mm:ss")), ("@now", now));
    }

    /// <summary>删除指定用户令牌（测试清理）</summary>
    /// <param name="token">令牌值</param>
    /// <returns>受影响行数</returns>
    public static Int32 DeleteUserToken(String token)
    {
        const String sql = "DELETE FROM UserToken WHERE Token = @token; SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@token", token));
    }

    #endregion

    #region OAuthLog 表查询

    /// <summary>统计 OAuthLog 表中指定提供商在最近 N 分钟内的日志行数</summary>
    /// <param name="provider">提供商名称</param>
    /// <param name="withinMinutes">最近几分钟内，0 表示不限时间</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountOAuthLog(String provider, Int32 withinMinutes = 10)
    {
        if (withinMinutes > 0)
        {
            var since = DateTime.UtcNow.AddMinutes(-withinMinutes).ToString("yyyy-MM-dd HH:mm:ss");
            const String sql = "SELECT COUNT(*) FROM OAuthLog WHERE Provider = @p AND CreateTime >= @since";
            return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@p", provider), ("@since", since));
        }
        else
        {
            const String sql = "SELECT COUNT(*) FROM OAuthLog WHERE Provider = @p";
            return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@p", provider));
        }
    }

    #endregion

    #region Tenant / TenantUser 表查询

    /// <summary>按名称获取用户 Id（User 表主键为 Id）</summary>
    /// <param name="username">用户名</param>
    /// <returns>用户 Id，不存在返回 0</returns>
    public static Int32 GetUserIdByName(String username)
    {
        const String sql = "SELECT Id FROM User WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", username));
    }

    /// <summary>按用户名查询角色编号</summary>
    /// <param name="username">用户名</param>
    /// <returns>角色 Id，不存在返回 0</returns>
    public static Int32 GetUserRoleId(String username)
    {
        const String sql = "SELECT RoleId FROM User WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", username));
    }

    /// <summary>删除指定名称的 OAuthConfig（测试清理）</summary>
    /// <param name="name">OAuth 提供者名称</param>
    public static void DeleteOAuthConfig(String name)
    {
        const String sql = "DELETE FROM OAuthConfig WHERE Name = @name";
        ExecuteScalarWrite<Int32>(CubeWriteConnStr, sql, ("@name", name));
    }

    /// <summary>写入一条已软删除的 OAuthConfig 记录，用于验证列表“恢复”不会误触物理删除</summary>
    /// <param name="name">提供者名称，同时写入 Server 以便用 Q 搜索命中</param>
    /// <returns>记录 Id</returns>
    public static Int32 SeedDeletedOAuthConfig(String name)
    {
        const String sql = """
            INSERT INTO OAuthConfig (TenantId, Name, Server, GrantType, Enable, Debug, Visible, AutoRegister, Sort, FetchAvatar, IsDeleted, CreateUserId, UpdateUserId)
            VALUES (0, @name, @name, 0, 1, 0, 1, 0, 9999, 0, 1, 0, 0)
            RETURNING Id;
            """;
        return ExecuteScalarWrite<Int32>(CubeWriteConnStr, sql, ("@name", name));
    }

    /// <summary>读取 OAuthConfig 的软删除标记；记录不存在时返回 -1</summary>
    /// <param name="name">提供者名称</param>
    /// <returns>1 表示已软删除、0 表示有效、-1 表示记录不存在</returns>
    public static Int32 GetOAuthConfigIsDeleted(String name)
    {
        const String sql = "SELECT IsDeleted FROM OAuthConfig WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32?>(CubeWriteConnStr, sql, ("@name", name)) ?? -1;
    }

    /// <summary>删除指定租户（测试清理）</summary>
    /// <param name="id">租户 Id</param>
    public static void DeleteTenant(Int32 id)
    {
        const String sql = "DELETE FROM Tenant WHERE Id = @id";
        ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@id", id));
    }

    /// <summary>插入一条唯一名称的启用状态字典参数（测试数据）</summary>
    /// <param name="name">参数名称</param>
    /// <returns>受影响行数</returns>
    public static Int32 SeedParameter(String name)
    {
        // Parameter 是 Membership 实体：站点的 Cube/Log 连接都 MapTo=Membership，
        // 写进 Cube.db 的话站点根本读不到（表现为 no such table: Parameter）
        const String sql = "INSERT INTO Parameter (Name, Value, Kind, Category, UserId, Enable, CreateTime, UpdateTime) " +
                           "VALUES (@name, '1', 0, 'E2E', 0, 1, datetime('now','localtime'), datetime('now','localtime')); SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@name", name));
    }

    /// <summary>按名称删除字典参数（测试清理）</summary>
    /// <param name="name">参数名称</param>
    /// <returns>受影响行数</returns>
    public static Int32 DeleteParameterByName(String name)
    {
        // 不能带 "SELECT changes()"：SqliteCommand 只执行第一条语句，清理实际没执行
        const String sql = "DELETE FROM Parameter WHERE Name = @name";
        return ExecuteUpdate(MembershipWriteConnStr, sql, ("@name", name));
    }

    /// <summary>临时修改指定 URL 菜单的“新窗口打开”标记（测试后恢复）</summary>
    /// <param name="url">菜单地址，如 /Admin/User</param>
    /// <param name="newWindow">是否在新窗口打开</param>
    /// <returns>受影响行数</returns>
    public static Int32 SetMenuNewWindow(String url, Boolean newWindow)
    {
        const String sql = "UPDATE Menu SET NewWindow = @v WHERE Url = @url; SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@url", url), ("@v", newWindow ? 1 : 0));
    }

    /// <summary>查询角色权限字符串</summary>
    /// <param name="roleId">角色 Id</param>
    /// <returns>Permission 字段值，不存在返回 null</returns>
    public static String? GetRolePermission(Int32 roleId)
    {
        const String sql = "SELECT Permission FROM Role WHERE Id = @id LIMIT 1";
        return ExecuteScalar<String?>(MembershipConnStr, sql, ("@id", roleId));
    }

    /// <summary>按名称获取租户 Id</summary>
    /// <param name="tenantName">租户名称</param>
    /// <returns>租户 Id，不存在返回 0</returns>
    public static Int32 GetTenantIdByName(String tenantName)
    {
        var connStr = TenantWriteConnStr;
        if (connStr == null) return 0;

        const String sql = "SELECT Id FROM Tenant WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(connStr, sql, ("@name", tenantName));
    }

    /// <summary>统计指定租户与用户的绑定关系行数</summary>
    /// <param name="tenantId">租户 Id</param>
    /// <param name="userId">用户 Id</param>
    /// <returns>绑定行数（0 表示未绑定）</returns>
    public static Int32 CountTenantUser(Int32 tenantId, Int32 userId)
    {
        const String sql = "SELECT COUNT(*) FROM TenantUser WHERE TenantId = @tid AND UserId = @uid";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@tid", tenantId), ("@uid", userId));
    }

    /// <summary>统计指定租户的成员总数</summary>
    /// <param name="tenantId">租户 Id</param>
    /// <returns>成员总数</returns>
    public static Int32 CountTenantUsers(Int32 tenantId)
    {
        const String sql = "SELECT COUNT(*) FROM TenantUser WHERE TenantId = @tid";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@tid", tenantId));
    }

    #endregion

    #region 皮肤与主题（运行时配置）

    /// <summary>设置 Cube 参数字典中的皮肤/主题。值为空表示恢复默认（回退 ACE）</summary>
    /// <remarks>
    /// CubeSetting 由数据库参数字典提供，进程内静态缓存；改库后需要重启应用才生效，
    /// 见 <see cref="AppFixture.RestartServerAsync"/>。
    /// </remarks>
    /// <param name="skin">外壳皮肤，如 Tabler、layui；空字符串表示默认</param>
    /// <param name="theme">内容主题，空表示跟随皮肤</param>
    /// <returns>写入的参数字典条目数</returns>
    public static Int32 SetSkin(String skin, String theme = "")
    {
        var n = UpsertCubeParameter("Skin", skin);
        n += UpsertCubeParameter("Theme", theme);
        return n;
    }

    /// <summary>设置 Cube 参数字典中的语言切换入口开关</summary>
    /// <remarks>
    /// CubeSetting 由数据库参数字典提供，进程内静态缓存；改库后需要重启应用才生效，
    /// 见 <see cref="AppFixture.RestartServerAsync"/>。
    /// </remarks>
    /// <param name="enabled">是否在界面显示语言切换入口</param>
    /// <returns>写入的参数字典条目数</returns>
    public static Int32 SetLanguageSwitch(Boolean enabled) => UpsertCubeParameter("EnableLanguageSwitch", enabled ? "true" : "false");

    /// <summary>设置多租户开关与登录页租户提示/切换开关</summary>
    /// <remarks>
    /// CubeSetting 由数据库参数字典提供，进程内静态缓存；改库后需要重启应用才生效，
    /// 见 <see cref="AppFixture.RestartServerAsync"/>。
    /// 只改数据库不重启会读到旧值（进程内有缓存），只改配置文件也不够：站点启动时虽会用文件值覆盖参数，
    /// 但它们要等下一次配置刷新（默认 60 秒）才反映到 CubeSetting，登录页在刷新前仍是旧开关。
    /// </remarks>
    /// <param name="enabled">是否开启多租户</param>
    /// <param name="loginSwitch">是否在登录页显示提示并提供切换（为空时保持原值）</param>
    /// <returns>写入的参数字典条目数</returns>
    public static Int32 SetTenantUi(Boolean enabled, Boolean? loginSwitch = null)
    {
        var n = UpsertCubeParameter("EnableTenant", enabled ? "true" : "false");
        if (loginSwitch != null)
        {
            n += UpsertCubeParameter("LoginShowTenant", loginSwitch.Value ? "true" : "false");
            n += UpsertCubeParameter("LoginTenantSwitch", loginSwitch.Value ? "true" : "false");
        }

        // 只改参数字典。站点进程把 CubeSetting 缓存在内存里，改库后需要重启站点；
        // 重启前还必须同步配置文件缓存，否则会被文件里的旧值覆盖回默认值（见 SyncTenantSettingFile）
        return n;
    }

    /// <summary>删除站点的配置缓存文件，让下次启动完全以数据库参数为准</summary>
    /// <remarks>
    /// DbConfigProvider.LoadAll 的顺序是：Init 时先读缓存文件进 Root，随后 GetAll() 以数据库为准重建 Root
    /// 并把结果写回文件。也就是说参数表才是权威来源，缓存文件只是加速与兜底；
    /// 缓存里若残留旧值又恰好让 Init 提前满足了「配置已就绪」，重启后就会读到旧开关。
    /// </remarks>
    /// <param name="appDir">站点发布目录</param>
    /// <returns>删除的文件数</returns>
    public static Int32 ClearSettingCache(String appDir)
    {
        var dir = System.IO.Path.Combine(appDir, "Data");
        if (!System.IO.Directory.Exists(dir)) return 0;

        var n = 0;
        foreach (var file in System.IO.Directory.GetFiles(dir, "dbConfig_*.json"))
        {
            try { System.IO.File.Delete(file); n++; } catch { }
        }
        return n;
    }

    /// <summary>读取参数表里的多租户开关，用于断言数据库侧真实状态</summary>
    /// <returns>参数值，缺失时返回 null</returns>
    public static String? GetTenantSwitch() => GetCubeParameter("EnableTenant");

    /// <summary>把租户开关同步进站点配置文件缓存，模拟管理员在后台保存设置</summary>
    /// <param name="fixture">测试夹具，用于改动文件前停止站点</param>
    /// <param name="enableTenant">是否启用多租户</param>
    /// <param name="loginUi">是否在登录页显示租户并提供切换</param>
    /// <returns>同步的参数个数</returns>
    public static Int32 SyncTenantSettingFile(AppFixture fixture, Boolean enableTenant, Boolean loginUi) => SyncSettingFile(fixture, AppFixture.AppDir, "Cube", new (String, Boolean)[]
    {
        ("EnableTenant", enableTenant),
        ("LoginShowTenant", loginUi),
        ("LoginTenantSwitch", loginUi),
    });

    /// <summary>把指定布尔项同步进站点配置文件缓存，模拟管理员在后台保存设置</summary>
    /// <remarks>
    /// Config&lt;T&gt; 的配置文件缓存（app/Data/dbConfig_{Category}.json）优先于数据库值：站点启动时若文件已存在，
    /// 就用文件值覆盖数据库参数。只改数据库不动文件时，重启会被文件里的旧值覆盖回默认值，
    /// 表现为"改库后设置不生效"。E2E 必须同时改文件，才能复现真实的管理员保存操作。
    /// </remarks>
    /// <param name="fixture">测试夹具，用于改动文件前停止站点；为空时不停站</param>
    /// <param name="appDir">站点发布目录</param>
    /// <param name="category">配置分类（Cube/XCode/Core）</param>
    /// <param name="items">要写入的布尔项</param>
    /// <returns>同步的参数个数</returns>
    public static Int32 SyncSettingFile(AppFixture fixture, String appDir, String category, (String Name, Boolean Value)[] items)
    {
        var file = System.IO.Path.Combine(appDir, "Data", $"dbConfig_{category}.json");
        if (!System.IO.File.Exists(file)) return 0;

        // 站点启动时若缓存文件已存在，就用文件值覆盖数据库参数；因此先停掉站点再改文件，
        // 避免运行中的进程按旧缓存再次写回文件（表现为“刚写的开关被改回去”）
        fixture?.StopServerAsync().GetAwaiter().GetResult();

        var text = System.IO.File.ReadAllText(file);

        var n = 0;
        foreach (var (name, value) in items)
        {
            // JSON 里是 "Name": "true" 形式。用 JSON 反序列化再序列化会丢未知字段，
            // 因此按行定位键名精确替换，避免正则转义把 \s 写成字面量而匹配不到
            var key = "\"" + name + "\"";
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (!lines[i].Contains(key)) continue;

                var colon = lines[i].IndexOf(':');
                if (colon < 0) continue;

                lines[i] = lines[i].Substring(0, colon) + ": \"" + (value ? "true" : "false") + "\"" + (lines[i].TrimEnd().EndsWith(",") ? "," : "");
                n++;
                break;
            }
            text = String.Join("\n", lines);
        }

        System.IO.File.WriteAllText(file, text, new System.Text.UTF8Encoding(false));
        return n;
    }

    /// <summary>设置 Cube 参数字典中的表格分隔样式与行高密度</summary>
    /// <remarks>
    /// 值为空或非法时由各皮肤 _Layout 规范化为标准档 + 紧凑密度。
    /// 改库后需要重启应用才生效，见 <see cref="AppFixture.RestartServerAsync"/>。
    /// </remarks>
    /// <param name="tableStyle">表格分隔样式：Light / Standard / Grid</param>
    /// <param name="tableDensity">行高密度：Compact / Normal</param>
    /// <returns>写入的参数字典条目数</returns>
    public static Int32 SetTableStyle(String tableStyle, String tableDensity)
    {
        var n = UpsertCubeParameter("TableStyle", tableStyle);
        n += UpsertCubeParameter("TableDensity", tableDensity);
        return n;
    }

    /// <summary>恢复 Cube 参数字典中的表格分隔样式与行高密度为默认值（标准档 + 紧凑密度）</summary>
    /// <remarks>值为空时各皮肤 _Layout 规范化为默认档；改库后需要重启应用才生效</remarks>
    /// <returns>清空的参数字典条目数（不存在时为 0）</returns>
    public static Int32 ResetTableStyle()
    {
        const String sql = "DELETE FROM Parameter WHERE Category = 'Cube' AND Name IN ('TableStyle', 'TableDensity'); SELECT changes();";
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql);
    }

    /// <summary>读取 Cube 参数字典中的某个参数值</summary>
    /// <param name="name">参数名</param>
    /// <returns>参数值，不存在返回 null</returns>
    public static String? GetCubeParameter(String name)
    {
        const String sql = "SELECT Value FROM Parameter WHERE Category = 'Cube' AND Name = @name LIMIT 1";
        return ExecuteScalar<String>(MembershipConnStr, sql, ("@name", name));
    }

    /// <summary>按名称取参数字典的编号（用于直接打开编辑页）</summary>
    /// <param name="name">参数名</param>
    /// <returns>参数编号；不存在返回 0</returns>
    public static Int32 GetParameterId(String name)
    {
        const String sql = "SELECT Id FROM Parameter WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", name));
    }

    /// <summary>写入或更新一条 Cube 分类的参数字典</summary>
    /// <param name="name">参数名</param>
    /// <param name="value">参数值</param>
    /// <returns>受影响行数</returns>
    private static Int32 UpsertCubeParameter(String name, String value)
    {
        // 不能用 "UPDATE ...; SELECT changes()" 的批量写法：SqliteCommand 只执行第一条语句，
        // ExecuteScalar 拿到的是更新语句的空结果（0），调用方会误判为「没有该参数」再插入一条重复记录。
        var n = ExecuteUpdate(MembershipWriteConnStr, "UPDATE Parameter SET Value = @value WHERE Category = 'Cube' AND Name = @name", ("@name", name), ("@value", value));
        if (n > 0) return n;

        // 显式列出插入列，避免不同版本建表列顺序/默认值差异导致错位
        const String insert = "INSERT INTO Parameter (UserId, Category, Name, Value, LongValue, Kind, Enable, Ex1, Ex2, Ex3, CreateUserId, CreateTime, UpdateUserId, UpdateTime) " +
            "VALUES (0, 'Cube', @name, @value, 0, 0, 1, 0, 0, 0, 0, @now, 0, @now)";
        return ExecuteUpdate(MembershipWriteConnStr, insert, ("@name", name), ("@value", value), ("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")));
    }

    /// <summary>执行一条写入语句并返回受影响行数</summary>
    /// <param name="connStr">连接字符串</param>
    /// <param name="sql">写入语句（单条）</param>
    /// <param name="parameters">参数</param>
    /// <returns>受影响行数</returns>
    private static Int32 ExecuteUpdate(String connStr, String sql, params (String Name, Object? Value)[] parameters)
    {
        using var conn = new SqliteConnection(connStr);
        conn.Open();

        using (var pragma = conn.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 10000;";
            pragma.ExecuteNonQuery();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

        return cmd.ExecuteNonQuery();
    }

    #endregion

    #region 种子写入（跨 Area 链接测试）


    /// <summary>Membership 数据库写连接字符串（Tenant 等表）</summary>
    private static String MembershipWriteConnStr =>
        $"Data Source={System.IO.Path.Combine(AppFixture.DataDir, "Membership.db")}";

    /// <summary>按 XCode 模型建 Tenant 表</summary>
    /// <remarks>
    /// 站点启动时的批量建表只覆盖已注册的实体，多租户关闭时 Tenant 不在其中，直到首次访问租户页才会建表。
    /// 用例需要在登录页之前就把租户准备好，因此这里直接按模型生成建表语句。
    /// </remarks>
    private static void CreateTenantTable()
    {
        // 不能复用 DAL.Create("Membership")：测试进程没有配置连接字符串，拿不到站点实际使用的库。
        // 这里按 XCode 模型生成建表语句，直接对站点数据文件执行（SQLite）。
        var table = XCode.Membership.Tenant.Meta.Table.DataTable;
        XCode.DataAccessLayer.DAL.AddConnStr("E2ETenantSchema", "Data Source=" + System.IO.Path.GetTempFileName(), null, "SQLite");
        var dal = XCode.DataAccessLayer.DAL.Create("E2ETenantSchema");
        var sql = dal.GetCreateTableSql(table);
        if (String.IsNullOrEmpty(sql)) return;

        using var conn = new SqliteConnection(MembershipWriteConnStr);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    /// <summary>确保站点已完成后台首次初始化（模型建表、菜单权限扫描）</summary>
    private static void EnsureBackendInitialized()
    {
        // 站点首启会按出厂默认值插入整份参数（含租户开关）并落一份配置文件缓存；
        // 用例必须先等这批初始化跑完，否则自己的写入会被随后插入的默认值覆盖
        var deadline = DateTime.UtcNow.AddMinutes(3);
        while (DateTime.UtcNow < deadline)
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            try
            {
                using var resp = client.GetAsync(AppFixture.BaseUrl + "/Admin/User/Login").GetAwaiter().GetResult();
                var html = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (html.Contains("id=\"username\"")) return;
            }
            catch
            {
                // 应用尚未就绪，继续等
            }

            System.Threading.Thread.Sleep(1000);
        }
    }

    /// <summary>Tenant 表所在库的写连接字符串。租户表可能落在 Membership 或 Cube 库，按实际存在情况选择</summary>
    private static String? TenantWriteConnStr
    {
        get
        {
            foreach (var connStr in new[] { MembershipWriteConnStr, CubeWriteConnStr })
            {
                using var conn = new SqliteConnection(connStr);
                conn.Open();
                using var cmd = conn.CreateCommand();

                // 直接查 Tenant 表本身：WAL 模式下新建的表可能还没进入 sqlite_master 的只读快照，
                // 用 SELECT 探测才能拿到最新架构
                cmd.CommandText = "SELECT COUNT(*) FROM Tenant";
                try
                {
                    cmd.ExecuteScalar();
                    return connStr;
                }
                catch (SqliteException)
                {
                    // 这张库里没有 Tenant 表，换下一个
                }
            }

            return null;
        }
    }

    /// <summary>Cube 数据库写连接字符串（OAuthConfig 等表）</summary>
    private static String CubeWriteConnStr =>
        $"Data Source={System.IO.Path.Combine(AppFixture.DataDir, "Cube.db")}";

    /// <summary>确保租户存在，不存在则插入，返回租户 Id</summary>
    /// <param name="name">租户名称</param>
    /// <param name="code">租户唯一编码</param>
    /// <returns>租户 Id，失败返回 0</returns>
    public static Int32 EnsureTenant(String name, String code)
    {
        // 租户表由 XCode 在实体首次被访问时建表，而站点启动时的批量初始化只覆盖已注册实体，
        // 多租户关闭时 Tenant 不在其中。这里主动把后台和租户页各请求一次触发实体初始化，再落种子数据
        EnsureBackendInitialized();

        var id = GetTenantIdByName(name);
        if (id > 0) return id;

        // 站点首启会按模型建表；若站点配置的库里还没有这张表，先请求一次后台触发初始化再复查，
        // 仍没有就按模型生成建表语句兜底
        var connStr = TenantWriteConnStr;
        if (connStr == null)
        {
            System.Threading.Thread.Sleep(3000);
            connStr = TenantWriteConnStr;
        }
        if (connStr == null)
        {
            CreateTenantTable();
            connStr = TenantWriteConnStr;
            if (connStr == null) throw new InvalidOperationException($"Tenant 表尚未创建：{AppFixture.DataDir}");
        }

        // 字段顺序统一按字母序，避免模型增删列时错位（字典参数同理）。
        // CreateTime/UpdateTime 为 NOT NULL，显式赋值；SQLite 不支持 RETURNING 与多语句混用，插入后按 Code 回查编号
        const String sql = """
            INSERT INTO Tenant (Code, CreateTime, CreateUserId, Enable, Level, ManagerId, MaxStorage, MaxUsers, Name, Type, UpdateTime, UpdateUserId)
            VALUES (@code, @now, 0, 1, 1, 0, 0, 0, @name, 0, @now, 0);
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        ExecuteUpdate(connStr, sql, ("@code", code), ("@name", name), ("@now", now));

        const String find = "SELECT Id FROM Tenant WHERE Code = @code LIMIT 1";
        var newId = ExecuteScalar<Int32>(connStr, find, ("@code", code));
        return newId;
    }

    /// <summary>确保绑定指定租户的 OAuthConfig 记录存在，返回记录 Id</summary>
    /// <param name="name">OAuth 提供者名称（唯一）</param>
    /// <param name="tenantId">关联租户 Id</param>
    /// <returns>OAuthConfig 记录 Id，失败返回 0</returns>
    public static Int32 EnsureOAuthConfigWithTenant(String name, Int32 tenantId)
    {
        const String find = "SELECT Id FROM OAuthConfig WHERE Name = @name LIMIT 1";
        var id = ExecuteScalar<Int32>(CubeWriteConnStr, find, ("@name", name));
        if (id > 0) return id;

        // Sort 置大保证列表排在最前；其余非空列均提供默认值
        const String sql = """
            INSERT INTO OAuthConfig (TenantId, Name, GrantType, Enable, Debug, Visible, AutoRegister, Sort, FetchAvatar, IsDeleted, CreateUserId, UpdateUserId)
            VALUES (@tenantId, @name, 0, 1, 0, 1, 0, 9999, 0, 0, 0, 0)
            RETURNING Id;
            """;
        return ExecuteScalarWrite<Int32>(CubeWriteConnStr, sql, ("@tenantId", tenantId), ("@name", name));
    }

    /// <summary>按名称查询 OAuthConfig 记录的租户 Id</summary>
    /// <param name="name">OAuth 提供者名称</param>
    /// <returns>租户 Id，不存在返回 0</returns>
    public static Int32 GetOAuthConfigTenantId(String name)
    {
        const String sql = "SELECT TenantId FROM OAuthConfig WHERE Name = @name LIMIT 1";
        return ExecuteScalar<Int32>(CubeWriteConnStr, sql, ("@name", name));
    }

    /// <summary>写入一条测试部门记录（指定管理者），返回部门编号</summary>
    /// <param name="name">部门名称（唯一值便于断言）</param>
    /// <param name="managerId">管理者用户 Id</param>
    /// <returns>部门 Id</returns>
    public static Int32 SeedDepartment(String name, Int32 managerId)
    {
        const String sql = """
            INSERT INTO Department (TenantId, Code, Name, ParentId, Level, Sort, Enable, Visible, ManagerId, CreateUserId, CreateTime, UpdateUserId, UpdateTime)
            VALUES (0, @name, @name, 0, 1, 0, 1, 1, @mid, @mid, @now, @mid, @now)
            RETURNING Id;
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql, ("@name", name), ("@mid", managerId), ("@now", now));
    }

    /// <summary>按名称统计部门行数</summary>
    /// <param name="name">部门名称</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountDepartmentByName(String name)
    {
        const String sql = "SELECT COUNT(*) FROM Department WHERE Name = @name";
        return ExecuteScalar<Int32>(MembershipConnStr, sql, ("@name", name));
    }

    /// <summary>写入一条测试附件记录（归属指定用户），返回附件编号</summary>
    /// <param name="title">附件标题（唯一值便于断言）</param>
    /// <param name="createUserId">创建用户 Id</param>
    /// <returns>附件 Id</returns>
    public static Int64 SeedAttachment(String title, Int32 createUserId, Int64 size = 1)
    {
        const String sql = """
            INSERT INTO Attachment (Id, Category, Title, FileName, Extension, Size, ContentType, Enable, UploadTime, CreateUser, CreateUserId, CreateTime, UpdateUserId, UpdateTime)
            VALUES ((SELECT IFNULL(MAX(Id), 0) + 1 FROM Attachment), 'e2e', @title, @title, '.txt', @size, 'text/plain', 1, @now, @user, @uid, @now, @uid, @now)
            RETURNING Id;
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return ExecuteScalarWrite<Int64>(CubeWriteConnStr, sql,
            ("@title", title), ("@now", now), ("@user", createUserId + ""), ("@uid", createUserId), ("@size", size));
    }

    /// <summary>按标题统计附件行数</summary>
    /// <param name="title">附件标题</param>
    /// <returns>匹配行数</returns>
    public static Int32 CountAttachmentByTitle(String title)
    {
        const String sql = "SELECT COUNT(*) FROM Attachment WHERE Title = @title";
        return ExecuteScalar<Int32>(CubeWriteConnStr, sql, ("@title", title));
    }

    #endregion

    #region NotificationRecord 站内信写入（通知铃铛测试）

    /// <summary>Log 数据库写连接字符串（NotificationRecord 等表）</summary>
    private static String LogWriteConnStr =>
        $"Data Source={System.IO.Path.Combine(AppFixture.DataDir, "Log.db")}";

    /// <summary>写入一条未读站内信（默认系统级广播 UserId=0），返回记录 Id</summary>
    /// <param name="title">标题（建议唯一值便于断言）</param>
    /// <param name="content">内容</param>
    /// <param name="userId">接收用户 Id，0 表示系统级广播（仅系统管理员可见）</param>
    /// <returns>记录 Id</returns>
    public static Int64 SeedInAppNotification(String title, String content, Int32 userId = 0)
    {
        const String sql = """
            INSERT INTO NotificationRecord
                (Id, TenantId, Action, Channel, ConfigId, ConfigName, Provider, UserId, Target, Title, Content,
                 Success, Result, "Read", ReadTime, TraceId, CreateIP, CreateTime, UpdateTime, UpdateIP, Remark)
            VALUES
                ((SELECT IFNULL(MAX(Id), 0) + 1 FROM NotificationRecord), 0, 'Notify', 'InApp', 0, '', '', @uid, '', @title, @content,
                 1, '', 0, NULL, '', '::1', @now, @now, '::1', 'E2E通知')
            RETURNING Id;
            """;
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        return ExecuteScalarWrite<Int64>(LogWriteConnStr, sql,
            ("@uid", userId), ("@title", title), ("@content", content), ("@now", now));
    }

    /// <summary>查询站内信是否已读</summary>
    /// <param name="id">记录 Id</param>
    /// <returns>已读返回 true；记录不存在返回 false</returns>
    public static Boolean IsNotificationRead(Int64 id)
    {
        const String sql = "SELECT \"Read\" FROM NotificationRecord WHERE Id = @id LIMIT 1";
        return ExecuteScalar<Int32>(LogConnStr, sql, ("@id", id)) != 0;
    }

    /// <summary>删除站内信（测试清理）</summary>
    /// <param name="id">记录 Id</param>
    public static void DeleteNotification(Int64 id)
    {
        const String sql = "DELETE FROM NotificationRecord WHERE Id = @id";
        ExecuteScalarWrite<Int32>(LogWriteConnStr, sql, ("@id", id));
    }

    /// <summary>写入短正文的审计日志，正文供详情页的纯文本校验使用</summary>
    /// <param name="remark">日志正文</param>
    /// <param name="userName">用户快照，空值模拟无快照的旧日志</param>
    /// <returns>日志编号</returns>
    public static Int64 SeedAuditLog(String remark, String? userName = "E2E用户")
    {
        const String sql = """
            INSERT INTO Log
                (Id, Category, Action, LinkId, Success, UserName, Ex1, Ex2, Ex3, Ex4, Ex5, Ex6, TraceId,
                 CreateUser, CreateUserId, CreateIP, CreateTime, Remark)
            VALUES
                ((SELECT MAX(Id) + 7 FROM Log), '安全防御', 'E2E审计', 42, 1, @name, 12, 34, 1.25, '首个标签', '<b>扩展值</b>', '结尾',
                 'e2e-trace', 'e2e', 0, '127.0.0.1', @now, @remark)
            RETURNING Id;
            """;
        return ExecuteScalarWrite<Int64>(LogWriteConnStr, sql,
            ("@name", userName), ("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")), ("@remark", remark));
    }

    /// <summary>删除由审计日志详情场景写入的记录，不清理真实用户日志</summary>
    /// <param name="id">日志编号</param>
    public static void DeleteAuditLog(Int64 id)
    {
        ExecuteScalarWrite<Int32>(LogWriteConnStr, "DELETE FROM Log WHERE Id = @id AND CreateUser = 'e2e' AND CreateUserId = 0", ("@id", id));
    }

    #endregion

    #region 图表测试种子（UserStat / Area）

    /// <summary>写入最近若干天的用户统计种子数据（UserStat 表），用于验证图表渲染</summary>
    /// <remarks>
    /// 仅操作 E2E 临时目录内的 SQLite 隔离库。不删除任何既有行（尤其避开当天的登录统计写入），
    /// 只在固定历史日期缺失时插入，重复执行结果稳定。
    /// </remarks>
    /// <param name="days">写入天数，至少 1 天</param>
    /// <returns>新插入行数</returns>
    public static Int32 SeedUserStat(Int32 days)
    {
        if (days <= 0) days = 1;

        const String sql = """
            INSERT INTO UserStat (Date, Total, Logins, OAuths, MaxOnline, Actives, ActivesT7, ActivesT30, News, NewsT7, NewsT30, OnlineTime, CreateTime, UpdateTime)
            SELECT @date, @total, @logins, @oauths, @maxOnline, @actives, @activesT7, @activesT30, @news, @newsT7, @newsT30, @onlineTime, @date, @date
            WHERE NOT EXISTS (SELECT 1 FROM UserStat WHERE Date = @date);
            SELECT changes();
            """;

        var n = 0;
        for (var i = 0; i < days; i++)
        {
            // 从 2 天前开始，避开当天由登录流程写入的统计行
            var date = DateTime.Today.AddDays(-(i + 2)).ToString("yyyy-MM-dd HH:mm:ss");
            n += ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql,
                ("@date", date),
                ("@total", 100 + i * 10),
                ("@logins", 10 + i),
                ("@oauths", 2 + i),
                ("@maxOnline", 20 + i),
                ("@actives", 30 + i),
                ("@activesT7", 40 + i),
                ("@activesT30", 50 + i),
                ("@news", 3 + i),
                ("@newsT7", 4 + i),
                ("@newsT30", 5 + i),
                ("@onlineTime", 3600 + i * 60));
        }

        return n;
    }

    /// <summary>写入地区种子数据（Area 表），用于验证柱状图与饼图渲染</summary>
    /// <remarks>
    /// 必须在首次访问地区页之前调用：先按实体结构建表并写入种子，使 Area.Meta.Count &gt; 0，
    /// 从而跳过控制器 InitAreaData 的后台联网导入。仅操作 E2E 临时目录内的 SQLite 隔离库。
    /// </remarks>
    /// <param name="rows">种子行（编号、名称、类型）</param>
    /// <returns>写入行数</returns>
    public static Int32 SeedArea(params (Int32 Id, String Name, String Kind)[] rows)
    {
        const String ddl = """
            CREATE TABLE IF NOT EXISTS Area (
                Id INT NOT NULL PRIMARY KEY,
                Name NVARCHAR(50) NOT NULL DEFAULT '',
                FullName NVARCHAR(50),
                ParentId INT NOT NULL DEFAULT 0,
                Level INT NOT NULL DEFAULT 0,
                Kind NVARCHAR(50),
                English NVARCHAR(50),
                PinYin NVARCHAR(50),
                JianPin NVARCHAR(50),
                TelCode NVARCHAR(50),
                ZipCode NVARCHAR(50),
                Longitude REAL NOT NULL DEFAULT 0,
                Latitude REAL NOT NULL DEFAULT 0,
                GeoHash NVARCHAR(50),
                Enable BIT NOT NULL DEFAULT 0,
                CreateTime DATETIME,
                UpdateTime DATETIME,
                Remark NVARCHAR(500)
            );
            """;
        ExecuteScalarWrite<Int32>(MembershipWriteConnStr, ddl);

        const String sql = """
            INSERT OR REPLACE INTO Area (Id, Name, FullName, ParentId, Level, Kind, Enable, CreateTime, UpdateTime)
            VALUES (@id, @name, @name, 0, 1, @kind, 1, @now, @now);
            SELECT changes();
            """;

        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        var n = 0;
        foreach (var (id, name, kind) in rows)
        {
            n += ExecuteScalarWrite<Int32>(MembershipWriteConnStr, sql,
                ("@id", id), ("@name", name), ("@kind", kind), ("@now", now));
        }

        return n;
    }

    #endregion

    #region 私有执行辅助

    /// <summary>执行写 SQL 并返回首行首列。设置 busy_timeout 避免与应用进程并发写锁冲突</summary>
    /// <param name="connStr">写连接字符串</param>
    /// <param name="sql">写 SQL</param>
    /// <param name="parameters">参数</param>
    /// <returns>首行首列值</returns>
    private static T ExecuteScalarWrite<T>(String connStr, String sql, params (String Name, Object? Value)[] parameters)
    {
        using var conn = new SqliteConnection(connStr);
        conn.Open();

        // 单独设置 busy_timeout，避免与应用进程并发写锁时立即失败
        using (var pragma = conn.CreateCommand())
        {
            pragma.CommandText = "PRAGMA busy_timeout = 10000;";
            pragma.ExecuteNonQuery();
        }

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

        var result = cmd.ExecuteScalar();
        if (result == null || result == DBNull.Value)
            return default!;

        return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }

    private static T ExecuteScalar<T>(String connStr, String sql, params (String Name, Object? Value)[] parameters)
    {
        using var conn = new SqliteConnection(connStr);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;

        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);

        var result = cmd.ExecuteScalar();
        if (result == null || result == DBNull.Value)
        {
            if (typeof(T).IsValueType)
                return default!;
            return default!;
        }

        return (T)Convert.ChangeType(result, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }

    #endregion
}
