using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NewLife.Collections;
using NewLife.Cube.Areas.Admin.Controllers;
using NewLife.Cube.Models;
using NewLife.Cube.Tests.Membership;
using NewLife.Cube.WebMiddleware;
using NewLife.Common;
using NewLife.IO;
using NewLife.Serialization;
using NewLife.Web;
using XCode;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>
/// DATA-9 数据导入测试。覆盖 CSV/JSON 解析（表头映射、注释行跳过、空行跳过、未知列写入扩展数据、非法 JSON 拒绝）、
/// 导入动作按扩展名分发，以及批量写入策略（空表批量插入、按主键合并更新）。
/// </summary>
[Collection("TenantAuth")]
public class ImportControllerTests
{
    private readonly TenantAuthFixture _fx;

    /// <summary>实例化</summary>
    /// <param name="fixture">多租户认证夹具。复用其 SQLite 库</param>
    public ImportControllerTests(TenantAuthFixture fixture) => _fx = fixture;

    #region 测试实体与控制器
    /// <summary>导入测试实体。手写实体，解析阶段不访问数据库</summary>
    [BindTable("ImportTestEntity", "导入测试实体", ConnName = "Test")]
    private class ImportTestEntity : Entity<ImportTestEntity>
    {
        private Int32 _Id;
        /// <summary>编号</summary>
        [DisplayName("编号")]
        [DataObjectField(true, true, false, 0)]
        public Int32 Id { get => _Id; set { if (OnPropertyChanging("Id", value)) { _Id = value; OnPropertyChanged("Id"); } } }

        private String _Name = null!;
        /// <summary>名称</summary>
        [DisplayName("名称")]
        [DataObjectField(false, false, false, 50)]
        public String Name { get => _Name; set { if (OnPropertyChanging("Name", value)) { _Name = value; OnPropertyChanged("Name"); } } }

        private Decimal _Amount;
        /// <summary>金额</summary>
        [DisplayName("金额")]
        [DataObjectField(false, false, false, 0)]
        public Decimal Amount { get => _Amount; set { if (OnPropertyChanging("Amount", value)) { _Amount = value; OnPropertyChanged("Amount"); } } }

        private Boolean _Enable;
        /// <summary>启用</summary>
        [DisplayName("启用")]
        [DataObjectField(false, false, false, 0)]
        public Boolean Enable { get => _Enable; set { if (OnPropertyChanging("Enable", value)) { _Enable = value; OnPropertyChanged("Enable"); } } }

        /// <summary>索引器重写：按字段名读写私有字段</summary>
        public override Object? this[String name]
        {
            get => name switch
            {
                "Id" => _Id,
                "Name" => _Name,
                "Amount" => _Amount,
                "Enable" => _Enable,
                _ => base[name],
            };
            set
            {
                switch (name)
                {
                    case "Id": Id = value.ToInt(); break;
                    case "Name": Name = value + ""; break;
                    case "Amount": Amount = value.ToDecimal(); break;
                    case "Enable": Enable = value.ToBoolean(); break;
                    default: base[name] = value; break;
                }
            }
        }
    }

    /// <summary>导入测试控制器。OnImport 记录解析结果，不落库</summary>
    private class ImportTestController : EntityController<ImportTestEntity>
    {
        /// <summary>解析出来的实体</summary>
        public List<IEntity> Captured { get; } = [];

        /// <summary>最近一次导入上下文</summary>
        public ImportContext? Context { get; private set; }

        protected override Int32 OnImport(IEntityFactory factory, IList<IEntity> list, ImportContext context)
        {
            Captured.AddRange(list);
            Context = context;

            return list.Count;
        }

        /// <summary>测试环境无 HttpContext，重写分页获取避免空引用</summary>
        protected override Pager GetCachePager() => null!;

        /// <summary>测试环境无日志上下文，重写日志为空实现</summary>
        protected override void WriteLog(String action, Boolean success, String remark) { }

        public Int32 TestImportCsv(String name, Stream stream) => ImportCsv(name, stream, Factory, null!);

        public Int32 TestImportJson(String name, Stream stream) => ImportJson(name, stream, Factory, null!);

        /// <summary>暴露受保护的上传校验，供体积与类型校验用例使用</summary>
        public Boolean TestValidateUpload(IFormFile file, out String error) => ValidateUploadFile(file, out error);
    }

    /// <summary>参数导入控制器。直接使用字典参数实体落库</summary>
    private class ParameterImportController : EntityController<Parameter>
    {
        protected override Pager GetCachePager() => null!;

        protected override void WriteLog(String action, Boolean success, String remark) { }

        public Int32 TestOnImport(IList<IEntity> list, ImportContext context) => OnImport(Factory, list, context);
    }

    private class UserImportController() : UserController(null!, null!, null!, null!)
    {
        protected override Pager GetCachePager() => null!;

        protected override void WriteLog(String action, Boolean success, String remark) { }

        public ImportReport Report => LastImportReport;
    }
    #endregion

    #region 辅助
    private static ImportTestController CreateController()
    {
        var old = PageSetting.Global.OrderByKey;
        try
        {
            PageSetting.Global.OrderByKey = false;

            var controller = new ImportTestController();
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            return controller;
        }
        finally
        {
            PageSetting.Global.OrderByKey = old;
        }
    }

    private static ParameterImportController CreateParameterController()
    {
        var old = PageSetting.Global.OrderByKey;
        try
        {
            PageSetting.Global.OrderByKey = false;

            var controller = new ParameterImportController();
            controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };

            return controller;
        }
        finally
        {
            PageSetting.Global.OrderByKey = old;
        }
    }

    private static MemoryStream ToStream(String text) => new(Encoding.UTF8.GetBytes(text));

    private static FormFile ToFormFile(Stream stream, String fileName)
    {
        var file = new FormFile(stream, 0, stream.Length, "file", fileName) { Headers = new HeaderDictionary() };
        file.Headers["Content-Type"] = "application/octet-stream";

        return file;
    }

    private static String Unique(String prefix) => prefix + "_" + Guid.NewGuid().ToString("N")[..8];
    #endregion

    #region CSV 解析
    [Fact(DisplayName = "导入Csv_表头按字段映射且空行跳过")]
    public void ImportCsv_MapsHeadersAndSkipsBlankRows()
    {
        var ctrl = CreateController();
        var csv = "Name,Amount,Enable,Extra\r\n张三,12.5,1,x\r\n,,,\r\n李四,20,0,y\r\n";

        var rs = ctrl.TestImportCsv("data.csv", ToStream(csv));

        Assert.Equal(2, rs);
        Assert.Equal(2, ctrl.Captured.Count);

        var first = (ImportTestEntity)ctrl.Captured[0];
        Assert.Equal("张三", first.Name);
        Assert.Equal(12.5m, first.Amount);
        Assert.True(first.Enable);
        // 未匹配到字段的列写入扩展数据，不丢弃
        Assert.Equal("x", first["Extra"]);

        var second = (ImportTestEntity)ctrl.Captured[1];
        Assert.Equal("李四", second.Name);
        Assert.Equal(20m, second.Amount);
        Assert.False(second.Enable);

        // 表头映射信息进入上下文
        Assert.Contains("Name", ctrl.Context!.Headers);
        Assert.Equal(4, ctrl.Context.Fields.Length);
    }

    [Fact(DisplayName = "导入Csv_首行说明文字被跳过并继续识别表头")]
    public void ImportCsv_SkipsCommentRowBeforeHeader()
    {
        var ctrl = CreateController();
        var csv = "说明：本文件由系统导出\r\nName,Amount\r\n张三,1.5\r\n";

        var rs = ctrl.TestImportCsv("data.csv", ToStream(csv));

        Assert.Equal(1, rs);
        var entity = (ImportTestEntity)ctrl.Captured.Single();
        Assert.Equal("张三", entity.Name);
        Assert.Equal(1.5m, entity.Amount);
    }
    #endregion

    #region JSON 解析
    [Fact(DisplayName = "导入Json_数组逐项映射且非对象元素跳过")]
    public void ImportJson_MapsArrayItems()
    {
        var ctrl = CreateController();
        var json = """[{"Name":"张三","Amount":12.5},{"Name":"李四","Enable":true},"标量"]""";

        var rs = ctrl.TestImportJson("data.json", ToStream(json));

        Assert.Equal(2, rs);
        Assert.Equal(2, ctrl.Captured.Count);
        Assert.Equal("张三", ((ImportTestEntity)ctrl.Captured[0]).Name);
        Assert.Equal(12.5m, ((ImportTestEntity)ctrl.Captured[0]).Amount);
        Assert.True(((ImportTestEntity)ctrl.Captured[1]).Enable);
    }

    [Fact(DisplayName = "导入Json_根节点非数组时拒绝")]
    public void ImportJson_NonArrayRoot_Throws()
    {
        var ctrl = CreateController();

        Assert.Throws<XException>(() => ctrl.TestImportJson("data.json", ToStream("""{"Name":"张三"}""")));
    }
    #endregion

    #region 导入动作分发
    [Fact(DisplayName = "导入动作_Csv按扩展名分发成功")]
    public void Import_CsvFile_Dispatches()
    {
        var ctrl = CreateController();
        using var ms = ToStream("Name,Amount\r\n张三,3.5\r\n");
        var file = ToFormFile(ms, "data.csv");

        var rs = ctrl.Import(file);

        var result = Assert.IsType<ContentResult>(rs);
        var json = new JsonParser(result.Content!).Decode() as IDictionary<String, Object>;
        Assert.NotNull(json);
        Assert.Equal(0, json!["code"].ToInt());
        Assert.Single(ctrl.Captured);
    }

    [Fact(DisplayName = "导入动作_不支持的扩展名被拒绝")]
    public void Import_UnsupportedExtension_Throws()
    {
        var ctrl = CreateController();
        using var ms = ToStream("Name\r\n张三\r\n");
        var file = ToFormFile(ms, "data.txt");

        // 不支持的扩展名与解析失败统一归为客户端参数错误，不把内部异常细节暴露给前端
        var ex = Assert.Throws<NewLife.Remoting.ApiException>(() => ctrl.Import(file));
        Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);
        Assert.Empty(ctrl.Captured);
    }

    [Fact(DisplayName = "导入动作_空文件被拒绝")]
    public void Import_EmptyFile_Throws()
    {
        var ctrl = CreateController();
        using var ms = new MemoryStream();
        var file = ToFormFile(ms, "data.csv");

        Assert.Throws<ArgumentNullException>(() => ctrl.Import(file));
    }

    [Fact(DisplayName = "导入动作_超过体积上限被拒绝")]
    public void Import_OversizeFile_Rejected()
    {
        var prev = CubeSetting.Current.UploadMaxSize;
        CubeSetting.Current.UploadMaxSize = 20;
        try
        {
            var ctrl = CreateController();
            using var ms = ToStream("Name\r\n张三\r\n");
            var file = new FormFile(ms, 0, 21L * 1024 * 1024, "file", "data.csv") { Headers = new HeaderDictionary() };

            var rs = ctrl.Import(file);

            var result = Assert.IsType<ContentResult>(rs);
            var json = new JsonParser(result.Content!).Decode() as IDictionary<String, Object>;
            Assert.NotNull(json);
            Assert.Equal(CubeCode.ParamError.ToInt(), json!["code"].ToInt());
            Assert.Empty(ctrl.Captured);
        }
        finally
        {
            CubeSetting.Current.UploadMaxSize = prev;
        }
    }

    [Fact(DisplayName = "附件上传_危险扩展名与超大文件被拒绝")]
    public void ValidateUpload_RejectsDangerousExtensionAndOversize()
    {
        var prev = CubeSetting.Current.UploadMaxSize;
        CubeSetting.Current.UploadMaxSize = 20;
        try
        {
            var ctrl = CreateController();

            using var ms1 = ToStream("x");
            var exe = ToFormFile(ms1, "payload.exe");
            Assert.False(ctrl.TestValidateUpload(exe, out var error1));
            Assert.False(error1.IsNullOrEmpty());

            using var ms2 = ToStream("x");
            var big = new FormFile(ms2, 0, 21L * 1024 * 1024, "file", "data.csv") { Headers = new HeaderDictionary() };
            Assert.False(ctrl.TestValidateUpload(big, out var error2));
            Assert.Contains("MB", error2);

            using var ms3 = ToStream("x");
            var ok = ToFormFile(ms3, "data.csv");
            Assert.True(ctrl.TestValidateUpload(ok, out _));
        }
        finally
        {
            CubeSetting.Current.UploadMaxSize = prev;
        }
    }
    #endregion

    [Fact(DisplayName = "通用导入无法识别任何表头时列出文件中的列名")]
    public void ImportCsv_ReportsUnrecognizedHeader()
    {
        var ctrl = CreateController();
        using var stream = ToStream("UnknownTitle,UnknownValue\r\nvalue,123\r\n");

        var ex = Assert.Throws<NewLife.Remoting.ApiException>(() => ctrl.Import(ToFormFile(stream, "data.csv")));

        Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);
        Assert.Contains("UnknownTitle", ex.Message);
        Assert.Contains("UnknownValue", ex.Message);
        Assert.Empty(ctrl.Captured);
    }

    [Theory(DisplayName = "用户导入明确指出缺少和多余的列")]
    [InlineData(".xlsx", "昵称", "所属部门拼错", true)]
    [InlineData(".csv", "Name", "所属部门拼错", false)]
    [InlineData(".csv", "昵称", null, true)]
    [InlineData(".csv", "账号拼错", "所属部门拼错", true)]
    public void ImportUsers_ReportsHeaderMismatch(String extension, String firstHeader, String? extraHeader, Boolean missingName)
    {
        var headers = extraHeader == null ? new[] { firstHeader } : [firstHeader, extraHeader];
        var values = headers.Select(_ => Unique("header")).ToArray();
        using var stream = new MemoryStream();
        using var writer = extension == ".xlsx" ? new ExcelWriter(stream) : null;
        if (writer != null)
        {
            writer.WriteHeader("Users", headers);
            writer.WriteRows("Users", [values]);
            writer.Save();
        }
        else
        {
            var csv = String.Join(",", headers) + "\r\n" + String.Join(",", values) + "\r\n";
            stream.Write(Encoding.UTF8.GetBytes(csv));
        }

        var previousContext = _fx.Accessor.HttpContext;
        var http = _fx.CreateContext();
        var ctrl = new UserImportController { ControllerContext = new ControllerContext { HttpContext = http } };
        var previousCulture = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");
            stream.Position = 0;
            var ex = Assert.Throws<NewLife.Remoting.ApiException>(() => ctrl.Import(ToFormFile(stream, "users" + extension)));

            Assert.Equal(CubeCode.ParamError.ToInt(), ex.Code);
            Assert.Contains($"[users{extension}] 表头不匹配", ex.Message);
            Assert.Equal(missingName, ex.Message.Contains("缺少必需列：名称 (Name)", StringComparison.Ordinal));
            Assert.Equal(extraHeader != null, ex.Message.Contains("多余或无法识别的列", StringComparison.Ordinal));
            if (extraHeader != null) Assert.Contains(extraHeader, ex.Message);
            if (firstHeader == "账号拼错") Assert.Contains(firstHeader, ex.Message);
            Assert.Equal(0, ctrl.Report.Success);
        }
        finally
        {
            Localization.Culture = previousCulture;
            _fx.Accessor.HttpContext = previousContext;
        }
    }

    [Fact(DisplayName = "导入没有变更的账号时明确说明已读取数据但未写入")]
    public void ImportUsers_UnchangedAccountReportsNoWrites()
    {
        var accountName = Unique("unchanged");
        var account = new User { Name = accountName, RoleId = _fx.AdminUser.RoleId, Enable = true };
        account.Insert();
        using var stream = ToStream($"名称\r\n{accountName}\r\n");
        var previousContext = _fx.Accessor.HttpContext;
        var http = _fx.CreateContext();
        var previousCulture = Localization.Culture;
        var ctrl = new UserImportController { ControllerContext = new ControllerContext { HttpContext = http } };
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");
            _fx.Provider.Current = account;
            using var scope = FilterScope.EnterDataScope(DataScopeMiddleware.CreateHostScope(account));
            var result = Assert.IsType<ContentResult>(ctrl.Import(ToFormFile(stream, "users.csv")));
            var json = Assert.IsAssignableFrom<IDictionary<String, Object>>(new JsonParser(result.Content!).Decode());

            Assert.Equal("已读取[users.csv]中的1行数据，现有记录未变更。", json["message"]);
            Assert.Equal(1, ctrl.Report.Total);
            Assert.Equal(0, ctrl.Report.Success);
            Assert.Equal(1, ctrl.Report.Unchanged);
            Assert.Equal(1, ctrl.Report.NotWritten);
            Assert.Empty(ctrl.Report.Errors);
        }
        finally
        {
            Localization.Culture = previousCulture;
            _fx.Accessor.HttpContext = previousContext;
        }
    }

    #region 写入策略
    [Fact(DisplayName = "导入用户 Excel 时分别更新已有账号和新增其它账号")]
    public void ImportExcel_MergesUsersByName()
    {
        var roleId = _fx.AdminUser.RoleId;
        var accountName = Unique("account");
        var account = new User { Name = accountName, DisplayName = "原昵称", RoleId = roleId, Enable = true };
        account.Insert();

        var newName = Unique("imported");
        using var stream = new MemoryStream();
        using var writer = new ExcelWriter(stream);
        writer.WriteHeader("Users", ["昵称", "Name", "角色", "启用", "更新用户"]);
        writer.WriteRows("Users", new Object[][]
        {
            ["已更新", accountName, roleId, true, account.Id],
            ["新用户", newName, roleId, true, account.Id],
        });
        writer.Save();
        stream.Position = 0;

        var previousContext = _fx.Accessor.HttpContext;
        var http = _fx.CreateContext();
        var ctrl = new UserImportController { ControllerContext = new ControllerContext { HttpContext = http } };
        try
        {
            _fx.Provider.Current = account;
            using var scope = FilterScope.EnterDataScope(DataScopeMiddleware.CreateHostScope(account));
            ctrl.Import(ToFormFile(stream, "users.xlsx"));
        }
        finally
        {
            _fx.Accessor.HttpContext = previousContext;
        }

        Assert.Empty(ctrl.Report.Errors);
        Assert.Equal(2, ctrl.Report.Success);
        var updated = Assert.IsType<User>(User.FindByIdFromDatabase(account.Id));
        Assert.Equal(accountName, updated.Name);
        Assert.Equal("已更新", updated.DisplayName);
        var inserted = Assert.IsType<User>(User.FindByName(newName));
        Assert.NotEqual(account.Id, inserted.Id);
        Assert.Equal("新用户", inserted.DisplayName);
    }

    [Fact(DisplayName = "用户导入定位真实工作表行号与列名，并保存其余有效行")]
    public void ImportExcel_ReportsPhysicalRowAndKeepsValidRows()
    {
        var existing = new User { Name = Unique("keep"), RoleId = _fx.AdminUser.RoleId, Enable = true };
        existing.Insert();
        var good = Unique("good");
        var bad = Unique("bad");
        const String sheet = "用户工作表";
        using var stream = new MemoryStream();
        using var writer = new ExcelWriter(stream);
        writer.WriteHeader(sheet, ["说明：请填写名称和启用状态"]);
        writer.WriteRows(sheet, new Object[][]
        {
            ["名称", "启用", "角色"],
            [existing.Name, true, existing.RoleId],
            [],
            [good, true, existing.RoleId],
            [],
            [bad, "bad-boolean", existing.RoleId],
        });
        writer.Save();
        stream.Position = 0;

        var previousContext = _fx.Accessor.HttpContext;
        var previousCulture = Localization.Culture;
        var http = _fx.CreateContext();
        var ctrl = new UserImportController { ControllerContext = new ControllerContext { HttpContext = http } };
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-Hans");
            _fx.Provider.Current = _fx.AdminUser;
            using var scope = FilterScope.EnterDataScope(DataScopeMiddleware.CreateHostScope(_fx.AdminUser));
            ctrl.Import(ToFormFile(stream, "users.xlsx"));
        }
        finally
        {
            Localization.Culture = previousCulture;
            _fx.Accessor.HttpContext = previousContext;
        }

        Assert.Equal(3, ctrl.Report.Total);
        Assert.Equal(1, ctrl.Report.Success);
        Assert.Equal(1, ctrl.Report.Failed);
        Assert.Equal(1, ctrl.Report.Unchanged);
        Assert.Equal(2, ctrl.Report.NotWritten);
        var error = Assert.Single(ctrl.Report.Errors);
        Assert.Equal(7, error.Row);
        Assert.Equal(sheet, error.Sheet);
        Assert.Equal("启用", error.Column);
        Assert.Equal("值不是有效的布尔值", error.Message);
        Assert.NotNull(User.FindByName(good));
        Assert.Null(User.FindByName(bad));
    }

    [Fact(DisplayName = "导入落库_空表批量插入")]
    public void OnImport_AutoMode_EmptyTable_BatchInserts()
    {
        var category = Unique("Imp");
        var ctrl = CreateParameterController();
        var list = new List<IEntity>
        {
            new Parameter { Category = category, Name = "A", Value = "1", Enable = true },
            new Parameter { Category = category, Name = "B", Value = "2", Enable = true },
        };
        var context = new ImportContext { Name = "data.csv", Mode = ImportMode.Auto, TotalCount = 0 };

        var rs = ctrl.TestOnImport(list, context);

        Assert.Equal(2, rs);
        Assert.Equal(2, Parameter.FindCountByCategory(category));
    }

    [Fact(DisplayName = "导入落库_按主键合并更新已有数据")]
    public void OnImport_MergeMode_UpdatesByPrimaryKey()
    {
        var category = Unique("Imp");
        var origin = Parameter.GetOrAdd(_fx.LegacyUser.Id, category, "Key", "旧值");
        Assert.True(origin.Id > 0);

        var ctrl = CreateParameterController();
        var list = new List<IEntity>
        {
            new Parameter { Id = origin.Id, Category = category, Name = "Key", Value = "新值", Enable = true },
        };
        // 表头中的扩展列没有对应的实体字段，合并应保留 Value 的更新。
        var context = new ImportContext
        {
            Name = "data.csv",
            Mode = ImportMode.Merge,
            TotalCount = 1,
            Fields = [Parameter.Meta.Factory.Fields.Single(field => field.Name == nameof(Parameter.Value)), null!],
        };

        var rs = ctrl.TestOnImport(list, context);

        Assert.Equal(1, rs);
        var found = Parameter.FindByKey(origin.Id);
        Assert.NotNull(found);
        Assert.Equal("新值", found!.Value);
        // 合并而不是新增
        Assert.Equal(1, Parameter.FindCountByCategory(category));
    }
    #endregion
}

