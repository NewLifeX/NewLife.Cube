using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NewLife.Cube.DataStudio.Entity;
using NewLife.Cube.DataStudio.Services;
using NewLife.Cube.Tests.Common;
using NewLife.Model;
using XCode;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.DataStudio;

/// <summary>数据工坊测试夹具。使用临时 SQLite 作为元数据库与目标业务库</summary>
public sealed class DataStudioTestFixture : IDisposable
{
    private readonly IDisposable _cubeScope;
    private readonly IDisposable _memberScope;
    private readonly IDisposable _logScope;
    private readonly IDisposable _targetScope;
    private readonly String _dir;

    /// <summary>元数据库与目标库所在目录</summary>
    public String Directory { get; }

    /// <summary>拥有敏感字段查看权限的管理员</summary>
    public IManageUser Admin { get; }

    /// <summary>普通用户，只能看到自己的行级数据与脱敏字段</summary>
    public IManageUser Limited { get; }

    /// <summary>目标数据连接</summary>
    public StudioDatabase Database { get; }

    /// <summary>订单数据表元数据</summary>
    public StudioTable Orders { get; }

    /// <summary>带行级权限的数据表元数据</summary>
    public StudioTable SecretOrders { get; }

    /// <summary>看板页面</summary>
    public StudioPage Page { get; }

    /// <summary>启用的查询</summary>
    public StudioQuery Query { get; }

    /// <summary>停用的草稿查询</summary>
    public StudioQuery DraftQuery { get; }

    /// <summary>创建夹具</summary>
    public DataStudioTestFixture()
    {
        _dir = Path.Combine(Path.GetTempPath(), "DataStudioTests", Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(_dir);
        Directory = _dir;

        var dbFile = Path.Combine(_dir, "datastudio.db");
        var memberFile = Path.Combine(_dir, "membership.db");
        var targetFile = Path.Combine(_dir, "target.db");

        _targetScope = TestConnections.Use("DataStudioTarget", $"Data Source={targetFile};provider=sqlite");
        _cubeScope = TestConnections.Use("Cube", $"Data Source={dbFile};provider=sqlite;Migration=On");
        _memberScope = TestConnections.Use("Membership", $"Data Source={memberFile};provider=sqlite;Migration=On");
        _logScope = TestConnections.Use("Log", "MapTo=Cube");

        // 元数据表与角色、日志表
        var dal = DAL.Create("Cube");

        // 魔方历史版本在 Cube 库中已有 ModelDatabase/ModelTable/ModelColumn 三张元数据表。
        // 这里模拟旧库存在这些表和数据，确保数据工坊使用独立物理表并忽略历史记录。
        dal.Execute("CREATE TABLE ModelDatabase (Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT, DisplayName TEXT, Enable INTEGER)");
        dal.Execute("INSERT INTO ModelDatabase (Name, DisplayName, Enable) VALUES ('LegacyDb', 'Legacy Database', 1)");
        dal.Execute("CREATE TABLE ModelTable (Id INTEGER PRIMARY KEY AUTOINCREMENT, Category TEXT, Name TEXT, DisplayName TEXT, Enable INTEGER, Url TEXT, TableName TEXT, ConnName TEXT)");
        dal.Execute("INSERT INTO ModelTable (Category, Name, DisplayName, Enable, Url, TableName, ConnName) VALUES ('Cube', 'LegacyEntity', 'Legacy Entity', 1, '/Cube/LegacyEntity', 'LegacyEntity', 'Cube')");
        dal.Execute("CREATE TABLE ModelColumn (Id INTEGER PRIMARY KEY AUTOINCREMENT, TableId INTEGER, Name TEXT, DisplayName TEXT, Enable INTEGER, Sort INTEGER)");
        dal.Execute("INSERT INTO ModelColumn (TableId, Name, DisplayName, Enable, Sort) VALUES (1, 'LegacyField', 'Legacy Field', 1, 1)");

        var tables = new List<IDataTable>();
        tables.Add((IDataTable)XCode.Membership.Log.Meta.Table.DataTable.Clone());
        foreach (var entityTable in new[]
        {
            StudioDatabase.Meta.Table, StudioTable.Meta.Table, StudioColumn.Meta.Table, StudioQuery.Meta.Table,
            StudioPage.Meta.Table, StudioPageVersion.Meta.Table, StudioAiSuggestion.Meta.Table,
        })
        {
            tables.Add((IDataTable)entityTable.DataTable.Clone());
        }
        dal.SetTables(tables.ToArray());

        var memberDal = DAL.Create("Membership");
        memberDal.SetTables((IDataTable)Role.Meta.Table.DataTable.Clone(), (IDataTable)XCode.Membership.Menu.Meta.Table.DataTable.Clone());

        // 目标业务库
        var target = DAL.Create("DataStudioTarget");
        target.Execute("CREATE TABLE Orders (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderNo TEXT NOT NULL, CustomerName TEXT, Amount DECIMAL(18,2), Status TEXT, IsPaid INTEGER, CreatedAt DATETIME, OwnerId INTEGER, Secret TEXT, Remark TEXT)");
        target.Execute("INSERT INTO Orders (OrderNo, CustomerName, Amount, Status, IsPaid, CreatedAt, OwnerId, Secret, Remark) VALUES ('SO-001', '华东供应链', 128600.00, 'Open', 1, '2026-12-30 10:00:00', 100, 'alpha-secret', '首单')");
        target.Execute("INSERT INTO Orders (OrderNo, CustomerName, Amount, Status, IsPaid, CreatedAt, OwnerId, Secret, Remark) VALUES ('SO-002', '北辰物流', 86420.00, 'Closed', 1, '2026-12-29 09:00:00', 100, 'beta-secret', '')");
        target.Execute("INSERT INTO Orders (OrderNo, CustomerName, Amount, Status, IsPaid, CreatedAt, OwnerId, Secret, Remark) VALUES ('SO-003', '云杉包装', 42300.00, 'Open', 0, '2026-12-28 08:00:00', 200, 'gamma-secret', NULL)");
        target.Execute("CREATE TABLE SecretOrders (Id INTEGER PRIMARY KEY AUTOINCREMENT, OrderNo TEXT NOT NULL, OwnerId INTEGER, Secret TEXT, Remark TEXT)");
        target.Execute("INSERT INTO SecretOrders (OrderNo, OwnerId, Secret) VALUES ('MY-001', 100, 'mine')");
        target.Execute("INSERT INTO SecretOrders (OrderNo, OwnerId, Secret) VALUES ('OTHER-001', 200, 'not-mine')");

        // 角色
        var adminRole = new Role { Name = "DataStudioAdmin", Enable = true, IsSystem = true, ViewSensitive = true };
        adminRole.Insert();
        var userRole = new Role { Name = "DataStudioUser", Enable = true, ViewSensitive = false };
        userRole.Insert();
        Role.Meta.Cache.Clear("DataStudio tests", true);
        Role.CheckRole();

        Admin = new User { Id = 1, Name = "sp_admin", RoleId = adminRole.Id, Enable = true };
        Limited = new User { Id = 100, Name = "sp_user", RoleId = userRole.Id, Enable = true };

        Database = new StudioDatabase { Name = "DataStudioTarget", DisplayName = "数据工坊测试业务库", IsManual = false, Enable = true, DbType = "SQLite", Sort = 1 };
        Database.Insert();

        Orders = new StudioTable { DatabaseId = Database.Id, Name = "Orders", DisplayName = "订单", TableName = "Orders", Enable = true, Sort = 1 };
        Orders.Insert();
        AddColumn(Orders, "Id", "Int64", "编号", 0, key: true);
        AddColumn(Orders, "OrderNo", "String", "订单号", 1, required: true, length: 50, list: true, search: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "CustomerName", "String", "客户", 2, length: 100, list: true, search: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "Amount", "Decimal", "金额", 3, list: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "Status", "String", "状态", 4, length: 20, list: true, search: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "IsPaid", "Boolean", "已付款", 5, list: true, search: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "CreatedAt", "DateTime", "创建时间", 6, list: true, search: true, detail: true);
        AddColumn(Orders, "OwnerId", "Int32", "所有人", 7, list: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "Secret", "String", "敏感字段", 8, length: 100, list: true, add: true, edit: true, detail: true, sensitive: true);
        AddColumn(Orders, "Remark", "String", "备注", 9, length: 200, list: true, add: true, edit: true, detail: true);
        AddColumn(Orders, "HiddenReadOnly", "String", "只读隐藏", 10, length: 50, readOnly: true);

        SecretOrders = new StudioTable
        {
            DatabaseId = Database.Id,
            Name = "SecretOrders",
            DisplayName = "行级订单",
            TableName = "SecretOrders",
            RowFilter = "OwnerId = {#userId}",
            SystemRoles = "DataStudioAdmin",
            Enable = true,
            Sort = 2,
        };
        SecretOrders.Insert();
        AddColumn(SecretOrders, "Id", "Int64", "编号", 0, key: true);
        AddColumn(SecretOrders, "OrderNo", "String", "订单号", 1, required: true, length: 50, list: true, search: true, add: true, edit: true, detail: true);
        AddColumn(SecretOrders, "OwnerId", "Int32", "所有人", 2, list: true, add: true, edit: true, detail: true);
        AddColumn(SecretOrders, "Secret", "String", "敏感字段", 3, length: 100, list: true, add: true, edit: true, detail: true, sensitive: true);
        AddColumn(SecretOrders, "Remark", "String", "备注", 4, length: 200, list: true, add: true, edit: true, detail: true);

        Page = new StudioPage { Code = "orders-board", Name = "订单看板", DisplayName = "订单看板", Kind = "dashboard", Layout = "{\"widgets\":[{\"query\":\"orders\",\"type\":\"table\",\"title\":\"订单列表\"}]}", Enable = true, Sort = 1 };
        Page.Insert();

        Query = new StudioQuery
        {
            PageId = Page.Id,
            DatabaseId = Database.Id,
            TableId = Orders.Id,
            Name = "orders",
            DisplayName = "订单查询",
            Sql = "SELECT Id, OrderNo, CustomerName, Amount, Status FROM Orders WHERE (@status IS NULL OR Status = @status) ORDER BY Id",
            Parameters = "[{\"name\":\"status\",\"label\":\"状态\",\"type\":\"String\",\"required\":false}]",
            Fields = "[{\"name\":\"Id\",\"label\":\"编号\",\"type\":\"Int64\"},{\"name\":\"OrderNo\",\"label\":\"订单号\"},{\"name\":\"CustomerName\",\"label\":\"客户\"},{\"name\":\"Amount\",\"label\":\"金额\",\"type\":\"Decimal\"},{\"name\":\"Status\",\"label\":\"状态\"}]",
            Timeout = 10,
            MaxRows = 2,
            CacheSeconds = 60,
            Enable = true,
            Sort = 1,
        };
        Query.Insert();

        DraftQuery = new StudioQuery
        {
            PageId = Page.Id,
            DatabaseId = Database.Id,
            TableId = Orders.Id,
            Name = "orders_draft",
            DisplayName = "订单草稿",
            Sql = "",
            Parameters = "[]",
            Fields = "[]",
            Enable = false,
            Sort = 2,
        };
        DraftQuery.Insert();

        // 菜单工厂可用时，预建数据工坊菜单并给测试管理员角色全部权限，
        // 避免查询权限校验依赖测试进程里菜单工厂的初始化时机。
        DataStudioMenuService.SyncAll();
        var menus = XCode.Membership.Menu.FindAll();
        if (menus.Count > 0)
        {
            var granted = Role.FindById(adminRole.Id);
            if (granted != null)
            {
                foreach (var menu in menus)
                {
                    granted.Set(menu.Id, PermissionFlags.All);
                }
                granted.Save();
                Role.Meta.Cache.Clear("DataStudio tests", true);
            }
        }
    }

    /// <summary>新增字段元数据</summary>
    public static StudioColumn AddColumn(StudioTable table, String name, String dataType, String displayName, Int32 sort,
        Boolean key = false, Boolean required = false, Int32 length = 0, Boolean list = false, Boolean search = false,
        Boolean add = false, Boolean edit = false, Boolean detail = false, Boolean sensitive = false, Boolean readOnly = false)
    {
        var column = new StudioColumn
        {
            TableId = table.Id,
            Name = name,
            DisplayName = displayName,
            DataType = dataType,
            Length = length,
            Nullable = !required && !key,
            PrimaryKey = key,
            IsRequired = required,
            IsReadOnly = readOnly,
            Sensitive = sensitive,
            ShowInList = list,
            ShowInSearch = search,
            ShowInAddForm = add,
            ShowInEditForm = edit,
            ShowInDetailForm = detail,
            Enable = true,
            Sort = sort,
        };
        column.Insert();
        return column;
    }

    /// <summary>释放并清理临时库</summary>
    public void Dispose()
    {
        _logScope.Dispose();
        _cubeScope.Dispose();
        _memberScope.Dispose();
        _targetScope.Dispose();
        try { System.IO.Directory.Delete(_dir, true); } catch { }
    }
}

/// <summary>数据工坊测试集合</summary>
[CollectionDefinition("DataStudio")]
public class DataStudioCollection : ICollectionFixture<DataStudioTestFixture>
{
}
