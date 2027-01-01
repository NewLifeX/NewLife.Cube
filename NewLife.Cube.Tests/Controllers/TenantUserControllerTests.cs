using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Models;
using NewLife.Cube.Tests.Common;
using NewLife.Cube.ViewModels;
using NewLife.Remoting;
using NewLife.Web;
using XCode;
using XCode.DataAccessLayer;
using XCode.Membership;
using Xunit;
using ControllerContext = Microsoft.AspNetCore.Mvc.ControllerContext;

namespace NewLife.Cube.Tests.Controllers;

/// <summary>租户成员接口测试的临时 SQLite 夹具。把 Membership/Log 指向独占的临时库，结束后还原连接并删除库文件</summary>
public sealed class TenantUserDbFixture : IDisposable
{
    private readonly IDisposable _membership;
    private readonly IDisposable _log;
    private readonly String _dbFile;

    /// <summary>实例化，注册临时 SQLite 并建表</summary>
    public TenantUserDbFixture()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), $"CubeTenantUser_{Guid.NewGuid():N}.db");

        _membership = TestConnections.Use("Membership", $"Data Source={_dbFile};provider=sqlite");
        _log = TestConnections.Use("Log", "MapTo=Membership");

        // 表结构从这里读取（可能在其它夹具重置连接缓存之前已缓存），必须重新从模型构建，
        // 否则拿到的仍是旧列定义，插入新字段时拼出空值导致 SQL 语法错误
        DAL.Create("Membership").SetTables(
            (IDataTable)Tenant.Meta.Table.DataTable.Clone(),
            (IDataTable)TenantUser.Meta.Table.DataTable.Clone(),
            (IDataTable)Role.Meta.Table.DataTable.Clone(),
            (IDataTable)XCode.Membership.Log.Meta.Table.DataTable.Clone(),
            (IDataTable)XCode.Membership.User.Meta.Table.DataTable.Clone());
    }

    /// <summary>恢复全局连接并删除临时库</summary>
    public void Dispose()
    {
        _log.Dispose();
        _membership.Dispose();

        try { File.Delete(_dbFile); } catch (IOException) { }
    }
}

/// <summary>租户成员接口加固测试：搜索范围、租户管理员保护（删除/批量/更新/导入）、新增时租户与路由一致性</summary>
public class TenantUserControllerTests : IClassFixture<TenantUserDbFixture>, IDisposable
{
    private sealed class TestController : TenantUserController
    {
        public Boolean CallValid(TenantUser entity, DataObjectMethodType type, Boolean post) => Valid(entity, type, post);

        public IEnumerable<TenantUser> CallSearch(Pager p) => Search(p);

        public FieldCollection CallFields(ViewKinds kind) => OnGetFields(kind, null!);
    }

    private readonly Boolean _origin;
    private readonly List<Int32> _tenantIds = [];
    private readonly Int32 _salt = Random.Shared.Next(100_000, 900_000);

    /// <summary>实例化，开启多租户并清空租户上下文</summary>
    public TenantUserControllerTests()
    {
        _origin = CubeSetting.Current.EnableTenant;
        CubeSetting.Current.EnableTenant = true;
        using var __tenant_78 = FilterScope.EnterTenant(0);
    }

    /// <summary>还原多租户开关与上下文，清理本用例创建的数据</summary>
    public void Dispose()
    {
        using var __tenant_84 = FilterScope.EnterTenant(0);
        CubeSetting.Current.EnableTenant = _origin;
        NewLife.Web.HttpContext.Configure(new HttpContextAccessor());

        foreach (var id in _tenantIds)
        {
            TenantUser.FindAll(TenantUser._.TenantId == id).Delete();
            Tenant.FindByKey(id)?.Delete();
        }
    }

    private static TestController Create(String query = "", String? body = null)
    {
        // 构造控制器时可能按 OrderByKey 查询数据库，临时关闭避免与建表时序耦合
        var old = PageSetting.Global.OrderByKey;
        try
        {
            PageSetting.Global.OrderByKey = false;

            var http = new DefaultHttpContext();
            if (query.Length > 0) http.Request.QueryString = new QueryString(query);
            if (body != null)
            {
                http.Request.ContentType = "application/json";
                http.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            }

            // 条件删除与导入依赖 WebHelper.Params（取当前 Http 上下文），显式配置访问器
            NewLife.Web.HttpContext.Configure(new HttpContextAccessor { HttpContext = http });

            var controller = new TestController { ControllerContext = new ControllerContext { HttpContext = http } };
            // 过滤器未运行时 Session 为空，导入/导出取缓存分页会空引用；与 OnActionExecuting 的测试兜底一致
            typeof(ControllerBaseX).GetProperty(nameof(ControllerBaseX.Session))!.SetValue(controller, new NewLife.Collections.NullableDictionary<String, Object>());

            return controller;
        }
        finally
        {
            PageSetting.Global.OrderByKey = old;
        }
    }

    private Tenant CreateTenant(Int32 managerId = 0)
    {
        var tenant = new Tenant { Name = $"成员租户_{Guid.NewGuid():N}", Code = "m" + Guid.NewGuid().ToString("N")[..8], Enable = true, ManagerId = managerId };
        tenant.Insert();
        _tenantIds.Add(tenant.Id);
        return tenant;
    }

    private static TenantUser AddMember(Int32 tenantId, Int32 userId, Int32 departmentId = 0)
    {
        var tu = new TenantUser { TenantId = tenantId, UserId = userId, DepartmentId = departmentId, Enable = true };
        tu.Insert();
        return tu;
    }

    private static Boolean Exists(Int32 id) => TenantUser.FindByKey(id) != null;

    private static Pager Pg(params (String Key, String Value)[] items)
    {
        var p = new Pager { PageSize = 20 };
        foreach (var (key, value) in items) p[key] = value;
        return p;
    }

    private static String JsonText(ActionResult rs)
    {
        var content = Assert.IsType<ContentResult>(rs);
        return content.Content ?? "";
    }

    private static void AdminMode() => TenantContext.Current = new TenantContext { TenantId = 0 };

    #region 搜索
    [Fact(DisplayName = "搜索：departmentId 真正参与过滤，/meta 下发的搜索字段都被识别")]
    public void Search_HonorsDepartmentId()
    {
        AdminMode();
        var tenant = CreateTenant();
        var a = AddMember(tenant.Id, _salt + 1, 7);
        AddMember(tenant.Id, _salt + 2, 8);

        var controller = Create();
        var list = controller.CallSearch(Pg(("tenantId", tenant.Id + ""), ("departmentId", "7"))).ToList();
        Assert.Single(list);
        Assert.Equal(a.Id, list[0].Id);

        // 外键条件取合法的 0 或负数时沿用“不筛选”的旧语义
        Assert.Equal(2, controller.CallSearch(Pg(("tenantId", tenant.Id + ""), ("userId", "0"), ("roleId", "-1"), ("departmentId", "-1"))).Count());
        // 部门 0 表示未分配部门，是有效筛选值
        Assert.Empty(controller.CallSearch(Pg(("tenantId", tenant.Id + ""), ("departmentId", "0"))));

        // 搜索字段必须都被 Search 识别，否则“删除全部”会放大范围
        var handled = new[] { "TenantId", "UserId", "DepartmentId", "RoleId", "Enable", "InviteKey", "Q" };
        var unknown = controller.CallFields(ViewKinds.Search).Select(e => e.Name).Where(e => !handled.Contains(e, StringComparer.OrdinalIgnoreCase)).ToList();
        Assert.Empty(unknown);
    }

    [Fact(DisplayName = "搜索：管理后台模式缺 tenantId 或 tenantId 非正数时拒绝，仅带部门条件也不放行")]
    public void Search_AdminMode_RequiresTenantId()
    {
        AdminMode();
        var tenant = CreateTenant();
        AddMember(tenant.Id, _salt + 3, 7);
        var controller = Create();

        Assert.Throws<XException>(() => controller.CallSearch(Pg(("departmentId", "7"))).ToList());
        Assert.Throws<XException>(() => controller.CallSearch(Pg(("tenantId", "0"), ("departmentId", "7"))).ToList());
        Assert.Throws<XException>(() => controller.CallSearch(Pg(("tenantId", "-1"))).ToList());

        Assert.Single(controller.CallSearch(Pg(("tenantId", tenant.Id + ""), ("departmentId", "7"))));
    }

    [Fact(DisplayName = "搜索：租户模式固定当前租户，查询其他租户被拒")]
    public void Search_TenantMode_PinsCurrentTenant()
    {
        var t1 = CreateTenant();
        var t2 = CreateTenant();
        var a = AddMember(t1.Id, _salt + 4, 7);
        AddMember(t2.Id, _salt + 5, 7);

        using var __tenant_206 = FilterScope.EnterTenant(t1.Id);
        var controller = Create();

        var list = controller.CallSearch(Pg(("departmentId", "7"))).ToList();
        Assert.Single(list);
        Assert.Equal(a.Id, list[0].Id);

        Assert.Throws<NoPermissionException>(() => controller.CallSearch(Pg(("tenantId", t2.Id + ""))).ToList());
    }

    [Fact(DisplayName = "搜索：外键参数出现但不是整数时报参数错误，不静默放大范围")]
    public void Search_InvalidId_ParamError()
    {
        AdminMode();
        var tenant = CreateTenant();
        var controller = Create();

        foreach (var name in new[] { "tenantId", "userId", "departmentId", "roleId" })
        {
            var p = Pg(("tenantId", tenant.Id + ""));
            p[name] = "abc";
            var ex = Assert.Throws<ApiException>(() => controller.CallSearch(p).ToList());
            Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);
        }

        var p2 = Pg(("tenantId", tenant.Id + ""), ("departmentId", "1.5"));
        Assert.Throws<ApiException>(() => controller.CallSearch(p2).ToList());
    }
    #endregion

    #region 删除
    [Fact(DisplayName = "公开删除动作：管理员被拒绝且保留，普通成员可删除")]
    public void Delete_Action_ProtectsTenantManager()
    {
        AdminMode();
        var managerId = _salt + 10;
        var tenant = CreateTenant(managerId);
        var manager = AddMember(tenant.Id, managerId);
        var member = AddMember(tenant.Id, managerId + 1);

        var controller = Create();
        var rs = controller.Delete(manager.Id + "");
        Assert.Equal(CubeCode.ParamError.ToInt(), rs.Code);
        Assert.True(Exists(manager.Id));

        rs = controller.Delete(member.Id + "");
        Assert.Equal(0, rs.Code);
        Assert.False(Exists(member.Id));
    }

    [Fact(DisplayName = "公开批量删除：重写后路由与权限特性仍从基类继承，不重复")]
    public void DeleteAll_Override_KeepsRouteAttributes()
    {
        var method = typeof(TenantUserController).GetMethod(nameof(TenantUserController.DeleteAll))!;
        Assert.Equal(typeof(TenantUserController), method.DeclaringType);

        var routes = method.GetCustomAttributes(typeof(HttpDeleteAttribute), true).Cast<HttpDeleteAttribute>().ToList();
        Assert.Single(routes);
        Assert.Equal("/api/[area]/[controller]", routes[0].Template);
        Assert.Single(method.GetCustomAttributes(typeof(EntityAuthorizeAttribute), true));
    }

    [Fact(DisplayName = "公开批量删除：ids 混选管理员时整体拒绝，没有任何行被删除")]
    public void DeleteAll_Ids_MixedSelection_IsAtomic()
    {
        AdminMode();
        var managerId = _salt + 20;
        var tenant = CreateTenant(managerId);
        var manager = AddMember(tenant.Id, managerId);
        var m1 = AddMember(tenant.Id, managerId + 1);
        var m2 = AddMember(tenant.Id, managerId + 2);

        // 普通成员排在管理员前面
        var controller = Create($"?ids={m1.Id},{manager.Id},{m2.Id}");
        var ex = Assert.Throws<ApiException>(() => controller.DeleteAll([$"{m1.Id},{manager.Id},{m2.Id}"]));
        Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);

        Assert.True(Exists(manager.Id));
        Assert.True(Exists(m1.Id));
        Assert.True(Exists(m2.Id));

        // 只含普通成员时照常删除
        var ok = Create($"?ids={m1.Id},{m2.Id}");
        var rs = ok.DeleteAll([$"{m1.Id},{m2.Id}"]);
        Assert.Equal(0, rs.Code);
        Assert.False(Exists(m1.Id));
        Assert.False(Exists(m2.Id));
        Assert.True(Exists(manager.Id));
    }

    [Fact(DisplayName = "公开条件删除：候选集含管理员时整体拒绝；仅部门条件的删除落在指定租户的该部门内")]
    public void DeleteAll_Condition_ScopedAndAtomic()
    {
        AdminMode();
        var managerId = _salt + 30;
        var t1 = CreateTenant(managerId);
        var t2 = CreateTenant();
        var manager = AddMember(t1.Id, managerId, 7);
        var a = AddMember(t1.Id, managerId + 1, 7);
        var b = AddMember(t1.Id, managerId + 2, 8);
        var other = AddMember(t2.Id, managerId + 3, 7);

        // 只带部门条件：管理后台缺租户，拒绝，且不删除任何行
        Assert.Throws<XException>(() => Create("?departmentId=7").DeleteAll());
        Assert.True(Exists(a.Id) && Exists(other.Id) && Exists(manager.Id));

        // 候选集（租户 t1 部门 7）含管理员：整体拒绝，普通成员 a 也不删
        var ex = Assert.Throws<ApiException>(() => Create($"?tenantId={t1.Id}&departmentId=7").DeleteAll());
        Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);
        Assert.True(Exists(a.Id) && Exists(manager.Id));

        // 候选集不含管理员（租户 t1 部门 8）：只删该部门，其他租户同部门成员不受影响
        var rs = Create($"?tenantId={t1.Id}&departmentId=8").DeleteAll();
        Assert.Equal(0, rs.Code);
        Assert.False(Exists(b.Id));
        Assert.True(Exists(a.Id) && Exists(manager.Id) && Exists(other.Id));
    }
    #endregion

    #region 停用与更新
    [Fact(DisplayName = "公开批量禁用：混选管理员时整体拒绝，普通成员仍启用")]
    public void DisableSelect_Action_IsAtomic()
    {
        AdminMode();
        var managerId = _salt + 40;
        var tenant = CreateTenant(managerId);
        var manager = AddMember(tenant.Id, managerId);
        var member = AddMember(tenant.Id, managerId + 1);

        var rs = Create($"?keys={member.Id},{manager.Id}").DisableSelect();
        Assert.Equal(CubeCode.ParamError.ToInt(), rs.Code);
        Assert.True(TenantUser.FindByKey(member.Id)!.Enable);
        Assert.True(TenantUser.FindByKey(manager.Id)!.Enable);

        rs = Create($"?keys={member.Id}").DisableSelect();
        Assert.Equal(0, rs.Code);
        Assert.Equal(1, rs.Data);
        Assert.False(TenantUser.FindByKey(member.Id)!.Enable);
    }

    private static async Task<Int32> UpdateAsync(TenantUser row, String json, TenantUserModel model)
        => (await Create(body: json).Update(row.Id + "", model)).Code;

    [Fact(DisplayName = "公开更新动作：管理员不得改绑用户/租户或停用，其他字段与普通成员放行")]
    public async Task Update_Action_ProtectsTenantManager()
    {
        AdminMode();
        var managerId = _salt + 50;
        var t1 = CreateTenant(managerId);
        var t2 = CreateTenant();
        var manager = AddMember(t1.Id, managerId);
        var member = AddMember(t1.Id, managerId + 1);
        var bad = CubeCode.ParamError.ToInt();

        // 同时改 UserId 和 Enable
        Assert.Equal(bad, await UpdateAsync(manager, $"{{\"userId\":{_salt + 99},\"enable\":false}}", new TenantUserModel { Id = manager.Id, UserId = _salt + 99, Enable = false }));

        // 仅改 UserId
        Assert.Equal(bad, await UpdateAsync(manager, $"{{\"userId\":{_salt + 99}}}", new TenantUserModel { Id = manager.Id, UserId = _salt + 99 }));

        // 仅改 TenantId
        Assert.Equal(bad, await UpdateAsync(manager, $"{{\"tenantId\":{t2.Id}}}", new TenantUserModel { Id = manager.Id, TenantId = t2.Id }));

        // 仅停用
        Assert.Equal(bad, await UpdateAsync(manager, "{\"enable\":false}", new TenantUserModel { Id = manager.Id, Enable = false }));

        var db = TenantUser.FindByKey(manager.Id)!;
        Assert.Equal(managerId, db.UserId);
        Assert.Equal(t1.Id, db.TenantId);
        Assert.True(db.Enable);

        // 仅改其他字段放行
        Assert.Equal(0, await UpdateAsync(manager, "{\"remark\":\"只改备注\"}", new TenantUserModel { Id = manager.Id, Remark = "只改备注" }));
        Assert.Equal("只改备注", TenantUser.FindByKey(manager.Id)!.Remark);

        // 普通成员停用放行
        Assert.Equal(0, await UpdateAsync(member, "{\"enable\":false}", new TenantUserModel { Id = member.Id, Enable = false }));
        Assert.False(TenantUser.FindByKey(member.Id)!.Enable);

        // 已被停用的管理员改为启用放行
        var stale = TenantUser.FindByKey(manager.Id)!;
        stale.Enable = false;
        stale.Update();
        Assert.Equal(0, await UpdateAsync(manager, "{\"enable\":true}", new TenantUserModel { Id = manager.Id, Enable = true }));
        Assert.True(TenantUser.FindByKey(manager.Id)!.Enable);
    }
    #endregion

    #region 导入
    private static IFormFile Csv(String content)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", "members.csv") { Headers = new HeaderDictionary(), ContentType = "text/csv" };
    }

    [Fact(DisplayName = "公开导入动作：合并导入不得改绑、停用管理员，其他变更放行")]
    public void Import_Action_ProtectsTenantManager()
    {
        AdminMode();
        var managerId = _salt + 60;
        var tenant = CreateTenant(managerId);
        var manager = AddMember(tenant.Id, managerId);
        var member = AddMember(tenant.Id, managerId + 1);

        // 按主键停用管理员
        Assert.Throws<ApiException>(() => Create().Import(Csv($"Id,Enable\r\n{manager.Id},false\r\n")));
        // 按主键改绑管理员
        Assert.Throws<ApiException>(() => Create().Import(Csv($"Id,UserId\r\n{manager.Id},{_salt + 99}\r\n")));
        // 按租户+用户唯一键命中管理员并停用
        Assert.Throws<ApiException>(() => Create().Import(Csv($"TenantId,UserId,Enable\r\n{tenant.Id},{managerId},false\r\n")));
        // 同批次里普通成员的变更也不会被保存
        Assert.Throws<ApiException>(() => Create().Import(Csv($"Id,Remark,Enable\r\n{member.Id},批次内,true\r\n{manager.Id},批次内,false\r\n")));

        var db = TenantUser.FindByKey(manager.Id)!;
        Assert.Equal(managerId, db.UserId);
        Assert.True(db.Enable);
        Assert.NotEqual("批次内", TenantUser.FindByKey(member.Id)!.Remark);

        // 只改备注与普通成员停用放行
        Create().Import(Csv($"Id,Remark\r\n{manager.Id},管理员备注\r\n"));
        Assert.Equal("管理员备注", TenantUser.FindByKey(manager.Id)!.Remark);

        Create().Import(Csv($"Id,Enable\r\n{member.Id},false\r\n"));
        Assert.False(TenantUser.FindByKey(member.Id)!.Enable);
    }
    #endregion

    #region 新增
    [Fact(DisplayName = "新增成员：管理后台模式路由 tenantId 与表单租户不一致被拒，缺省取路由租户")]
    public void Insert_AdminMode_RouteTenantMustMatch()
    {
        var t1 = CreateTenant();
        var t2 = CreateTenant();

        AdminMode();

        var mismatch = Create($"?tenantId={t1.Id}");
        var ex = Assert.Throws<ApiException>(() => mismatch.CallValid(new TenantUser { TenantId = t2.Id, UserId = _salt + 70 }, DataObjectMethodType.Insert, true));
        Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);

        var fill = new TenantUser { UserId = _salt + 71 };
        Assert.True(Create($"?tenantId={t1.Id}").CallValid(fill, DataObjectMethodType.Insert, true));
        Assert.Equal(t1.Id, fill.TenantId);

        var same = new TenantUser { TenantId = t1.Id, UserId = _salt + 72 };
        Assert.True(Create($"?tenantId={t1.Id}").CallValid(same, DataObjectMethodType.Insert, true));
        Assert.Equal(t1.Id, same.TenantId);
    }

    [Fact(DisplayName = "新增成员：租户模式不能通过表单或查询改写到其他租户")]
    public void Insert_TenantMode_CannotCrossTenant()
    {
        var t1 = CreateTenant();
        var t2 = CreateTenant();

        using var __tenant_461 = FilterScope.EnterTenant(t1.Id);

        // 表单带其他租户
        Assert.Throws<NoPermissionException>(() => Create().CallValid(new TenantUser { TenantId = t2.Id, UserId = _salt + 80 }, DataObjectMethodType.Insert, true));

        // 请求头解析出的租户与查询参数不一致
        Assert.Throws<ApiException>(() => Create($"?tenantId={t2.Id}").CallValid(new TenantUser { UserId = _salt + 81 }, DataObjectMethodType.Insert, true));

        // 未带租户时补齐为当前租户；查询参数一致时放行
        var e1 = new TenantUser { UserId = _salt + 82 };
        Assert.True(Create().CallValid(e1, DataObjectMethodType.Insert, true));
        Assert.Equal(t1.Id, e1.TenantId);

        var e2 = new TenantUser { TenantId = t1.Id, UserId = _salt + 83 };
        Assert.True(Create($"?tenantId={t1.Id}").CallValid(e2, DataObjectMethodType.Insert, true));
        Assert.Equal(t1.Id, e2.TenantId);
    }
    #endregion

    #region 按手机号/邮箱添加
    [Fact(DisplayName = "按手机/邮箱添加：已有用户直接关联，待加入记录不被误判为已绑定")]
    public void AddMember_ExistingUser_IsLinked()
    {
        AdminMode();
        var tenant = CreateTenant();
        var mobile = "139" + (_salt % 100000000).ToString("D8");
        var user = new XCode.Membership.User { Name = "m" + Guid.NewGuid().ToString("N")[..8], Mobile = mobile, Enable = true };
        user.Insert();

        var controller = Create();
        var rs = controller.AddMember(tenant.Id, 0, null, mobile, null);
        Assert.StartsWith("{\"code\":0", JsonText(rs));

        var tu = TenantUser.FindByTenantIdAndUserId(tenant.Id, user.Id);
        Assert.NotNull(tu);
        Assert.True(tu!.Enable);
        tenant.Delete();
        user.Delete();
    }

    [Fact(DisplayName = "按手机/邮箱添加：加入方式为仅已有用户时，未注册手机号直接报错且不落库")]
    public void AddMember_ExistingOnly_RejectsUnknown()
    {
        AdminMode();
        var tenant = CreateTenant();
        var origin = CubeSetting.Current.TenantJoinMode;
        CubeSetting.Current.TenantJoinMode = TenantJoinModes.ExistingOnly;
        try
        {
            var mobile = "137" + (_salt % 100000000).ToString("D8");
            var ex = Assert.Throws<InvalidOperationException>(() => Create().AddMember(tenant.Id, 0, null, mobile, null));
            Assert.Contains("does not belong", ex.Message);
            Assert.Empty(TenantUser.FindAll(TenantUser._.TenantId == tenant.Id));
        }
        finally
        {
            CubeSetting.Current.TenantJoinMode = origin;
        }
    }

    [Fact(DisplayName = "按手机/邮箱添加：需要同意时落待同意记录，用户登录后自动回填为正式成员")]
    public void AddMember_Consent_CreatesPendingThenAccepts()
    {
        AdminMode();
        var tenant = CreateTenant();
        var origin = CubeSetting.Current.TenantJoinMode;
        CubeSetting.Current.TenantJoinMode = TenantJoinModes.Consent;
        try
        {
            var mobile = "136" + (_salt % 100000000).ToString("D8");
            var rs = Create().AddMember(tenant.Id, 0, null, mobile, null);
            Assert.Contains("pending", JsonText(rs), StringComparison.OrdinalIgnoreCase);

            var pending = TenantUser.FindAll(TenantUser._.TenantId == tenant.Id).FirstOrDefault(e => e.UserId == 0);
            Assert.NotNull(pending);

            // 用户注册并用同一手机号登录后，待同意记录被认领
            var user = new XCode.Membership.User { Name = "c" + Guid.NewGuid().ToString("N")[..8], Mobile = mobile, Enable = true };
            user.Insert();
            var accepted = TenantJoinHelper.AcceptPending(user, "127.0.0.1");
            Assert.Equal(1, accepted);
            var joined = TenantUser.FindByTenantIdAndUserId(tenant.Id, user.Id);
            Assert.NotNull(joined);
            Assert.True(joined!.Enable);
            Assert.Equal(mobile, joined.InviteKey);

            // 先删成员关系再删用户，避免触发“必须保留至少一个可用账号”的保护
            joined.Delete();
            TenantUser.FindAll(TenantUser._.TenantId == tenant.Id).Delete();
            if (XCode.Membership.User.FindCount() > 1) user.Delete();
        }
        finally
        {
            CubeSetting.Current.TenantJoinMode = origin;
        }
    }
    #endregion
}
