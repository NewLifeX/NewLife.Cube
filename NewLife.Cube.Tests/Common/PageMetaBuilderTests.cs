using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NewLife.Cube.ViewModels;
using XCode.Membership;
using Xunit;

namespace NewLife.Cube.Tests.Common;

/// <summary>meta 视图构建测试</summary>
[Collection("ConfigLocalization")]
public class PageMetaBuilderTests
{
    #region 辅助
    private static ListField List(String name, String display) => new() { Name = name, DisplayName = display, Type = typeof(String) };

    private static FormField Form(String name, String display) => new() { Name = name, DisplayName = display, Type = typeof(String) };

    private static FormField WriteOnlyForm(String name, String display) => new() { Name = name, DisplayName = display, Type = typeof(String), ItemType = "password" };

    private static SearchField Search(String name, String display) => new() { Name = name, DisplayName = display, Type = typeof(String) };
    #endregion

    [Fact(DisplayName = "字段数组保留 name 并标记虚拟字段")]
    public void BuildFields_KeepsNameAndVirtual()
    {
        var fields = PageMetaBuilder.BuildFields([List("Name", "姓名"), List("DetailLink", "明细")]);

        Assert.Equal(2, fields.Count);
        Assert.Equal("Name", fields[0]["name"]);
        Assert.Equal("姓名", fields[0]["displayName"]);
        Assert.Equal(true, fields[0]["virtual"]);
    }

    [Fact(DisplayName = "搜索项把 Q 收敛为 keyword")]
    public void BuildSearch_ConvertsQToKeyword()
    {
        var items = PageMetaBuilder.BuildSearch([Search("Q", "关键字"), Search("Name", "姓名")]);

        Assert.Equal("q", items[0]["name"]);
        Assert.Equal("keyword", items[0]["kind"]);
        Assert.Equal("Name", items[1]["name"]);
        Assert.False(items[1].ContainsKey("kind"));
    }

    /// <summary>验证显式必填配置优先于默认规则，且保留实体可空性</summary>
    [Fact]
    public void BuildFields_FormRequiredUsesOverrideBeforeDefaults()
    {
        var fields = new FormField[]
        {
            new() { Name = "Age", Type = typeof(Int32), Required = false },
            new() { Name = "Name", Type = typeof(String), Nullable = true, Required = true },
            new() { Name = "Section", Type = typeof(Int32) },
            new() { Name = "Remark", Type = typeof(String), Nullable = true },
            new() { Name = "Enabled", Type = typeof(Boolean) },
            new() { Name = "UpdateUserID", Type = typeof(Int32), Required = true },
            new() { Name = "Code", Type = typeof(String), ReadOnly = true, Required = true },
            new() { Name = "RoleName", Type = typeof(String), MapField = "RoleId" },
        };

        var result = PageMetaBuilder.BuildFields(fields, form: true);

        Assert.Equal(new[] { false, true, true, false, false, true, false, false },
            result.Select(field => Assert.IsType<Boolean>(field["required"])));
        Assert.False(fields[0].Nullable);
        Assert.True(fields[1].Nullable);
    }

    /// <summary>验证审计字段默认选填且只匹配完整名称</summary>
    /// <param name="name">审计字段名</param>
    /// <param name="type">字段数据类型</param>
    [Theory]
    [InlineData("CreateUserId", typeof(Int32))]
    [InlineData("CreateUser", typeof(String))]
    [InlineData("CreateUserName", typeof(String))]
    [InlineData("CreateTime", typeof(DateTime))]
    [InlineData("CreateIP", typeof(String))]
    [InlineData("updateuserid", typeof(Int32))]
    [InlineData("UpdateUser", typeof(String))]
    [InlineData("UpdateUserName", typeof(String))]
    [InlineData("UpdateTime", typeof(DateTime))]
    [InlineData("UpdateIP", typeof(String))]
    public void BuildFields_AuditFieldsDefaultToOptional(String name, Type type)
    {
        var field = new FormField { Name = name, Type = type, Nullable = false };
        var businessField = new FormField { Name = "CreateIPReceiverPhone", Type = typeof(String), Nullable = false };

        var result = PageMetaBuilder.BuildFields([field, businessField], form: true);

        Assert.False(Assert.IsType<Boolean>(result[0]["required"]));
        Assert.True(Assert.IsType<Boolean>(result[1]["required"]));
    }

    /// <summary>验证实际回退为只读展示的控件不要求填写</summary>
    [Fact]
    public void BuildFields_FormRequiredSkipsControlsThatFallBackToReadOnly()
    {
        var fields = new FormField[]
        {
            new() { Name = "Token", Type = typeof(Guid), ItemType = "text" },
            new() { Name = "OwnerName", Type = typeof(String), MapField = "OwnerCode", MapTypeName = "String", ReadOnly = true, Required = true },
            new() { Name = "OwnerNameWithLov", Type = typeof(String), MapField = "OwnerCode", MapTypeName = "String", ReadOnly = true, Required = true, LovCode = "Owner.Options" },
        };

        var result = PageMetaBuilder.BuildFields(fields, form: true);

        Assert.Equal(new[] { false, false, true }, result.Select(field => Assert.IsType<Boolean>(field["required"])));
    }

    [Fact(DisplayName = "主时间字段收敛为 dtStart/dtEnd 区间并保留显示名")]
    public void BuildSearch_ConvertsMasterTimeToRange()
    {
        var master = User.Meta.Factory.MasterTime;
        Assert.NotNull(master);
        var search = new List<DataField>
        {
            Search("Q", "关键字"),
            Search(master!.Name, "更新时间"),
            Search("Name", "姓名"),
        };

        var items = PageMetaBuilder.BuildSearch(search, User.Meta.Factory);

        var range = items.FirstOrDefault(e => e.TryGetValue("kind", out var kind) && (String)kind == "range");
        Assert.NotNull(range);
        Assert.Equal("dtStart", range!["name"]);
        Assert.Equal("dtEnd", range["end"]);
        Assert.Equal(master.Name, range["field"]);
        Assert.Equal("更新时间", range["displayName"]);
        // 主时间区间由前端按单个自然日范围展示，不暴露时分秒
        Assert.Equal("Date", range["itemType"]);
        Assert.DoesNotContain(items, e => e.TryGetValue("name", out var name) && (String)name == master.Name);
    }

    [Fact(DisplayName = "主时间字段为雪花主键时借用创建时间显示名并去掉重复区间项")]
    public void BuildSearch_SnowflakeMasterTime_RemovesDuplicatedTimeField()
    {
        var factory = XCode.Membership.Log.Meta.Factory;
        var master = factory.MasterTime;
        // 日志表主键是雪花编号（DataScale=time），类型不是 DateTime，才会走借用时间字段的分支
        Assert.NotNull(master);
        Assert.NotEqual(typeof(DateTime), master!.Type);

        var search = new List<DataField>
        {
            Search("Q", "关键字"),
            Search("CreateTime", "创建时间"),
            Search("Category", "类别"),
        };

        var items = PageMetaBuilder.BuildSearch(search, factory);

        // 创建时间自身的查询项被摘掉，搜索区只留一个时间区间，标题借用创建时间
        Assert.DoesNotContain(items, e => e.TryGetValue("name", out var name) && (String)name == "CreateTime");
        var ranges = items.Where(e => e.TryGetValue("kind", out var kind) && (String)kind == "range").ToList();
        var range = Assert.Single(ranges);
        Assert.Equal("dtStart", range["name"]);
        Assert.Equal("dtEnd", range["end"]);
        Assert.Equal(master.Name, range["field"]);
        Assert.Equal("创建时间", range["displayName"]);
        Assert.Equal("Date", range["itemType"]);
    }

    [Fact(DisplayName = "不传实体工厂时不生成时间区间 对应 EnableTimeRange=false")]
    public void BuildSearch_DisableTimeRange_OmitsRange()
    {
        var items = PageMetaBuilder.BuildSearch([Search("UpdateTime", "更新时间")], null!);

        Assert.DoesNotContain(items, e => e.TryGetValue("kind", out var kind) && (String)kind == "range");
        Assert.Contains(items, e => e.TryGetValue("name", out var name) && (String)name == "UpdateTime");
    }

    [Fact(DisplayName = "列表字段默认隐藏时输出 visible=false")]
    public void BuildFields_Visible()
    {
        var hidden = List("Remark", "备注");
        hidden.Visible = false;

        var fields = PageMetaBuilder.BuildFields([hidden, List("Name", "姓名")]);

        Assert.Equal(false, fields[0]["visible"]);
        Assert.False(fields[1].ContainsKey("visible"));
    }

    [Fact(DisplayName = "view 与 props 透传到字段字典")]
    public void BuildFields_EmitsViewAndProps()
    {
        var field = Search("Name", "姓名");
        field.View = "selectRange";
        field.Properties["source"] = "org";
        var list = List("Status", "状态");
        list.View = "statusTag";

        var dic = PageMetaBuilder.BuildFields([field, list])[0];
        var listDic = PageMetaBuilder.BuildFields([list])[0];

        Assert.Equal("selectRange", dic["view"]);
        Assert.NotNull(dic["props"]);
        Assert.Equal("statusTag", listDic["view"]);
    }

    [Fact(DisplayName = "TraceId 自动生成星尘追踪链接")]
    public void ApplyTraceUrl_BuildsStarWebLink()
    {
        var prev = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("zh-CN");
            var trace = List("TraceId", "追踪");

            PageMetaBuilder.ApplyTraceUrl([trace], "https://star.example.com/");

            Assert.Equal("https://star.example.com/trace?id={TraceId}", trace.Url);
            Assert.Equal("_blank", trace.Target);
            Assert.Equal("追踪", trace.Text);
            Assert.Equal("链路追踪，用于APM性能追踪定位，还原该事件的调用链", trace.Title);
        }
        finally
        {
            Localization.Culture = prev;
        }
    }

    [Fact(DisplayName = "TraceId 链接文字和提示按请求语言本地化")]
    public void ApplyTraceUrl_LocalizesTextAndTitle()
    {
        var prev = Localization.Culture;
        try
        {
            Localization.Culture = CultureInfo.GetCultureInfo("en-US");
            var en = List("TraceId", "Trace");
            PageMetaBuilder.ApplyTraceUrl([en], "https://star.example.com");
            Assert.Equal("Trace", en.Text);
            Assert.Equal("Distributed tracing for APM; restores the call chain of this event", en.Title);

            Localization.Culture = CultureInfo.GetCultureInfo("zh-CN");
            var zh = List("TraceId", "追踪");
            PageMetaBuilder.ApplyTraceUrl([zh], "https://star.example.com");
            Assert.Equal("追踪", zh.Text);
            Assert.NotEqual(en.Title, zh.Title);
        }
        finally
        {
            Localization.Culture = prev;
        }
    }

    [Fact(DisplayName = "未配置星尘地址时不生成追踪链接和链接文字")]
    public void ApplyTraceUrl_WithoutStarWebKeepsPlainField()
    {
        var trace = List("TraceId", "追踪");

        PageMetaBuilder.ApplyTraceUrl([trace], String.Empty);

        Assert.True(trace.Url.IsNullOrEmpty());
        Assert.True(trace.Text.IsNullOrEmpty());
    }

    [Fact(DisplayName = "TraceId 链接支持 {traceId} 模板且不覆盖控制器自定义链接")]
    public void ApplyTraceUrl_RespectsTemplateAndCustomUrl()
    {
        var trace = List("TraceId", "追踪");
        PageMetaBuilder.ApplyTraceUrl([trace], "https://star.example.com/trace/{traceId}");
        Assert.Equal("https://star.example.com/trace/{TraceId}", trace.Url);

        var custom = List("TraceId", "追踪");
        custom.Url = "/Admin/Log?trace={TraceId}";
        PageMetaBuilder.ApplyTraceUrl([custom], "https://star.example.com");
        Assert.Equal("/Admin/Log?trace={TraceId}", custom.Url);
    }

    [Fact(DisplayName = "add/detail 与 form 属性一致时判定为同一视图")]
    public void SameFields_ComparesProperties()
    {
        var form = new List<DataField> { Form("Name", "姓名") };
        var same = new List<DataField> { Form("Name", "姓名") };
        var changed = new List<DataField> { Form("Name", "名称") };

        Assert.True(PageMetaBuilder.SameFields(form, same));
        Assert.False(PageMetaBuilder.SameFields(form, changed));
    }

    [Fact(DisplayName = "只写字段按判定跳过，不下发到前端")]
    public void BuildFields_SkipsWriteOnlyFields()
    {
        var fields = new List<DataField>
        {
            Form("Name", "姓名"),
            WriteOnlyForm("Password", "密码"),
            WriteOnlyForm("AccessToken", "访问令牌"),
        };

        var list = PageMetaBuilder.BuildFields(fields, e => e.IsWriteOnly);

        var only = Assert.Single(list);
        Assert.Equal("Name", only["name"]);
    }

    [Fact(DisplayName = "密码类字段名在填充时归一到 ItemType=password，其余名称不误判")]
    public void Fill_PasswordName_NormalizesItemType()
    {
        var fi = User.Meta.Factory.Fields.First(e => e.Name.EqualIgnoreCase("Password"));
        var password = new DataField(fi);
        Assert.True(password.IsWriteOnly);
        Assert.Equal("password", password.ToDictionary()["itemType"]);

        var explicitType = Form("AccessToken", "访问令牌");
        explicitType.ItemType = "password";
        Assert.True(explicitType.IsWriteOnly);

        var secret = Form("AppSecret", "应用密钥");
        Assert.False(secret.IsWriteOnly);
        Assert.False(secret.ToDictionary().ContainsKey("itemType"));
    }

    [Fact(DisplayName = "密码类字段名支持后缀写法，普通密钥不误判")]
    public void IsPasswordName_MatchesSuffix()
    {
        Assert.True(DataField.IsPasswordName("Password"));
        Assert.True(DataField.IsPasswordName("NewPassword"));
        Assert.True(DataField.IsPasswordName("OldPassword"));
        Assert.True(DataField.IsPasswordName("LoginPwd"));
        Assert.False(DataField.IsPasswordName("secret"));
        Assert.False(DataField.IsPasswordName("Secret"));
        Assert.False(DataField.IsPasswordName("AppSecret"));
        Assert.False(DataField.IsPasswordName("Name"));
        Assert.False(DataField.IsPasswordName(""));
    }

    [Fact(DisplayName = "用户链接令牌由模型控制列表隐藏，编辑与详情保留原值")]
    public void UserConnect_TokensReadableInEditAndDetail()
    {
        var controller = new Areas.Admin.Controllers.UserConnectController();
        controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() };
        var meta = controller.Meta();
        using var doc = System.Text.Json.JsonDocument.Parse(NewLife.Serialization.JsonHelper.ToJson(meta.Data));
        var root = doc.RootElement;
        var form = root.GetProperty("form").EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
        var details = root.GetProperty("detail").EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToArray();
        Assert.Contains("AccessToken", form);
        Assert.Contains("RefreshToken", form);
        Assert.Contains("AccessToken", details);
        Assert.Contains("RefreshToken", details);
        Assert.DoesNotContain(root.GetProperty("list").EnumerateArray(), e => e.TryGetProperty("name", out var n) && n.GetString() is "AccessToken" or "RefreshToken");
        Assert.DoesNotContain(root.GetProperty("search").EnumerateArray(), e => e.TryGetProperty("name", out var n) && n.GetString() is "AccessToken" or "RefreshToken");
        Assert.False(new DataField(NewLife.Cube.Entity.UserConnect.Meta.AllFields.First(e => e.Name == "AccessToken")).IsWriteOnly);

        var row = new NewLife.Cube.Entity.UserConnect { Id = 7, Provider = "Demo", AccessToken = "at-original", RefreshToken = "rt-original" };
        row["Id"] = 7;
        foreach (var name in new[] { "AccessToken", "RefreshToken" })
        {
            var value = row[name];
            var field = new DataField(NewLife.Cube.Entity.UserConnect.Meta.AllFields.First(e => e.Name == name));
            Assert.False(field.IsWriteOnly);
            Assert.Equal(value, field.FormatValue(value));
        }
    }

    [Fact(DisplayName = "只写的应用密钥仍由运行时投影隐藏，不因详情配置而泄露")]
    public void App_SecretRemainsHiddenFromProjection()
    {
        var fields = NewLife.Cube.Entity.App.Meta.AllFields.Where(e => e.Name == "Secret").Select(e => new DataField(e)).ToList();
        Assert.NotEmpty(fields);
        Assert.True(fields[0].IsWriteOnly);
        Assert.Empty(PageMetaBuilder.BuildFields(fields, e => e.IsWriteOnly));
    }

    [Fact(DisplayName = "已构建字段输出一致时省略 add/detail")]
    public void SameFields_BuiltDictionaries()
    {
        var form = PageMetaBuilder.BuildFields([Form("Name", "姓名")]);
        var same = PageMetaBuilder.BuildFields([Form("Name", "姓名")]);
        var withPassword = PageMetaBuilder.BuildFields([Form("Name", "姓名"), Form("Password", "密码")]);

        Assert.True(PageMetaBuilder.SameFields(form, same));
        Assert.False(PageMetaBuilder.SameFields(form, withPassword));
    }

    [Fact(DisplayName = "主键或非字符串的显式 Q 字段保留自身语义")]
    public void BuildSearch_KeepsTypedQCondition()
    {
        var code = Search("Q", "Code");
        code.Type = typeof(Int32);
        var id = Search("Q", "编号");
        id.PrimaryKey = true;
        var explicitName = Search("Q", "业务值");
        explicitName.QueryName = "Q";
        var items = PageMetaBuilder.BuildSearch([code, id, explicitName]);
        Assert.All(items, item =>
        {
            Assert.Equal("Q", item["name"]);
            Assert.False(item.ContainsKey("kind"));
        });
    }
}
